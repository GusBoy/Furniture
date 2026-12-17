using System.Buffers;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.Features;
using OrangeFilters.Analytics.Stores;
using OrangeFilters.Analytics.Writing;

namespace OrangeFilters.Analytics.Ingest;

/// <summary>
/// POST /e (design, decision 6). Always answers 204 with no body, whether the batch was kept or not, so a sender learns nothing.
/// Never touches the database: stores come from the snapshot, events go to the queue.
/// </summary>
public sealed class IngestEndpoint(
    BatchParser parser, StoreDirectory stores, BidCache bids, EventQueue queue, AnalyticsMetrics metrics, TimeProvider clock,
    PartitionedRateLimiter<string> limiter, TrackingPlan plan)
{
    public async Task<IResult> HandleAsync(HttpContext http)
    {
        ArgumentNullException.ThrowIfNull(http);
        metrics.BatchesReceived.Add(1);
        try
        {
            if (!await TryAcceptAsync(http).ConfigureAwait(false)) metrics.BatchesRejected.Add(1);
        }
        catch (Exception e) when (e is IOException or BadHttpRequestException or OperationCanceledException)
        {
            metrics.BatchesRejected.Add(1);
        }
        return Results.NoContent();
    }

    private async Task<bool> TryAcceptAsync(HttpContext http)
    {
        var request = http.Request;
        if (UserAgents.IsBot(request.Headers.UserAgent)) return false;
        if (request.ContentLength > plan.MaxBodyBytes) return false;
        var body = await ReadBodyAsync(request, plan.MaxBodyBytes, http.RequestAborted).ConfigureAwait(false);
        if (body is null) return false;

        var parsed = parser.Parse(body);
        if (parsed.Batch is not { } batch) return false;
        if (stores.Find(batch.Key) is not { Mode: not StoreMode.Off } store) return false;
        if (!OriginPolicy.Allows(request.Headers.Origin, store)) return false;

        var ip = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        using (var lease = limiter.AttemptAcquire($"{ip}|{batch.Key}"))
            if (!lease.IsAcquired) return false;

        if (!bids.FirstTime(batch.BatchId)) return false;

        var device = UserAgents.DeviceOf(request.Headers.UserAgent);
        var now = clock.GetUtcNow();
        var accepted = 0;
        foreach (var row in EventRows.From(batch, store, device, now)) { queue.Enqueue(row); accepted++; }
        metrics.EventsAccepted.Add(accepted);
        return true;
    }

    /// <returns>the body, or null when it is longer than <paramref name="max"/></returns>
    private static async Task<byte[]?> ReadBodyAsync(HttpRequest request, int max, CancellationToken ct)
    {
        var sizeFeature = request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (sizeFeature is { IsReadOnly: false }) sizeFeature.MaxRequestBodySize = max + 1;
        var buffer = ArrayPool<byte>.Shared.Rent(max + 1);
        try
        {
            var total = 0;
            int read;
            while ((read = await request.Body.ReadAsync(buffer.AsMemory(total, max + 1 - total), ct).ConfigureAwait(false)) > 0)
            {
                total += read;
                if (total > max) return null;
            }
            return buffer.AsSpan(0, total).ToArray();
        }
        finally { ArrayPool<byte>.Shared.Return(buffer); }
    }
}
