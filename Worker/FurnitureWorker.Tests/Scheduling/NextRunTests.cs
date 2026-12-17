using FurnitureWorker.Application.Scheduling;

namespace FurnitureWorker.Tests.Scheduling;

/// <summary>
/// The FSTask.StartTimer rule as a function. Europe/Chisinau (the user's zone) has real DST changes: 2026-10-25 03:00
/// back to 02:00 (+03 → +02) and 2027-03-28 02:00 forward to 03:00 (+02 → +03).
/// </summary>
public sealed class NextRunTests
{
    private static readonly TimeZoneInfo Chisinau = TimeZoneInfo.FindSystemTimeZoneById("Europe/Chisinau");

    private static DateTimeOffset Winter(int month, int day, int hour, int minute = 0, int second = 0, int year = 2026) =>
        new(year, month, day, hour, minute, second, TimeSpan.FromHours(2));

    private static DateTimeOffset Summer(int month, int day, int hour, int minute = 0, int year = 2026) =>
        new(year, month, day, hour, minute, 0, TimeSpan.FromHours(3));

    private static TimeSpan? Daily(string time, DateTimeOffset now) => NextRun.Delay(JobTime.Parse(time), longPeriod: false, now, Chisinau);

    [Fact]
    public void A_time_still_ahead_today_runs_today() =>
        Assert.Equal(TimeSpan.FromHours(1), Daily("02:00", Winter(12, 17, 1)));

    [Fact]
    public void A_time_already_past_runs_tomorrow() =>
        Assert.Equal(TimeSpan.FromHours(23), Daily("02:00", Winter(12, 17, 3)));

    [Fact]
    public void Exactly_now_runs_now_like_the_legacy_greater_than_check() =>
        Assert.Equal(TimeSpan.Zero, Daily("02:00", Winter(12, 17, 2)));

    [Fact]
    public void Seconds_count() =>
        Assert.Equal(TimeSpan.FromSeconds(30), Daily("02:00", Winter(12, 17, 1, 59, 30)));

    [Fact]
    public void The_day_part_of_the_setting_is_ignored() =>
        Assert.Equal(TimeSpan.FromHours(1), Daily("1.02:00", Winter(12, 17, 1)));

    [Fact]
    public void The_time_is_read_in_the_given_zone_not_in_UTC()
    {
        // 01:00 in Chisinau is 23:00 UTC the day before; 02:00 local is one hour ahead either way.
        var now = Winter(12, 17, 1).ToOffset(TimeSpan.Zero);

        Assert.Equal(TimeSpan.FromHours(1), Daily("02:00", now));
    }

    [Fact]
    public void Clocks_going_forward_shorten_the_real_wait()
    {
        // 22:00 → 04:00 is six hours on the wall clock but five real hours (02:00 becomes 03:00). The legacy timer
        // waited six and ran at 05:00.
        Assert.Equal(TimeSpan.FromHours(5), Daily("04:00", Winter(3, 27, 22, year: 2027)));
    }

    [Fact]
    public void Clocks_going_back_lengthen_the_real_wait()
    {
        // 22:00 → 04:00 is six hours on the wall clock but seven real hours (03:00 becomes 02:00).
        Assert.Equal(TimeSpan.FromHours(7), Daily("04:00", Summer(10, 24, 22)));
    }

    [Fact]
    public void A_time_inside_the_skipped_hour_runs_at_the_same_minute_of_the_next_hour()
    {
        // 02:30 does not exist on 2027-03-28; it runs at 03:30 (+03), 2h30 after midnight (+02).
        Assert.Equal(new TimeSpan(2, 30, 0), Daily("02:30", Winter(3, 28, 0, year: 2027)));
    }

    [Fact]
    public void A_time_inside_the_repeated_hour_runs_at_its_first_occurrence()
    {
        // 02:30 happens twice on 2026-10-25; the first one (+03) is 2h30 after midnight (+03).
        Assert.Equal(new TimeSpan(2, 30, 0), Daily("02:30", Summer(10, 25, 0)));
    }

    [Theory]
    [InlineData("0:30", 30)]
    [InlineData("1:30", 30)] // only the minutes count, as in the legacy timer
    [InlineData("0:01", 1)]
    public void A_long_period_job_waits_the_minutes_of_its_setting(string time, int minutes) =>
        Assert.Equal(TimeSpan.FromMinutes(minutes), NextRun.Delay(JobTime.Parse(time), longPeriod: true, Winter(12, 17, 10), Chisinau));

    [Fact]
    public void A_long_period_job_with_zero_minutes_never_runs() =>
        Assert.Null(NextRun.Delay(JobTime.Parse("2:00"), longPeriod: true, Winter(12, 17, 10), Chisinau));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Never_has_no_next_run(bool longPeriod) =>
        Assert.Null(NextRun.Delay(JobTime.Never, longPeriod, Winter(12, 17, 10), Chisinau));
}
