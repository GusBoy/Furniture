using System.Collections.Concurrent;

namespace OrangeFilters.Analytics.Ingest;

/// <summary>
/// Batch ids seen in the last hour (design, decision 11): a batch that arrives twice (beacon and fetch, a proxy retry) is written
/// once. In memory only; a rare repeat after a restart is removed when reading (DISTINCT ON page_view_id, seq).
/// </summary>
public sealed class BidCache(TimeProvider clock, TimeSpan ttl)
{
    private readonly ConcurrentDictionary<Guid, DateTimeOffset> _seen = new();
    private DateTimeOffset _nextSweep = DateTimeOffset.MinValue;

    /// <returns>true the first time this id is seen within the time to live</returns>
    public bool FirstTime(Guid batchId)
    {
        var now = clock.GetUtcNow();
        Sweep(now);
        var fresh = true;
        _seen.AddOrUpdate(batchId, now, (_, seenAt) =>
        {
            if (now - seenAt < ttl) { fresh = false; return seenAt; }
            return now;
        });
        return fresh;
    }

    private void Sweep(DateTimeOffset now)
    {
        if (now < _nextSweep) return;
        _nextSweep = now + TimeSpan.FromMinutes(5);
        foreach (var (id, at) in _seen)
            if (now - at >= ttl) _seen.TryRemove(id, out _);
    }
}
