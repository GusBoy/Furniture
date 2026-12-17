namespace FurnitureWorker.Application.Scheduling;

/// <summary>When a job runs next: the rule of the legacy FSTask.StartTimer, as a pure function.</summary>
public static class NextRun
{
    /// <summary>
    /// How long to wait before the next run, or null when the job never runs on a timer.
    /// Daily jobs: the next HH:mm of <paramref name="time"/> in <paramref name="zone"/>, today if it is still ahead
    /// (or exactly now), otherwise tomorrow. Long-period jobs: only the minutes part of <paramref name="time"/> from now
    /// (a legacy quirk kept as is: "1:30" waits 30 minutes); zero minutes means never (the old timer threw).
    /// Unlike the old timer, the wait is measured in real time, so a DST change does not shift a daily job by an hour.
    /// </summary>
    public static TimeSpan? Delay(JobTime time, bool longPeriod, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        if (time.Value is not { } value)
        {
            return null;
        }

        if (longPeriod)
        {
            return value.Minutes == 0 ? null : TimeSpan.FromMinutes(value.Minutes);
        }

        var local = TimeZoneInfo.ConvertTime(now, zone);
        var at = new TimeSpan(value.Hours, value.Minutes, 0);
        var target = ToInstant(local.Date + at, zone);
        if (target < now)
        {
            target = ToInstant(local.Date.AddDays(1) + at, zone);
        }

        return target - now;
    }

    /// <summary>The instant of a wall-clock time: a skipped time moves on by the gap, a repeated one takes its first occurrence.</summary>
    private static DateTimeOffset ToInstant(DateTime wall, TimeZoneInfo zone)
    {
        wall = DateTime.SpecifyKind(wall, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(wall))
        {
            var rule = zone.GetAdjustmentRules().FirstOrDefault(r => r.DateStart <= wall && wall <= r.DateEnd);
            var gap = rule?.DaylightDelta ?? TimeSpan.FromHours(1);
            var after = wall + gap;
            return new DateTimeOffset(after, zone.GetUtcOffset(after));
        }

        if (zone.IsAmbiguousTime(wall))
        {
            var first = zone.GetAmbiguousTimeOffsets(wall).Max();
            return new DateTimeOffset(wall, first);
        }

        return new DateTimeOffset(wall, zone.GetUtcOffset(wall));
    }
}
