using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Npgsql;
using OrangeFilters.Analytics.Jobs;
using OrangeFilters.Analytics.Partitions;
using OrangeFilters.Analytics.Writing;

namespace OrangeFilters.Analytics.Specs.Support;

/// <summary>
/// What the report and deletion scenarios share: the nightly job run as the service runs it (its own login of_jobs, the scenario's
/// clock), the categories and sessions the generator named, and the rollups as they were before a step changed them.
/// </summary>
public sealed class JobsWorld(IngestWorld ingest) : IAsyncDisposable
{
    private readonly List<NpgsqlDataSource> _sources = [];
    private AnalyticsMetrics Metrics { get; } = new();

    public Dictionary<string, int> Categories { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, List<EventScript.Row>> Sessions { get; } = new(StringComparer.Ordinal);
    public string? RollupsBefore { get; set; }
    public List<NightlyOutcome> Outcomes { get; } = [];
    public DateOnly? RunDay { get; set; }

    public int Category(string name)
    {
        if (!Categories.TryGetValue(name, out var id)) Categories[name] = id = 10 + Categories.Count;
        return id;
    }

    /// <summary>A copy of the service's nightly job; each copy has its own pool of connections, as two servers would.</summary>
    public NightlyJob NewJob()
    {
        var source = NpgsqlDataSource.Create(Database.As("of_jobs"));
        _sources.Add(source);
        return new NightlyJob(new JobsDataSource(source), ingest.Clock, Options.Create(new AnalyticsOptions()), Metrics, NullLogger<NightlyJob>.Instance);
    }

    public async Task<NightlyOutcome> RunNightAsync()
    {
        var day = NightlyPlan.RunDay(ingest.Clock.GetUtcNow(), TimeZoneInfo.Utc);
        RunDay = day;
        var outcome = await NewJob().RunAsync(day, CancellationToken.None);
        Outcomes.Add(outcome);
        return outcome;
    }

    /// <summary>Every rollup row of the day, as one text to compare.</summary>
    public static async Task<string> RollupsOfAsync(DateOnly day)
    {
        var lines = new List<string>();
        foreach (var table in new[] { "daily_store", "daily_facet", "daily_search", "daily_zero" })
            lines.AddRange(await Database.ColumnAsync(
                $"SELECT '{table} ' || t::text FROM analytics.{table} t WHERE day = DATE '{day:yyyy-MM-dd}' ORDER BY t::text"));
        return string.Join('\n', lines);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var s in _sources) await s.DisposeAsync();
        Metrics.Dispose();
    }
}
