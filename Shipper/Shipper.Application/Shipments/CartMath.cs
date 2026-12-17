using Shipper.Application.Contracts;
using Shipper.Application.Freight;

namespace Shipper.Application.Shipments;

/// <summary>The unit and problem conventions both legacy builders shared.</summary>
internal static class CartMath
{
    /// <summary>FreightClub wants "Inch"; other units go as BigCommerce sends them.</summary>
    public static string? DimensionUnit(string? units) => units == "in" ? "Inch" : units;

    public static string? Upper(string? value) => value?.ToUpperInvariant();

    public static FreightDimension CartDimension(CartItem item) =>
        new(DimensionUnit(item.Height?.Units), item.Length?.Value ?? 0, item.Width?.Value ?? 0, item.Height?.Value ?? 0);

    public static FreightWeight CartWeight(CartItem item) => new(Upper(item.Weight?.Units), item.Weight?.Value ?? 0);

    public static RateMessage NoDimensions(string? sku) =>
        RateMessage.Error("There isn't dimensions of the product " + sku + ". Can't calculate delivery");
}
