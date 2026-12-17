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
    }

    public Counter<long> BatchesReceived { get; }
    public Counter<long> BatchesRejected { get; }
    public Counter<long> EventsAccepted { get; }
    public Counter<long> EventsWritten { get; }
    public Counter<long> EventsDropped { get; }
    public Counter<long> WriteFailures { get; }

    /// <summary>For the specs, which listen to this instance only.</summary>
    internal Meter Meter => _meter;

    public void Dispose() => _meter.Dispose();
}
