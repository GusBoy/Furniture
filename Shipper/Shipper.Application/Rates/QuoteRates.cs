using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shipper.Application.Contracts;
using Shipper.Application.Freight;
using Shipper.Application.Options;
using Shipper.Application.Shipments;

namespace Shipper.Application.Rates;

/// <summary>
/// The rate call: local delivery, else cart → shipment → FreightClub → quotes. Returns null where the legacy sites
/// answered with an empty body (unknown store, nothing to ship, FreightClub unreachable, malformed request).
/// </summary>
public sealed partial class QuoteRates(
    IShipmentBuilder builder,
    IFreightRateService freight,
    LocalDeliveryRule localDelivery,
    DispatchClock clock,
    IOptions<ShipperOptions> options,
    ILogger<QuoteRates> logger)
{
    internal const string DeliveryTimeNote = "Delivery time starts from the day the goods are shipped.";
    internal const string ErrorText = "Error Retrieving Data, please contact the store administrator ID of the error:";

    public Task<RateResponse?> HandleAsync(RateRequest request, string? storeId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
