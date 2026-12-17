using OrangeFilters.Analytics.Partitions;

namespace OrangeFilters.Analytics.Observability;

/// <summary>What the alerts look at: read from the database and from this copy's counters.</summary>
public sealed record AlertFacts
{
    public DateTimeOffset? LastNightlyOk { get; init; }
    public IReadOnlyCollection<string> Partitions { get; init; } = [];
    public bool DefaultHasRows { get; init; }
    /// <summary>Stores in mode counts or full, set up more than a day ago, with no event in the last 24 hours.</summary>
    public int SilentStores { get; init; }
    public long AcceptedLastHour { get; init; }
    public long DroppedLastHour { get; init; }
}

/// <summary>The alerts of design decision 15. Each alert is one line in Russian, for the owner's mail and /health/alerts.</summary>
public static class AlertRules
{
    public static readonly TimeSpan NightlyGrace = TimeSpan.FromHours(26);
    public static readonly TimeSpan PartitionLead = TimeSpan.FromDays(7);
    public const double DroppedShare = 0.01;

    public static IReadOnlyList<string> Evaluate(AlertFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var alerts = new List<string>();
        if (facts.LastNightlyOk is not { } ok || now - ok > NightlyGrace) alerts.Add("ночная задача не прошла за последние 26 ч");

        var next = MonthPartition.MonthOf(now).AddMonths(1);
        var nextStarts = new DateTimeOffset(next.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        if (nextStarts - now <= PartitionLead && !facts.Partitions.Contains(MonthPartition.Name(next)))
            alerts.Add($"нет секции {MonthPartition.Label(next)}");

        if (facts.DefaultHasRows) alerts.Add("в секции event_default есть строки");
        if (facts.SilentStores > 0) alerts.Add($"магазинов без событий больше 24 ч: {facts.SilentStores}");

        var offered = facts.AcceptedLastHour + facts.DroppedLastHour;
        if (facts.DroppedLastHour > 0 && facts.DroppedLastHour > DroppedShare * Math.Max(facts.AcceptedLastHour, 0))
            alerts.Add($"отброшено событий за час: {facts.DroppedLastHour} из {offered}");
        return alerts;
    }
}
