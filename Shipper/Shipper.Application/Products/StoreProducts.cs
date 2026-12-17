using BigCommerce.Apps.Stores;
using Microsoft.Extensions.Logging;
using Shipper.Application.Install;
using Shipper.Application.Shipments;

namespace Shipper.Application.Products;

/// <summary>Reads a product by SKU from the store's catalog (BigCommerce v3/catalog/products?sku=).</summary>
public interface IBigCommerceCatalog
{
    /// <summary>Null when the store has no product with exactly this SKU (case-insensitive, as before).</summary>
    Task<StoredProduct?> FindBySkuAsync(StoreHash store, string accessToken, string sku, CancellationToken cancellationToken);
}

public abstract record ImportResult
{
    private ImportResult()
    {
    }

    public sealed record Imported(IReadOnlyList<StoredProduct> Products, IReadOnlyList<string> NotFound) : ImportResult;

    /// <summary>The input held no SKU; the saved list is unchanged.</summary>
    public sealed record NoSkus(IReadOnlyList<StoredProduct> Products) : ImportResult;

    public sealed record NotInstalled : ImportResult;
}

/// <summary>
/// The boats app page: the merchant lists the SKUs that ship on pallets; each is read from BigCommerce and the list replaces
/// the saved one (legacy Load POST).
/// </summary>
public sealed partial class ImportStoreProducts(
    IInstallationStore installations,
    IBigCommerceCatalog catalog,
    IStoreProductCatalog products,
    ILogger<ImportStoreProducts> logger)
{
    /// <summary>Comma- or line-separated SKUs, trimmed, empty entries dropped (legacy parsing).</summary>
    public static IReadOnlyList<string> ParseSkus(string? input) =>
        (input ?? string.Empty)
            .Split([',', '\r', '\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The saved list, for the page before anything is posted.</summary>
    public Task<IReadOnlyList<StoredProduct>> ListAsync(StoreHash store, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        return products.GetAsync(store, cancellationToken);
    }

    public async Task<ImportResult> HandleAsync(StoreHash store, string? skusInput, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        var installation = await installations.FindAsync(store, cancellationToken).ConfigureAwait(false);
        if (installation is null)
        {
            return new ImportResult.NotInstalled();
        }

        var skus = ParseSkus(skusInput);
        if (skus.Count == 0)
        {
            return new ImportResult.NoSkus(await products.GetAsync(store, cancellationToken).ConfigureAwait(false));
        }

        var found = new List<StoredProduct>();
        var notFound = new List<string>();
        foreach (var sku in skus)
        {
            var product = await catalog.FindBySkuAsync(store, installation.AccessToken, sku, cancellationToken).ConfigureAwait(false);
            if (product is null)
            {
                notFound.Add(sku);
            }
            else
            {
                found.Add(product);
            }
        }

        await products.SaveAsync(store, found, cancellationToken).ConfigureAwait(false);
        LogImported(store.Value, found.Count, notFound.Count);
        return new ImportResult.Imported(found, notFound);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Store {Store} listed {Found} products to ship; {Missing} SKUs not found")]
    private partial void LogImported(string store, int found, int missing);
}
