using Microsoft.Extensions.Options;
using Shipper.Application.Contracts;
using Shipper.Application.Options;

namespace Shipper.Application.Shipments;

/// <summary>Boats site (legacy ShipperProviderIndependence): one pallet per imported product in the cart.</summary>
public sealed partial class StoreProductShipmentBuilder(IStoreProductCatalog products, IOptions<ShipperOptions> options) : IShipmentBuilder
{
    public Task<ShipmentDraft?> BuildAsync(RateRequest request, string? storeId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
