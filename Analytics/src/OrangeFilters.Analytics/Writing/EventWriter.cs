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
                if (_inHand.Count == 0) await TakeAsync(stoppingToken).ConfigureAwait(false);
                await WriteWithRetryAsync(stoppingToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    private readonly Lock _stopLock = new();
    private Task? _stopping;

    /// <summary>
    /// Stops once, however many times it is called: under WebApplication the host can be stopped twice at the same moment (by the
    /// application's own run loop and by whoever disposes it), and two drains of the same batch would write it twice.
    /// </summary>
    public override Task StopAsync(CancellationToken cancellationToken)
    {
        lock (_stopLock) return _stopping ??= StopOnceAsync(cancellationToken);
    }

    private async Task StopOnceAsync(CancellationToken cancellationToken)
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

    /// <summary>
    /// Moves rows from the queue into the batch in hand, until the batch is full or the write interval is over. The rows go straight
    /// into the field, so a stop in the middle loses none: StopAsync writes what is in hand.
    /// </summary>
    private async Task TakeAsync(CancellationToken ct)
    {
        if (!await queue.Reader.WaitToReadAsync(ct).ConfigureAwait(false)) return;
        using var window = CancellationTokenSource.CreateLinkedTokenSource(ct);
        window.CancelAfter(_options.WriteInterval);
        try
        {
            while (_inHand.Count < _options.WriteBatchSize)
            {
                while (_inHand.Count < _options.WriteBatchSize && queue.Reader.TryRead(out var row)) _inHand.Add(row);
                if (_inHand.Count >= _options.WriteBatchSize) break;
                if (!await queue.Reader.WaitToReadAsync(window.Token).ConfigureAwait(false)) break;
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { /* the interval is over: write what we have */ }
    }

    private async Task WriteWithRetryAsync(CancellationToken ct)
    {
        var pause = TimeSpan.FromMilliseconds(250);
        while (_inHand.Count > 0)
        {
            try
            {
                // a write that started is not cancelled by the stop: cancelled after PostgreSQL took the rows, it would look failed and
                // the stop would write them twice. Its length is bounded by the command timeout of the connection string.
                var started = System.Diagnostics.Stopwatch.GetTimestamp();
                await sink.WriteAsync(_inHand, CancellationToken.None).ConfigureAwait(false);
                metrics.WriteDuration.Record(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalSeconds);
                metrics.EventsWritten.Add(_inHand.Count);
                _inHand = [];
            }
            catch (Exception e) when (e is not OperationCanceledException)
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
