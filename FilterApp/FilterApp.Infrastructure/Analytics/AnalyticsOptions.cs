namespace FilterApp.Infrastructure.Analytics;

/// <summary>
/// The analytics ingest ("Analytics" section). Endpoint is the storefront address of the ingest (https://…/e), which
/// also goes into the page config; the admin events go to the same address with /a in place of /e and the server key.
/// While either is missing or wrong the app sends nothing and publishes no analytics block, as before.
/// </summary>
public sealed class AnalyticsOptions
{
    public const string Section = "Analytics";

    public const int MinKeyLength = 16;

    public string Endpoint { get; set; } = string.Empty;

    /// <summary>The ingest's server key for POST /a. From the environment, never from a committed file.</summary>
    public string AdminKey { get; set; } = string.Empty;

    /// <summary>Events waiting to leave; more are dropped (and counted) rather than slow the admin.</summary>
    public int QueueCapacity { get; set; } = 1000;

    public int TimeoutMilliseconds { get; set; } = 2000;

    /// <summary>The storefront address, or null when it is not an https …/e address without query.</summary>
    public Uri? StorefrontUrl =>
        Uri.TryCreate(Endpoint?.Trim(), UriKind.Absolute, out var e) &&
        e.Scheme == Uri.UriSchemeHttps &&
        string.IsNullOrEmpty(e.Query) &&
        string.IsNullOrEmpty(e.Fragment) &&
        e.AbsolutePath.EndsWith("/e", StringComparison.Ordinal)
            ? e
            : null;

    /// <summary>https://host/path/e becomes https://host/path/a; null without a valid address or a key of 16+ characters.</summary>
    public Uri? AdminUrl
    {
        get
        {
            if (StorefrontUrl is not { } e || (AdminKey?.Trim().Length ?? 0) < MinKeyLength)
            {
                return null;
            }

            var path = e.AbsolutePath;
            return new UriBuilder(e) { Path = path[..^1] + "a" }.Uri;
        }
    }

    public bool IsConfigured => AdminUrl is not null;
}
