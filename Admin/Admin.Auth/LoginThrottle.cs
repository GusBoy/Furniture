namespace Admin.Auth;

/// <summary>Limits of <see cref="LoginThrottle"/>.</summary>
public sealed record LoginThrottleOptions
{
    public int MaxFailures { get; init; } = 5;

    /// <summary>How long a name stays locked, and how long a failure counts.</summary>
    public TimeSpan LockoutPeriod { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>How many user names are tracked at most, so random names cannot fill the memory.</summary>
    public int MaxTrackedNames { get; init; } = 10_000;
}

/// <summary>
/// Locks a user name out for a while after repeated failed sign-ins (the old sites had no limit at all). In memory, per
/// process: a restart clears it, which is acceptable for a site with a handful of operators.
/// </summary>
public sealed class LoginThrottle(TimeProvider time, LoginThrottleOptions? options = null)
{
    private readonly Dictionary<string, Entry> entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock gate = new();

    public LoginThrottleOptions Options { get; } = options ?? new LoginThrottleOptions();

    internal TimeProvider Time { get; } = time;

    /// <summary>How many names have failures recorded now.</summary>
    internal int TrackedNames
    {
        get
        {
            lock (gate)
            {
                return entries.Count;
            }
        }
    }

    public bool IsLockedOut(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var now = Time.GetUtcNow();
        lock (gate)
        {
            if (!entries.TryGetValue(name, out var entry))
            {
                return false;
            }

            if (entry.LockedUntil is { } until && until > now)
            {
                return true;
            }

            if (Expired(entry, now))
            {
                entries.Remove(name);
            }

            return false;
        }
    }

    public void RecordFailure(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var now = Time.GetUtcNow();
        lock (gate)
        {
            if (!entries.TryGetValue(name, out var entry) || Expired(entry, now))
            {
                if (!entries.ContainsKey(name) && !MakeRoom(now))
                {
                    return;
                }

                entry = new Entry(0, now, null);
            }

            var failures = entry.Failures + 1;
            entries[name] = new Entry(failures, entry.FirstFailure, failures >= Options.MaxFailures ? now + Options.LockoutPeriod : null);
        }
    }

    public void RecordSuccess(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        lock (gate)
        {
            entries.Remove(name);
        }
    }

    /// <summary>A lockout that has ended, or failures older than the period with no lockout.</summary>
    private bool Expired(Entry entry, DateTimeOffset now) =>
        entry.LockedUntil is { } until ? until <= now : entry.FirstFailure + Options.LockoutPeriod <= now;

    /// <summary>Frees a place for a new name: expired entries first, then the oldest unlocked one. False when all are locked.</summary>
    private bool MakeRoom(DateTimeOffset now)
    {
        if (entries.Count < Options.MaxTrackedNames)
        {
            return true;
        }

        foreach (var name in entries.Where(e => Expired(e.Value, now)).Select(e => e.Key).ToList())
        {
            entries.Remove(name);
        }

        if (entries.Count < Options.MaxTrackedNames)
        {
            return true;
        }

        var oldest = entries.Where(e => e.Value.LockedUntil is null).OrderBy(e => e.Value.FirstFailure).Select(e => e.Key).FirstOrDefault();
        if (oldest is null)
        {
            return false;
        }

        entries.Remove(oldest);
        return true;
    }

    private sealed record Entry(int Failures, DateTimeOffset FirstFailure, DateTimeOffset? LockedUntil);
}
