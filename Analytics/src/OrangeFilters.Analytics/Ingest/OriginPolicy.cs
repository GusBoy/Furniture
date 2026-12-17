using OrangeFilters.Analytics.Stores;

namespace OrangeFilters.Analytics.Ingest;

/// <summary>
/// A batch counts only from the store's own pages (design, decision 6): https, the store's domain (with or without www.) or its
/// store-{hash}.mybigcommerce.com address. Not a defence against a determined forger (the key is in the page), only against noise.
/// </summary>
public static class OriginPolicy
{
    public static bool Allows(string? origin, StoreInfo store)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var o) || o.Scheme != Uri.UriSchemeHttps) return false;
        var host = StripWww(o.IdnHost);
        if (Uri.TryCreate(store.Domain.Contains("://", StringComparison.Ordinal) ? store.Domain : $"https://{store.Domain}", UriKind.Absolute, out var d)
            && string.Equals(host, StripWww(d.IdnHost), StringComparison.OrdinalIgnoreCase))
            return true;
        return !string.IsNullOrEmpty(store.StoreHash)
            && string.Equals(host, $"store-{store.StoreHash}.mybigcommerce.com", StringComparison.OrdinalIgnoreCase);
    }

    private static string StripWww(string host) => host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host[4..] : host;
}
