namespace Shipper.Application.Shipments;

/// <summary>One shipping box of a catalog product (FurnitureCommon.Algo.Box). Inches, pounds, base price in USD.</summary>
public sealed record CatalogBox(float Height, float Width, float Depth, float Weight, float BasePrice);

/// <summary>A furniture product with its boxes (ProductImported.ComplexSku, CategoryWondersign, Boxes, assembly flag).</summary>
public sealed record CatalogProduct(string Sku, string? Category, IReadOnlyList<CatalogBox> Boxes, bool NeedsAssembly);

public interface IBoxCatalog
{
    /// <summary>The products found for these SKUs; unknown SKUs are simply missing.</summary>
    Task<IReadOnlyList<CatalogProduct>> FindAsync(IReadOnlyCollection<string> skus, CancellationToken cancellationToken);
}
