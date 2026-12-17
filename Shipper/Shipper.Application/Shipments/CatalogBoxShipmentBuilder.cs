using Microsoft.Extensions.Options;
using Shipper.Application.Contracts;
using Shipper.Application.Options;

namespace Shipper.Application.Shipments;

/// <summary>Furniture site (legacy ShipperProvider): one FreightClub box per catalog box of every cart item.</summary>
public sealed partial class CatalogBoxShipmentBuilder(IBoxCatalog catalog, IOptions<ShipperOptions> options) : IShipmentBuilder
{
    public Task<ShipmentDraft?> BuildAsync(RateRequest request, string? storeId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    /// <summary>Legacy GetSmartCategory.</summary>
    internal static string CategoryOf(string sku, string? category, string coasterPrefix) => throw new NotImplementedException();
}
