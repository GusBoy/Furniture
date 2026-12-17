using Microsoft.Extensions.Options;
using Shipper.Application.Contracts;
using Shipper.Application.Freight;
using Shipper.Application.Options;

namespace Shipper.Application.Shipments;

/// <summary>Furniture site (legacy ShipperProvider): one FreightClub box per catalog box of every cart item.</summary>
public sealed class CatalogBoxShipmentBuilder(IBoxCatalog catalog, IOptions<ShipperOptions> options) : IShipmentBuilder
{
    public async Task<ShipmentDraft?> BuildAsync(RateRequest request, string? storeId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var settings = options.Value.CatalogBoxes;
        var items = request.BaseOptions?.Items ?? [];

        // BigCommerce adds "[variant id]" to the SKU; the catalog knows the product SKU.
        var lines = items.Select(item => (Item: item, Sku: ProductSku(item.Sku))).ToList();
        var skus = lines.Select(l => l.Sku).Distinct(StringComparer.Ordinal).ToList();
        var found = await catalog.FindAsync(skus, cancellationToken).ConfigureAwait(false);
        var bySku = found.GroupBy(p => p.Sku, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        var boxes = new List<FreightBox>();
        var problems = new List<RateMessage>();
        float total = 0;
        var currency = string.Empty;

        foreach (var (item, sku) in lines)
        {
            // An SKU the catalog does not know ships as one box with the sizes and price from the cart.
            var product = bySku.GetValueOrDefault(sku) ?? new CatalogProduct(
                sku,
                null,
                [new CatalogBox(item.Height?.Value ?? 0, item.Width?.Value ?? 0, item.Length?.Value ?? 0, item.Weight?.Value ?? 0, item.DeclaredValue?.Amount ?? 0)],
                NeedsAssembly: false);
            var category = CategoryOf(sku, product.Category, settings.CoasterSkuPrefix);

            for (var i = 0; i < product.Boxes.Count; i++)
            {
                var box = product.Boxes[i];
                var boxSku = sku + "[" + (i + 1) + "]";
                var multiplier = boxSku.StartsWith(settings.CoasterSkuPrefix, StringComparison.Ordinal)
                    ? settings.CoasterPriceMultiplier
                    : settings.PriceMultiplier;
                var price = (float)PriceRounding.RoundDownToNinetyNine(box.BasePrice * multiplier);

                // Legacy: each box counts once in the total whatever the quantity, also when it cannot ship.
                total += price;
                currency = CartMath.Upper(item.DeclaredValue?.Currency) ?? string.Empty;

                var freightBox = new FreightBox(
                    item.Name,
                    boxSku,
                    item.Quantity,
                    category,
                    new FreightMoney(currency, price),
                    new FreightDimension(CartMath.DimensionUnit(item.Height?.Units), box.Depth, box.Width, box.Height),
                    new FreightWeight(CartMath.Upper(item.Weight?.Units), box.Weight));

                if (freightBox.Dimension.Volume == 0)
                {
                    problems.Add(CartMath.NoDimensions(sku));
                    continue;
                }

                boxes.Add(freightBox);
            }
        }

        return new ShipmentDraft("c" + request.BaseOptions?.Customer?.CustomerId, new FreightMoney(currency, total), problems)
        {
            Boxes = boxes,
            NeedsAssembly = bySku.Values.Any(p => p.NeedsAssembly),
        };
    }

    /// <summary>Legacy GetSmartCategory.</summary>
    internal static string CategoryOf(string sku, string? category, string coasterPrefix)
    {
        if (category is not null && category.StartsWith("mattresses", StringComparison.OrdinalIgnoreCase))
        {
            return sku.StartsWith(coasterPrefix, StringComparison.Ordinal) ? FreightCategories.Mattress : FreightCategories.BoxedMattress;
        }

        return FreightCategories.CasedGoodsFurniture;
    }

    private static string ProductSku(string? sku)
    {
        sku ??= string.Empty;
        var bracket = sku.IndexOf('[', StringComparison.Ordinal);
        return bracket > 0 ? sku[..bracket] : sku;
    }
}
