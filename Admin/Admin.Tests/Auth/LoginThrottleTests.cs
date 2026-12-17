using Admin.Auth;
using Microsoft.Extensions.Time.Testing;

namespace Admin.Tests.Auth;

public sealed class LoginThrottleTests
{
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Five_failures_lock_the_name_out()
    {
        var throttle = new LoginThrottle(time);

        for (var i = 0; i < 4; i++)
        {
            throttle.RecordFailure("admin");
            Assert.False(throttle.IsLockedOut("admin"));
        }

        throttle.RecordFailure("admin");
        Assert.True(throttle.IsLockedOut("admin"));
    }

    [Fact]
    public void The_lockout_ends_after_the_period()
    {
        var throttle = new LoginThrottle(time);
        Fail(throttle, "admin", 5);

        time.Advance(TimeSpan.FromMinutes(5) - TimeSpan.FromSeconds(1));
        Assert.True(throttle.IsLockedOut("admin"));

        time.Advance(TimeSpan.FromSeconds(1));
        Assert.False(throttle.IsLockedOut("admin"));
    }

    [Fact]
    public void After_the_lockout_the_count_starts_again()
    {
        var throttle = new LoginThrottle(time);
        Fail(throttle, "admin", 5);
        time.Advance(TimeSpan.FromMinutes(5));

        throttle.RecordFailure("admin");

        Assert.False(throttle.IsLockedOut("admin"));
    }

    [Fact]
    public void Names_are_case_insensitive()
    {
        var throttle = new LoginThrottle(time);
        Fail(throttle, "Admin", 3);
        Fail(throttle, "ADMIN", 2);

        Assert.True(throttle.IsLockedOut("admin"));
    }

    [Fact]
    public void One_name_does_not_lock_another()
    {
        var throttle = new LoginThrottle(time);
        Fail(throttle, "admin", 5);

        Assert.False(throttle.IsLockedOut("ops.team"));
    }

    [Fact]
    public void A_success_clears_the_failures()
    {
        var throttle = new LoginThrottle(time);
        Fail(throttle, "admin", 4);

        throttle.RecordSuccess("admin");
        throttle.RecordFailure("admin");

        Assert.False(throttle.IsLockedOut("admin"));
    }

    [Fact]
    public void Old_failures_expire()
    {
        var throttle = new LoginThrottle(time);
        Fail(throttle, "admin", 4);
        time.Advance(TimeSpan.FromMinutes(5));

        throttle.RecordFailure("admin");

        Assert.False(throttle.IsLockedOut("admin"));
    }

    [Fact]
    public void The_options_are_honoured()
    {
        var throttle = new LoginThrottle(time, new LoginThrottleOptions { MaxFailures = 2, LockoutPeriod = TimeSpan.FromMinutes(1) });
        Fail(throttle, "admin", 2);

        Assert.True(throttle.IsLockedOut("admin"));
        time.Advance(TimeSpan.FromMinutes(1));
        Assert.False(throttle.IsLockedOut("admin"));
    }

    [Fact]
    public void Tracked_names_are_capped_so_random_names_cannot_fill_memory()
    {
        var throttle = new LoginThrottle(time, new LoginThrottleOptions { MaxTrackedNames = 3 });
        Fail(throttle, "admin", 5);

        for (var i = 0; i < 50; i++)
        {
            throttle.RecordFailure("random" + i);
        }

        Assert.True(throttle.TrackedNames <= 3);
    }

    private static void Fail(LoginThrottle throttle, string name, int times)
    {
        for (var i = 0; i < times; i++)
        {
            throttle.RecordFailure(name);
        }
    }
}
