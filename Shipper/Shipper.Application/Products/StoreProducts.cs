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
    public static IReadOnlyList<string> ParseSkus(string? input) => throw new NotImplementedException();

    public Task<ImportResult> HandleAsync(StoreHash store, string? skusInput, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
