using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OrangeFilters.Analytics.Writing;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

public sealed class EventWriterTests
{
    private static EventRow Row(int seq) => new()
    {
        StoreId = 1, ReceivedAt = DateTimeOffset.UnixEpoch, PageViewId = Guid.Empty, Seq = seq, Name = "filter_apply", PageType = 1,
        Device = 3, ClientVersion = "1.0.0", Props = "{}",
    };

    private sealed class RecordingSink : IEventSink
    {
        public List<EventRow> Written { get; } = [];
        public int FailuresLeft { get; set; }

        public Task WriteAsync(IReadOnlyList<EventRow> rows, CancellationToken cancellationToken)
        {
            if (FailuresLeft-- > 0) throw new InvalidOperationException("the database is down");
            lock (Written) Written.AddRange(rows);
            return Task.CompletedTask;
        }
    }

    private static EventWriter Writer(EventQueue queue, IEventSink sink, AnalyticsMetrics metrics, TimeSpan interval) =>
        new(queue, sink, metrics, Options.Create(new AnalyticsOptions { WriteBatchSize = 1000, WriteInterval = interval }),
            NullLogger<EventWriter>.Instance);

    [Fact]
    public async Task A_stop_right_after_the_writer_took_rows_still_writes_them()
    {
        using var metrics = new AnalyticsMetrics();
        var queue = new EventQueue(1000, metrics);
        var sink = new RecordingSink();
        using var writer = Writer(queue, sink, metrics, TimeSpan.FromMinutes(1)); // it is still gathering when the stop comes
        await writer.StartAsync(TestContext.Current.CancellationToken);
        for (var i = 0; i < 500; i++) queue.Enqueue(Row(i));
        await Task.Delay(100, TestContext.Current.CancellationToken);
        await writer.StopAsync(TestContext.Current.CancellationToken);
        Assert.Equal(500, sink.Written.Count);
    }

    [Fact]
    public async Task Failed_writes_are_retried_and_nothing_is_lost()
    {
        using var metrics = new AnalyticsMetrics();
        var queue = new EventQueue(1000, metrics);
        var sink = new RecordingSink { FailuresLeft = 2 };
        using var writer = Writer(queue, sink, metrics, TimeSpan.FromMilliseconds(50));
        await writer.StartAsync(TestContext.Current.CancellationToken);
        for (var i = 0; i < 10; i++) queue.Enqueue(Row(i));
        var until = DateTime.UtcNow.AddSeconds(5);
        while (sink.Written.Count < 10 && DateTime.UtcNow < until) await Task.Delay(20, TestContext.Current.CancellationToken);
        await writer.StopAsync(TestContext.Current.CancellationToken);
        Assert.Equal(Enumerable.Range(0, 10), sink.Written.Select(r => r.Seq));
    }

    [Fact]
    public async Task Two_stops_at_once_write_each_row_once()
    {
        using var metrics = new AnalyticsMetrics();
        var queue = new EventQueue(1000, metrics);
        var sink = new RecordingSink();
        using var writer = Writer(queue, sink, metrics, TimeSpan.FromMinutes(1));
        await writer.StartAsync(TestContext.Current.CancellationToken);
        for (var i = 0; i < 500; i++) queue.Enqueue(Row(i));
        await Task.Delay(100, TestContext.Current.CancellationToken);
        await Task.WhenAll(writer.StopAsync(TestContext.Current.CancellationToken), writer.StopAsync(TestContext.Current.CancellationToken));
        Assert.Equal(500, sink.Written.Count);
    }
}
