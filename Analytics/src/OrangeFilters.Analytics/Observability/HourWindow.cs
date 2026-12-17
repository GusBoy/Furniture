namespace OrangeFilters.Analytics.Observability;

/// <summary>A count over the last 60 minutes, in one-minute buckets.</summary>
public sealed class HourWindow(TimeProvider clock)
{
    private const int Minutes = 60;
    private readonly long[] _minute = new long[Minutes];
    private readonly long[] _count = new long[Minutes];
    private readonly Lock _lock = new();

    private long NowMinute => clock.GetUtcNow().ToUnixTimeSeconds() / 60;

    public void Add(long n)
    {
        var minute = NowMinute;
        var slot = (int)(minute % Minutes);
        lock (_lock)
        {
            if (_minute[slot] != minute) { _minute[slot] = minute; _count[slot] = 0; }
            _count[slot] += n;
        }
    }

    public long Total
    {
        get
        {
            var now = NowMinute;
            long total = 0;
            lock (_lock)
                for (var i = 0; i < Minutes; i++)
                    if (now - _minute[i] < Minutes) total += _count[i];
            return total;
        }
    }
}
