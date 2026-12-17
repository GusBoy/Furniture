namespace Admin.Auth;

/// <summary>Limits of <see cref="LoginThrottle"/>; the defaults are the lockout the old sites configured for Identity.</summary>
public sealed record LoginThrottleOptions
{
    public int MaxFailures { get; init; } = 5;

    public TimeSpan LockoutPeriod { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>How many user names are tracked at most, so random names cannot fill the memory.</summary>
    public int MaxTrackedNames { get; init; } = 10_000;
}

/// <summary>Locks a user name out for a while after repeated failed sign-ins. In memory, per process.</summary>
public sealed class LoginThrottle(TimeProvider time, LoginThrottleOptions? options = null)
{
    public LoginThrottleOptions Options { get; } = options ?? new LoginThrottleOptions();

    public bool IsLockedOut(string name) => throw new NotImplementedException();

    public void RecordFailure(string name) => throw new NotImplementedException();

    public void RecordSuccess(string name) => throw new NotImplementedException();

    internal TimeProvider Time { get; } = time;

    /// <summary>How many names have failures recorded now.</summary>
    internal int TrackedNames => throw new NotImplementedException();
}
