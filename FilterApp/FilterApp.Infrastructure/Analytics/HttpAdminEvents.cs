using System.Net.Http.Headers;
using System.Text;
using System.Threading.Channels;
using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FilterAppWeb.Helper;
using FurnitureCommon.Filters;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FilterApp.Infrastructure.Analytics;

/// <summary>
/// The admin events, sent to the ingest's POST /a by a background loop (openspec filter-analytics, decisions 23 and 29).
/// Reporting only puts the event in a bounded queue and returns; when the queue is full the event is dropped and counted.
/// Each send has a short timeout and no retry; failures are logged, never thrown. The bodies are built by the legacy
/// app's <see cref="AdminEvents"/> (the same file the analytics specs post), so both apps send the same events.
/// </summary>
public sealed partial class HttpAdminEvents : BackgroundService, IAdminEvents
{
    private readonly HttpClient http;
    private readonly IStoreDomains domains;
    private readonly IStoreSettingsStore settings;
    private readonly ILogger<HttpAdminEvents> logger;
    private readonly Uri? url;
    private readonly string key;
    private readonly TimeSpan timeout;
    private readonly Channel<Pending> queue;
    private long dropped;

    public HttpAdminEvents(
        HttpClient http, IStoreDomains domains, IStoreSettingsStore settings, IOptions<AnalyticsOptions> options, ILogger<HttpAdminEvents> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        this.http = http;
        this.domains = domains;
        this.settings = settings;
        this.logger = logger;
        var value = options.Value;
        url = value.AdminUrl;
        key = value.AdminKey.Trim();
        timeout = TimeSpan.FromMilliseconds(Math.Max(1, value.TimeoutMilliseconds));
        queue = Channel.CreateBounded<Pending>(new BoundedChannelOptions(Math.Max(1, value.QueueCapacity))
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = true,
        }, _ => Interlocked.Increment(ref dropped));
    }

    /// <summary>Events dropped because the queue was full.</summary>
    public long Dropped => Interlocked.Read(ref dropped);

    public void Installed(StoreRecord store) =>
        Report(store, shop => [AdminEvents.Installed(store.Store.Value, store.UserId, shop)]);

    public void Uninstalled(StoreHash store) =>
        Report(null, _ => [AdminEvents.Uninstalled(store.Value)]);

    public void Opened(StoreRecord store, string? user, bool settingsReady) =>
        Report(store, shop => AdminEvents.Opened(store.Store.Value, user, settingsReady, shop));

    public void Saved(StoreRecord store, string? user, FilterSettings? before, FilterSettings after)
    {
        // Serialized now: the caller may change its objects after this returns.
        var beforeJson = before is null ? null : JsonConvert.SerializeObject(before);
        var afterJson = JsonConvert.SerializeObject(after);
        Report(store, shop => AdminEvents.Saved(store.Store.Value, user, beforeJson, afterJson, shop));
    }

    public void SaveFailed(StoreRecord store, string? user, string reason) =>
        Report(store, shop => [AdminEvents.SaveFailed(store.Store.Value, user, reason, shop)]);

    public void TokenProblem(StoreRecord store, string reason) =>
        Report(store, shop => [AdminEvents.TokenProblem(store.Store.Value, reason, shop)]);

    public void LeftUnsaved(StoreRecord store, string? user) =>
        Report(store, shop => [AdminEvents.LeftUnsaved(store.Store.Value, user, shop)]);

    public void ModeChanged(StoreRecord store, string fromMode, string toMode, string by) =>
        Report(store, shop => [AdminEvents.ModeChanged(store.Store.Value, fromMode, toMode, by, shop)]);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var pending in queue.Reader.ReadAllAsync(stoppingToken).ConfigureAwait(false))
        {
            try
            {
                var shop = pending.Store is null ? null : await ShopAsync(pending.Store, stoppingToken).ConfigureAwait(false);
                foreach (var body in pending.Build(shop))
                {
                    await SendAsync(body, stoppingToken).ConfigureAwait(false);
                }
            }
#pragma warning disable CA1031 // A broken event must not stop the loop; the admin never sees it.
            catch (Exception e) when (e is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogBuildFailed(logger, e);
            }
        }
    }

    private void Report(StoreRecord? store, Func<JObject?, IEnumerable<JObject>> build)
    {
        if (url is not null)
        {
            queue.Writer.TryWrite(new Pending(store, build));
        }
    }

    private async Task<JObject?> ShopAsync(StoreRecord store, CancellationToken cancellationToken)
    {
        var domain = await domains.DomainOfAsync(store, cancellationToken).ConfigureAwait(false);
        if (domain is null)
        {
            return null;
        }

        var current = await settings.ReadAsync(store.Store, cancellationToken).ConfigureAwait(false);
        return AdminEvents.Shop(
            domain, current?.CurrentAnalyticsMode() ?? AnalyticsModes.Off, current?.AnalyticsKey, current?.AnalyticsSample);
    }

    private async Task SendAsync(JObject body, CancellationToken stoppingToken)
    {
        var name = (string?)body["name"] ?? "?";
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        cts.CancelAfter(timeout);
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
            request.Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json");
            using var response = await http.SendAsync(request, cts.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                LogRefused(logger, name, (int)response.StatusCode);
            }
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            LogTimedOut(logger, name);
        }
        catch (HttpRequestException e)
        {
            LogSendFailed(logger, e, name);
        }
    }

    private sealed record Pending(StoreRecord? Store, Func<JObject?, IEnumerable<JObject>> Build);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Admin event {Name}: the ingest answered {Status}")]
    private static partial void LogRefused(ILogger logger, string name, int status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Admin event {Name}: the ingest did not answer in time")]
    private static partial void LogTimedOut(ILogger logger, string name);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Admin event {Name}: sending failed")]
    private static partial void LogSendFailed(ILogger logger, Exception exception, string name);

    [LoggerMessage(Level = LogLevel.Error, Message = "An admin event could not be built")]
    private static partial void LogBuildFailed(ILogger logger, Exception exception);
}
