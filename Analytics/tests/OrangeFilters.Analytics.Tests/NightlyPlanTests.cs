using OrangeFilters.Analytics.Jobs;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

/// <summary>The dates the nightly job works with (design, decision 7): written first, before the job.</summary>
public sealed class NightlyPlanTests
{
    private static DateTimeOffset At(string utc) => DateTimeOffset.Parse(utc, System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void Keeps_the_current_month_and_three_before_it()
    {
        var names = new[] { "event_default", "event_2026_12", "event_2027_01", "event_2027_02", "event_2027_03", "event_2027_04", "event_2027_05", "event_2027_06", "event_x" };
        Assert.Equal(["event_2026_12", "event_2027_01"], NightlyPlan.PartitionsToDrop(names, At("2027-05-02T03:00:00Z")));
    }

    [Fact]
    public void A_new_month_drops_the_next_partition_only_then()
    {
        var names = new[] { "event_2027_01", "event_2027_02" };
        Assert.Empty(NightlyPlan.PartitionsToDrop(names, At("2027-04-30T23:59:59Z")));
        Assert.Equal(["event_2027_01"], NightlyPlan.PartitionsToDrop(names, At("2027-05-01T00:00:00Z")));
    }

    [Theory]
    [InlineData("2025-04-30", false)]
    [InlineData("2025-05-01", false)]
    [InlineData("2025-05-02", true)]
    [InlineData("2025-05-03", true)]
    public void Rollups_are_kept_two_years(string day, bool kept)
    {
        var cutoff = NightlyPlan.OldestRollupDay(At("2027-05-02T03:00:00Z"));
        Assert.Equal(kept, DateOnly.Parse(day, System.Globalization.CultureInfo.InvariantCulture) >= cutoff);
    }

    [Theory]
    [InlineData(29, false)]
    [InlineData(30, true)]
    [InlineData(31, true)]
    public void A_store_is_deleted_30_days_after_the_app_was_uninstalled(int daysAgo, bool deleted)
    {
        var now = At("2027-05-02T03:00:00Z");
        Assert.Equal(deleted, now.AddDays(-daysAgo) <= NightlyPlan.UninstalledBefore(now));
    }

    [Fact]
    public void Rolls_up_the_two_days_before_the_run_so_late_batches_and_west_coast_days_are_counted()
    {
        Assert.Equal([new DateOnly(2027, 1, 9), new DateOnly(2027, 1, 10)], NightlyPlan.DaysToRoll(new DateOnly(2027, 1, 11)));
    }

    [Fact]
    public void The_events_read_cover_every_time_zone_of_the_days()
    {
        var (from, to) = NightlyPlan.ReceivedWindow([new DateOnly(2027, 1, 9), new DateOnly(2027, 1, 10)]);
        Assert.Equal(At("2027-01-08T00:00:00Z"), from); // a day in UTC+14 starts 14 h before its UTC midnight
        Assert.Equal(At("2027-01-12T00:00:00Z"), to);   // a day in UTC-12 ends 12 h after its UTC midnight
    }

    [Theory]
    [InlineData("2027-01-10T12:00:00Z", "2027-01-11T03:00:00Z")]
    [InlineData("2027-01-11T02:59:59Z", "2027-01-11T03:00:00Z")]
    [InlineData("2027-01-11T03:00:00Z", "2027-01-12T03:00:00Z")]
    public void Runs_at_three_at_night_server_time(string now, string next) =>
        Assert.Equal(At(next), NightlyPlan.NextRun(At(now), TimeZoneInfo.Utc, new TimeOnly(3, 0)));

    [Fact]
    public void The_night_follows_the_server_time_zone()
    {
        var chisinau = TimeZoneInfo.FindSystemTimeZoneById("Europe/Chisinau"); // UTC+2 in winter
        Assert.Equal(At("2027-01-11T01:00:00Z"), NightlyPlan.NextRun(At("2027-01-10T12:00:00Z"), chisinau, new TimeOnly(3, 0)));
        Assert.Equal(new DateOnly(2027, 1, 11), NightlyPlan.RunDay(At("2027-01-11T01:00:00Z"), chisinau));
    }
}
