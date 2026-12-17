using System.Globalization;
using OrangeFilters.Analytics.Partitions;

namespace OrangeFilters.Analytics.Jobs;

/// <summary>The dates of the nightly job (design, decision 7), apart from the SQL so they can be tested alone.</summary>
public static class NightlyPlan
{
    /// <summary>Raw events: the current month and the 3 full months before it.</summary>
    public const int MonthsKeptBeforeCurrent = 3;
    public const int RollupYears = 2;
    public static readonly TimeSpan UninstallGrace = TimeSpan.FromDays(30);

    /// <summary>Partitions of analytics.event older than the kept months; the default partition and other names are never dropped.</summary>
    public static IReadOnlyList<string> PartitionsToDrop(IEnumerable<string> names, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(names);
        var oldestKept = MonthPartition.MonthOf(now).AddMonths(-MonthsKeptBeforeCurrent);
        return names
            .Select(n => (Name: n, Month: MonthOfName(n)))
            .Where(p => p.Month is { } m && m < oldestKept)
            .OrderBy(p => p.Month)
            .Select(p => p.Name)
            .ToList();
    }

    /// <summary>Rollups of days before this one are deleted.</summary>
    public static DateOnly OldestRollupDay(DateTimeOffset now) => DateOnly.FromDateTime(now.UtcDateTime).AddYears(-RollupYears);

    /// <summary>Stores whose app was uninstalled at or before this time lose their data.</summary>
    public static DateTimeOffset UninstalledBefore(DateTimeOffset now) => now - UninstallGrace;

    /// <summary>
    /// The run of a night recomputes the two days before it: yesterday, and the day before for late batches and for stores west of
    /// the server, whose day ends hours after the server's night.
    /// </summary>
    public static IReadOnlyList<DateOnly> DaysToRoll(DateOnly runDay) => [runDay.AddDays(-2), runDay.AddDays(-1)];

    /// <summary>Received times that can fall on these days in any time zone (UTC-12 to UTC+14).</summary>
    public static (DateTimeOffset From, DateTimeOffset To) ReceivedWindow(IReadOnlyCollection<DateOnly> days)
    {
        ArgumentNullException.ThrowIfNull(days);
        var first = days.Min();
        var last = days.Max();
        return (new DateTimeOffset(first.AddDays(-1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
                new DateTimeOffset(last.AddDays(2).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
    }

    /// <summary>The next time the clock of the server reads <paramref name="at"/>, after <paramref name="now"/>.</summary>
    public static DateTimeOffset NextRun(DateTimeOffset now, TimeZoneInfo serverZone, TimeOnly at)
    {
        ArgumentNullException.ThrowIfNull(serverZone);
        var local = TimeZoneInfo.ConvertTime(now, serverZone);
        var day = DateOnly.FromDateTime(local.DateTime);
        for (var i = 0; i < 3; i++)
        {
            var candidate = ToInstant(day.AddDays(i).ToDateTime(at), serverZone);
            if (candidate > now) return candidate;
        }
        throw new InvalidOperationException("no next run within 3 days");
    }

    /// <summary>The server's date at the run, which names the run in analytics.job_run.</summary>
    public static DateOnly RunDay(DateTimeOffset at, TimeZoneInfo serverZone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, serverZone).DateTime);

    private static DateTimeOffset ToInstant(DateTime local, TimeZoneInfo zone)
    {
        // 03:00 can be skipped by a clock change; then the run is an hour later
        while (zone.IsInvalidTime(local)) local = local.AddHours(1);
        return new DateTimeOffset(local, zone.GetUtcOffset(local));
    }

    private static DateOnly? MonthOfName(string name) =>
        name.Length == "event_2027_01".Length && name.StartsWith("event_", StringComparison.Ordinal)
        && DateOnly.TryParseExact(name["event_".Length..] + "_01", "yyyy_MM_dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month)
            ? month
            : null;
}
