using System.Diagnostics.Metrics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OrangeFilters.Analytics.Observability;
using OrangeFilters.Analytics.Writing;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

/// <summary>The alerts of design decision 15, as rules over facts read from the database and the counters.</summary>
public sealed class AlertRulesTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 20, 10, 0, 0, TimeSpan.Zero);

    private static AlertFacts Healthy() => new()
    {
        LastNightlyOk = Now.AddHours(-7),
        Partitions = ["event_2027_01", "event_2027_02", "event_2027_03"],
        DefaultHasRows = false,
        SilentStores = 0,
        AcceptedLastHour = 1000,
        DroppedLastHour = 0,
    };

    [Fact]
    public void Nothing_to_say_when_all_is_well() => Assert.Empty(AlertRules.Evaluate(Healthy(), Now));

    [Fact]
    public void The_nightly_job_not_done_for_more_than_26_hours()
    {
        Assert.Empty(AlertRules.Evaluate(Healthy() with { LastNightlyOk = Now.AddHours(-26) }, Now));
        Assert.Equal(["ночная задача не прошла за последние 26 ч"], AlertRules.Evaluate(Healthy() with { LastNightlyOk = Now.AddHours(-27) }, Now));
        Assert.Equal(["ночная задача не прошла за последние 26 ч"], AlertRules.Evaluate(Healthy() with { LastNightlyOk = null }, Now));
    }

    [Fact]
    public void The_next_month_partition_is_missing_7_days_before_the_month()
    {
        var before = new DateTimeOffset(2027, 1, 24, 23, 0, 0, TimeSpan.Zero);
        var within = new DateTimeOffset(2027, 1, 25, 0, 0, 0, TimeSpan.Zero);
        var noFebruary = Healthy() with { Partitions = ["event_2027_01"], LastNightlyOk = before.AddHours(-1) };
        Assert.Empty(AlertRules.Evaluate(noFebruary, before));
        Assert.Equal(["нет секции 2027-02"], AlertRules.Evaluate(noFebruary, within));
    }

    [Fact]
    public void Rows_in_the_default_partition() =>
        Assert.Equal(["в секции event_default есть строки"], AlertRules.Evaluate(Healthy() with { DefaultHasRows = true }, Now));

    [Fact]
    public void Stores_that_collect_but_sent_nothing_for_a_day() =>
        Assert.Equal(["магазинов без событий больше 24 ч: 2"], AlertRules.Evaluate(Healthy() with { SilentStores = 2 }, Now));

    [Theory]
    [InlineData(1000, 10, false)]
    [InlineData(1000, 11, true)]
    [InlineData(0, 0, false)]
    [InlineData(0, 5, true)]
    public void More_than_1_percent_of_events_dropped_in_the_hour(long accepted, long dropped, bool alert) =>
        Assert.Equal(alert, AlertRules.Evaluate(Healthy() with { AcceptedLastHour = accepted, DroppedLastHour = dropped }, Now).Count == 1);
}

public sealed class HourWindowTests
{
    [Fact]
    public void Counts_the_last_60_minutes_only()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2027, 1, 20, 10, 0, 0, TimeSpan.Zero));
        var window = new HourWindow(clock);
        window.Add(5);
        clock.Advance(TimeSpan.FromMinutes(30));
        window.Add(3);
        Assert.Equal(8, window.Total);
        clock.Advance(TimeSpan.FromMinutes(31)); // the first 5 are 61 minutes old
        Assert.Equal(3, window.Total);
        clock.Advance(TimeSpan.FromHours(5));
        Assert.Equal(0, window.Total);
    }
}

public sealed class TelemetryTests
{
    [Fact]
    public async Task The_ingest_meter_reaches_the_exporter()
    {
        var exported = new List<Metric>();
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddSingleton<AnalyticsMetrics>();
        builder.Services.AddAnalyticsTelemetry(builder.Configuration, metrics => metrics.AddInMemoryExporter(exported));
        using var host = builder.Build();
        await host.StartAsync(TestContext.Current.CancellationToken);

        host.Services.GetRequiredService<AnalyticsMetrics>().EventsWritten.Add(7);
        host.Services.GetRequiredService<MeterProvider>().ForceFlush();

        Assert.Contains(exported, m => m.MeterName == AnalyticsMetrics.MeterName && m.Name == "events_written");
        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public void Exports_over_OTLP_only_when_an_endpoint_is_configured()
    {
        var none = new ConfigurationBuilder().Build();
        var set = new ConfigurationBuilder().AddInMemoryCollection([new("OTEL_EXPORTER_OTLP_ENDPOINT", "http://collector:4317")]).Build();
        Assert.False(TelemetrySetup.ExportsOtlp(none));
        Assert.True(TelemetrySetup.ExportsOtlp(set));
    }
}
