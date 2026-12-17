using BigCommerceAPI;
using FilterApp.Application.Stores;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;

namespace FilterApp.Infrastructure.Analytics;

/// <summary>The store's storefront address, which the ingest keeps with the store (first event of a new store).</summary>
public interface IStoreDomains
{
    /// <summary>The https storefront address, or null when BigCommerce did not say. Never throws.</summary>
    Task<string?> DomainOfAsync(StoreRecord store, CancellationToken cancellationToken);
}

/// <summary>GET /v2/store through the legacy client, cached for six hours per store (as in the legacy app).</summary>
public sealed partial class BigCommerceStoreDomains(
    IOptions<BigCommerceOptions> bigCommerce, TimeProvider time, ILogger<BigCommerceStoreDomains> logger) : IStoreDomains
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(6);

    private readonly ConcurrentDictionary<string, (string Domain, DateTimeOffset Until)> cache = new(StringComparer.OrdinalIgnoreCase);

    public Task<string?> DomainOfAsync(StoreRecord store, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        var now = time.GetUtcNow();
        if (cache.TryGetValue(store.Store.Value, out var hit) && hit.Until > now)
        {
            return Task.FromResult<string?>(hit.Domain);
        }

        if (!store.CanCallApi)
        {
            return Task.FromResult<string?>(null);
        }

        try
        {
            var info = new BcApi(store.ClientId, store.Store.Value, store.AccessToken, bigCommerce.Value.ApiTimeoutSeconds * 1000).StoreGet();
            var domain = info?.secure_url?.Trim();
            if (string.IsNullOrEmpty(domain))
            {
                return Task.FromResult<string?>(null);
            }

            cache[store.Store.Value] = (domain, now + Lifetime);
            return Task.FromResult<string?>(domain);
        }
#pragma warning disable CA1031 // The legacy client throws plain exceptions; without a domain the event still goes.
        catch (Exception e)
#pragma warning restore CA1031
        {
            LogFailed(logger, e, store.Store.Value);
            return Task.FromResult<string?>(null);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Store {Store}: reading the store address failed")]
    private static partial void LogFailed(ILogger logger, Exception exception, string store);
}
