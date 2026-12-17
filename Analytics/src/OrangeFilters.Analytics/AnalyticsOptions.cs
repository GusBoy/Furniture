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
    /// <summary>When the nightly job runs, server time (design, decision 7).</summary>
    public TimeOnly NightlyAt { get; set; } = new(3, 0);
    /// <summary>The nightly job runs only with a jobs connection, and can be switched off (the ingest specs do).</summary>
    public bool RunNightly { get; set; } = true;
    /// <summary>The server key FilterAppWeb sends to POST /a (environment only, AD-7). Without it, /a is not served.</summary>
    public string? AdminKey { get; set; }
    /// <summary>The HMAC key of user_hash (environment only, AD-7). Without it, /a is not served.</summary>
    public string? UserHashKey { get; set; }
}
