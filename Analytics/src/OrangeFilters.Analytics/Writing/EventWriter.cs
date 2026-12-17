using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace OrangeFilters.Analytics.Writing;

/// <summary>
/// The one writer of events (design, decision 12): takes up to WriteBatchSize events or what came within WriteInterval, writes them
/// with COPY; when the database fails it retries the same events with a growing pause (up to 30 s) while new ones wait in the queue.
/// On shutdown it writes what is left in the queue, within the host's shutdown timeout. Pauses use real time, not the service clock.
/// </summary>
public sealed partial class EventWriter(EventQueue queue, IEventSink sink, AnalyticsMetrics metrics, IOptions<AnalyticsOptions> options,
    ILogger<EventWriter> logger) : BackgroundService
{
    private static readonly TimeSpan MaxPause = TimeSpan.FromSeconds(30);
    private readonly AnalyticsOptions _options = options.Value;
    private List<EventRow> _inHand = [];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                if (_inHand.Count == 0) _inHand = await TakeAsync(stoppingToken).ConfigureAwait(false);
                await WriteWithRetryAsync(stoppingToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken).ConfigureAwait(false);
        // the server stopped first, so nothing new comes in: write what is in hand and in the queue
        queue.Complete();
        while (!cancellationToken.IsCancellationRequested)
        {
            while (_inHand.Count < _options.WriteBatchSize && queue.Reader.TryRead(out var row)) _inHand.Add(row);
            if (_inHand.Count == 0) return;
            try
            {
                await sink.WriteAsync(_inHand, cancellationToken).ConfigureAwait(false);
                metrics.EventsWritten.Add(_inHand.Count);
                _inHand = [];
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                metrics.WriteFailures.Add(1);
                LogWriteFailed(logger, e, _inHand.Count);
                await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken).ConfigureAwait(false);
            }
        }
        if (_inHand.Count + queue.Count > 0) LogLostOnStop(logger, _inHand.Count + queue.Count);
    }

    private async Task<List<EventRow>> TakeAsync(CancellationToken ct)
    {
        var rows = new List<EventRow>();
        if (!await queue.Reader.WaitToReadAsync(ct).ConfigureAwait(false)) return rows;
        using var window = CancellationTokenSource.CreateLinkedTokenSource(ct);
        window.CancelAfter(_options.WriteInterval);
        try
        {
            while (rows.Count < _options.WriteBatchSize)
            {
                while (rows.Count < _options.WriteBatchSize && queue.Reader.TryRead(out var row)) rows.Add(row);
                if (rows.Count >= _options.WriteBatchSize) break;
                if (!await queue.Reader.WaitToReadAsync(window.Token).ConfigureAwait(false)) break;
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { /* the interval is over: write what we have */ }
        return rows;
    }

    private async Task WriteWithRetryAsync(CancellationToken ct)
    {
        var pause = TimeSpan.FromMilliseconds(250);
        while (_inHand.Count > 0)
        {
            try
            {
                await sink.WriteAsync(_inHand, ct).ConfigureAwait(false);
                metrics.EventsWritten.Add(_inHand.Count);
                _inHand = [];
            }
            catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                metrics.WriteFailures.Add(1);
                LogWriteFailed(logger, e, _inHand.Count);
                await Task.Delay(pause, ct).ConfigureAwait(false);
                pause = TimeSpan.FromTicks(Math.Min(pause.Ticks * 2, MaxPause.Ticks));
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Writing {Count} events failed; retrying")]
    private static partial void LogWriteFailed(ILogger logger, Exception e, int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Count} events were not written before the service stopped")]
    private static partial void LogLostOnStop(ILogger logger, int count);
}
