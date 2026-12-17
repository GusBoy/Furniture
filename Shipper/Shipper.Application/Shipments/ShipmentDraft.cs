using Shipper.Application.Contracts;
using Shipper.Application.Freight;

namespace Shipper.Application.Shipments;

/// <summary>What a cart turns into before the FreightClub call: the items to ship and the problems to show the shopper.</summary>
public sealed record ShipmentDraft(string OrderReference, FreightMoney TotalDeclaredValue, IReadOnlyList<RateMessage> Problems)
{
    public IReadOnlyList<FreightBox>? Boxes { get; init; }

    public IReadOnlyList<FreightPallet>? Pallets { get; init; }

    /// <summary>Furniture: whether any catalog item needs assembly (picks the service levels). Null: not known.</summary>
    public bool? NeedsAssembly { get; init; }
}

/// <summary>Turns the cart into boxes or pallets. One implementation per <see cref="Options.ShipmentSource"/>.</summary>
public interface IShipmentBuilder
{
    /// <summary>Null when nothing can be shipped (the legacy sites then answered with an empty body).</summary>
    /// <param name="storeId">The X-Store-Id header BigCommerce sends (used by the boats site).</param>
    Task<ShipmentDraft?> BuildAsync(RateRequest request, string? storeId, CancellationToken cancellationToken);
}
