using System.Threading.Channels;

namespace OrangeFilters.Analytics.Writing;

/// <summary>
/// Events waiting to be written (design, decision 12): a bounded channel. When it is full a new event is dropped and counted in
/// events_dropped; a request never waits for the database.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "It is a queue.")]
public sealed class EventQueue
{
    private readonly Channel<EventRow> _channel;
    private readonly AnalyticsMetrics _metrics;
    private long _dropped;

    public EventQueue(int capacity, AnalyticsMetrics metrics)
    {
        _metrics = metrics;
        metrics.ObserveQueue(() => Count);
        _channel = Channel.CreateBounded<EventRow>(
            new BoundedChannelOptions(capacity) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true },
            _ => { Interlocked.Increment(ref _dropped); _metrics.EventsDropped.Add(1); });
    }

    public long Dropped => Interlocked.Read(ref _dropped);
    public int Count => _channel.Reader.Count;
    public ChannelReader<EventRow> Reader => _channel.Reader;

    public void Enqueue(EventRow row) => _channel.Writer.TryWrite(row);

    /// <summary>No more events: the writer drains what is left and stops.</summary>
    public void Complete() => _channel.Writer.TryComplete();
}
