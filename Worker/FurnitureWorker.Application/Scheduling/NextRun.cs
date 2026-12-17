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
    public static TimeSpan? Delay(JobTime time, bool longPeriod, DateTimeOffset now, TimeZoneInfo zone) =>
        throw new NotImplementedException();
}
