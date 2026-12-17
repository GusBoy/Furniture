namespace OrangeFilters.Analytics;

/// <summary>Section "Analytics" of the configuration (appsettings and environment variables, AD-7). No addresses or secrets here.</summary>
public sealed class AnalyticsOptions
{
    public const string Section = "Analytics";

    /// <summary>Events waiting to be written before new ones are dropped.</summary>
    public int QueueCapacity { get; set; } = 10_000;
    public int WriteBatchSize { get; set; } = 1_000;
    public TimeSpan WriteInterval { get; set; } = TimeSpan.FromSeconds(2);
    /// <summary>Batches per minute from one IP with one key.</summary>
    public int RateLimitPerMinute { get; set; } = 120;
    /// <summary>Addresses of the reverse proxies (IIS) whose X-Forwarded-For is trusted.</summary>
    public IList<string> KnownProxies { get; } = [];
}
