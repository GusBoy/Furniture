using System.Reflection;
using FurnitureService;
using FurnitureWorker.Application.Scheduling;

namespace FurnitureWorker.Tests.Characterization;

/// <summary>
/// The legacy FSTask (FurnitureService/Task.cs, linked into LegacyJobs) and NextRun, side by side on the real clock:
/// the interval the old timer was set to must be the delay NextRun gives, away from a DST change.
/// </summary>
public sealed class FsTaskTimerTests
{
    private static readonly FieldInfo TimerField =
        typeof(FSTask).GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new InvalidOperationException("FSTask has no timer field");

    private static TimeSpan? LegacyInterval(FSTask task)
    {
        task.action = () => { };
        task.StartTimer();
        try
        {
            return TimerField.GetValue(task) is System.Timers.Timer timer ? TimeSpan.FromMilliseconds(timer.Interval) : null;
        }
        finally
        {
            task.StopTimer();
        }
    }

    private static void SkipNearDstChange()
    {
        var zone = TimeZoneInfo.Local;
        var now = DateTimeOffset.Now;
        Assert.SkipWhen(
            zone.GetUtcOffset(now) != zone.GetUtcOffset(now.AddHours(25)),
            "A DST change is less than a day away; the legacy timer is off by an hour then (see NextRunTests).");
    }

    [Theory]
    [InlineData(2)]
    [InlineData(-2)] // already past: tomorrow
    [InlineData(10)]
    public void Daily_jobs_wait_as_long_as_the_legacy_timer(int hoursFromNow)
    {
        SkipNearDstChange();
        var at = DateTime.Now.AddHours(hoursFromNow);
        var setting = new TimeSpan(at.Hour, at.Minute, 0);

        var expected = NextRun.Delay(new JobTime(setting), longPeriod: false, DateTimeOffset.Now, TimeZoneInfo.Local);
        var legacy = LegacyInterval(new FSTask(setting));

        Assert.NotNull(expected);
        Assert.NotNull(legacy);
        Assert.InRange((legacy.Value - expected.Value).Duration(), TimeSpan.Zero, TimeSpan.FromSeconds(2));
    }

    [Theory]
    [InlineData(0, 30)]
    [InlineData(1, 30)]
    public void Long_period_jobs_wait_as_long_as_the_legacy_timer(int hours, int minutes)
    {
        var setting = new TimeSpan(hours, minutes, 0);

        var expected = NextRun.Delay(new JobTime(setting), longPeriod: true, DateTimeOffset.Now, TimeZoneInfo.Local);
        var legacy = LegacyInterval(new FSTask(setting, useLongPeriod: true));

        Assert.NotNull(expected);
        Assert.NotNull(legacy);
        Assert.InRange((legacy.Value - expected.Value).Duration(), TimeSpan.Zero, TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void An_empty_setting_set_no_legacy_timer_and_has_no_next_run()
    {
        Assert.Null(LegacyInterval(new FSTask()));
        Assert.Null(NextRun.Delay(JobTime.Never, longPeriod: false, DateTimeOffset.Now, TimeZoneInfo.Local));
    }

    [Fact]
    public void A_long_period_of_zero_minutes_ran_again_at_once_in_the_legacy_timer_and_now_never_runs()
    {
        // FSTask read DateTime.Now twice, so "now + 0 minutes - now" is zero (Timer throws) or a few ticks (the job
        // runs again at once and, as it restarts its own timer, again and again).
        var setting = new TimeSpan(2, 0, 0);
        TimeSpan? legacy = null;

        var error = Record.Exception(() => legacy = LegacyInterval(new FSTask(setting, useLongPeriod: true)));

        Assert.True(error is ArgumentException || legacy < TimeSpan.FromSeconds(1), "legacy interval: " + legacy);
        Assert.Null(NextRun.Delay(new JobTime(setting), longPeriod: true, DateTimeOffset.Now, TimeZoneInfo.Local));
    }
}
