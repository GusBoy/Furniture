namespace FurnitureWorker.Application.Boxes;

/// <summary>
/// The boxes of one SKU, as the legacy SkuBoxesDTO (same property names and order, so the JSON the shipping-rate apps
/// read is unchanged).
/// </summary>
public sealed record SkuBox(string? ComplexSku, string? Category, string? Boxes, int IsAssembly);
