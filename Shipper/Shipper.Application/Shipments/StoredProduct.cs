using BigCommerce.Apps.Stores;

namespace Shipper.Application.Shipments;

/// <summary>
/// A product the merchant imported on the boats app page (legacy ProductViewModel, kept in App_Data/Products-{store}.bin).
/// Sizes are rounded to 2 decimals at import, as before.
/// </summary>
public sealed record StoredProduct(
    int Id,
    string Sku,
    string? Name,
    string? Price,
    double Weight,
    double Width,
    double Depth,
    double Height,
    float? CostPrice,
    string? Upc,
    StoredProductUrl? CustomUrl);

public sealed record StoredProductUrl(string? Url, bool IsCustomized);

public interface IStoreProductCatalog
{
    /// <summary>The imported products of the store; empty when none were imported.</summary>
    Task<IReadOnlyList<StoredProduct>> GetAsync(StoreHash store, CancellationToken cancellationToken);

    /// <summary>Replaces the store's list.</summary>
    Task SaveAsync(StoreHash store, IReadOnlyList<StoredProduct> products, CancellationToken cancellationToken);
}
