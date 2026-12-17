using Microsoft.Extensions.Options;
using Shipper.Application.Contracts;
using Shipper.Application.Options;

namespace Shipper.Application.Rates;

/// <summary>Furniture: a flat local-delivery quote for zips in the zip list (legacy LocalDelivery).</summary>
public sealed class LocalDeliveryRule(ILocalDeliveryZones zones, IOptions<ShipperOptions> options)
{
    /// <summary>The local quote, or null when local delivery is off or the destination is not in the list.</summary>
    public RateResponse? TryQuote(RateRequest request, DateTimeOffset dispatch) => throw new NotImplementedException();
}
