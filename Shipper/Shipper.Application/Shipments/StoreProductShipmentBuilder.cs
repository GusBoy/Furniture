using BigCommerce.Apps.Stores;
using Microsoft.Extensions.Options;
using Shipper.Application.Contracts;
using Shipper.Application.Freight;
using Shipper.Application.Options;

namespace Shipper.Application.Shipments;

/// <summary>Boats site (legacy ShipperProviderIndependence): one pallet per imported product in the cart.</summary>
public sealed class StoreProductShipmentBuilder(IStoreProductCatalog products, IOptions<ShipperOptions> options) : IShipmentBuilder
{
    public async Task<ShipmentDraft?> BuildAsync(RateRequest request, string? storeId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!StoreHash.TryParse(storeId, out var store))
        {
            return null;
        }

        var settings = options.Value.StoreProducts;
        var items = request.BaseOptions?.Items ?? [];
        var listed = await products.GetAsync(store, cancellationToken).ConfigureAwait(false);

        // As before: one entry per cart SKU that the merchant listed (a SKU twice in the cart gives two pallets).
        var found = items
            .Select(item => listed.FirstOrDefault(p => p.Sku == item.Sku))
            .OfType<StoredProduct>()
            .ToList();
        if (found.Count == 0)
        {
            return null;
        }

        float total = 0;
        var currency = string.Empty;
        var pallets = new List<FreightPallet>();
        foreach (var product in found)
        {
            var item = items.First(i => i.Sku == product.Sku);
            currency = CartMath.Upper(item.DeclaredValue?.Currency) ?? string.Empty;
            var pallet = new FreightPallet(
                product.Name,
                product.Sku,
                item.Quantity,
                new FreightMoney(item.DeclaredValue?.Currency, item.DeclaredValue?.Amount ?? 0),
                CartMath.CartDimension(item),
                CartMath.CartWeight(item),
                [settings.CategoryId],
                settings.FreightClass,
                Condition: "New",
                CartonCount: 1,
                DoNotStack: true)
            {
                UpcCode = string.Empty,
            };
            total += pallet.DeclaredValue.Value * pallet.Quantity;
            pallets.Add(pallet);
        }

        var problems = new List<RateMessage>();
        List<FreightBox>? boxes = null;
        if (settings.IncludeOtherCartItems)
        {
            boxes = [];
            foreach (var item in items.Where(i => !pallets.Any(p => p.Sku == i.Sku)))
            {
                var box = new FreightBox(
                    item.Name,
                    item.Sku ?? string.Empty,
                    item.Quantity,
                    settings.CategoryId,
                    new FreightMoney(CartMath.Upper(item.DeclaredValue?.Currency), item.DeclaredValue?.Amount ?? 0),
                    CartMath.CartDimension(item),
                    CartMath.CartWeight(item))
                {
                    UpcCode = string.Empty,
                };

                // Counted before the size check, as before.
                total += box.DeclaredValue.Value * box.Quantity;
                if (box.Dimension.Volume == 0)
                {
                    problems.Add(CartMath.NoDimensions(item.Sku));
                    continue;
                }

                boxes.Add(box);
            }
        }

        var destination = request.BaseOptions?.Destination;
        return new ShipmentDraft(destination?.Zip + " " + destination?.Street1, new FreightMoney(currency, total), problems)
        {
            Pallets = pallets,
            Boxes = boxes,
        };
    }
}
