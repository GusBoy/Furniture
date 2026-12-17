using System.Diagnostics.Metrics;
using OrangeFilters.Analytics.Writing;

namespace OrangeFilters.Analytics.Observability;

/// <summary>Events accepted and dropped by this copy of the service in the last hour, read from its own counters.</summary>
public sealed class IngestRates : IDisposable
{
    private readonly MeterListener _listener = new();

    public IngestRates(AnalyticsMetrics metrics, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        Accepted = new HourWindow(clock);
        Dropped = new HourWindow(clock);
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (ReferenceEquals(instrument.Meter, metrics.Meter) && instrument.Name is "events_accepted" or "events_dropped")
                listener.EnableMeasurementEvents(instrument);
        };
        _listener.SetMeasurementEventCallback<long>((instrument, value, _, _) =>
            (instrument.Name == "events_accepted" ? Accepted : Dropped).Add(value));
        _listener.Start();
    }

    public HourWindow Accepted { get; }
    public HourWindow Dropped { get; }

    public void Dispose() => _listener.Dispose();
}
