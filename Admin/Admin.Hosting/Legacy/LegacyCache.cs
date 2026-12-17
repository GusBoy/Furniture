using System.Runtime.Caching;

namespace Admin.Hosting.Legacy;

/// <summary>
/// <c>HttpRuntime.Cache</c> for the legacy code: the same indexer, Insert and Remove, over the process-wide
/// <see cref="MemoryCache.Default"/> (System.Web's cache was process-wide as well).
/// </summary>
public sealed class LegacyCache
{
    /// <summary>As System.Web.Caching.Cache.NoAbsoluteExpiration.</summary>
    public static readonly DateTime NoAbsoluteExpiration = DateTime.MaxValue;

    /// <summary>As System.Web.Caching.Cache.NoSlidingExpiration.</summary>
    public static readonly TimeSpan NoSlidingExpiration = TimeSpan.Zero;

    private readonly ObjectCache cache;

    public LegacyCache(ObjectCache cache) => this.cache = cache ?? throw new ArgumentNullException(nameof(cache));

    public static LegacyCache Instance { get; } = new(MemoryCache.Default);

    public object? this[string key]
    {
        get => cache.Get(key);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            cache.Set(key, value, ObjectCache.InfiniteAbsoluteExpiration);
        }
    }

    public void Insert(string key, object value) => this[key] = value;

    /// <summary>As Cache.Insert(key, value, dependencies, absoluteExpiration, slidingExpiration); dependencies are not supported.</summary>
    public void Insert(string key, object value, object? dependencies, DateTime absoluteExpiration, TimeSpan slidingExpiration)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (dependencies is not null)
        {
            throw new NotSupportedException("Cache dependencies are not supported.");
        }

        var policy = new CacheItemPolicy();
        if (slidingExpiration != NoSlidingExpiration)
        {
            policy.SlidingExpiration = slidingExpiration;
        }
        else if (absoluteExpiration != NoAbsoluteExpiration)
        {
            policy.AbsoluteExpiration = new DateTimeOffset(absoluteExpiration.ToUniversalTime(), TimeSpan.Zero);
        }

        cache.Set(key, value, policy);
    }

    public object? Remove(string key) => cache.Remove(key);
}
