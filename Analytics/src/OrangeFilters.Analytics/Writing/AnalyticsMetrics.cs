using System.Diagnostics.Metrics;

namespace OrangeFilters.Analytics.Writing;

/// <summary>Counters of the ingest (design, decision 15), meter "OrangeFilters.Analytics", read by OpenTelemetry.</summary>
public sealed class AnalyticsMetrics : IDisposable
{
    public const string MeterName = "OrangeFilters.Analytics";
    private readonly Meter _meter = new(MeterName);

    public AnalyticsMetrics()
    {
        BatchesReceived = _meter.CreateCounter<long>("batches_received");
        BatchesRejected = _meter.CreateCounter<long>("batches_rejected");
        EventsAccepted = _meter.CreateCounter<long>("events_accepted");
        EventsWritten = _meter.CreateCounter<long>("events_written");
        EventsDropped = _meter.CreateCounter<long>("events_dropped");
        WriteFailures = _meter.CreateCounter<long>("write_failures");
        WriteDuration = _meter.CreateHistogram<double>("write_duration", "s", "time of one COPY of a batch of rows");
        JobRuns = _meter.CreateCounter<long>("job_runs", description: "runs of the jobs, by job and outcome");
        JobDuration = _meter.CreateHistogram<double>("job_duration", "s");
    }

    public Counter<long> BatchesReceived { get; }
    public Counter<long> BatchesRejected { get; }
    public Counter<long> EventsAccepted { get; }
    public Counter<long> EventsWritten { get; }
    public Counter<long> EventsDropped { get; }
    public Counter<long> WriteFailures { get; }
    public Histogram<double> WriteDuration { get; }
    public Counter<long> JobRuns { get; }
    public Histogram<double> JobDuration { get; }

    /// <summary>The length of the queue, read when the metrics are collected.</summary>
    public void ObserveQueue(Func<int> length) => _meter.CreateObservableGauge("queue_length", length);

    /// <summary>For the specs, which listen to this instance only.</summary>
    internal Meter Meter => _meter;

    public void Dispose() => _meter.Dispose();
}
