using Microsoft.Extensions.Options;
using Shipper.Application.Contracts;
using Shipper.Application.Options;

namespace Shipper.Application.Rates;

/// <summary>Furniture: a flat local-delivery quote for zips in the zip list (legacy LocalDelivery).</summary>
public sealed class LocalDeliveryRule(ILocalDeliveryZones zones, IOptions<ShipperOptions> options)
{
    internal const string Available = "Local delivery available";

    /// <summary>The local quote, or null when local delivery is off or the destination is not in the list.</summary>
    public RateResponse? TryQuote(RateRequest request, DateTimeOffset dispatch)
    {
        ArgumentNullException.ThrowIfNull(request);
        var settings = options.Value;
        var local = settings.LocalDelivery;
        var zip = request.BaseOptions?.Destination?.Zip;
        if (!local.Enabled || string.IsNullOrEmpty(zip) || !zones.Contains(zip))
        {
            return null;
        }

        var quantity = request.BaseOptions!.Items?.Sum(i => i.Quantity) ?? 0;
        var cost = local.BasePayment;
        if (quantity > local.BaseLimit)
        {
            cost += (quantity - local.BaseLimit) * local.ForExtraProduct;
        }

        return new RateResponse
        {
            QuoteId = "local" + Guid.NewGuid(),
            Messages = [RateMessage.Info(Available)],
            CarrierQuotes =
            [
                new CarrierQuotes
                {
                    CarrierInfo = new CarrierInfo(settings.CarrierCode, settings.CarrierDisplayName),
                    Quotes =
                    [
                        new RateQuote
                        {
                            Code = QuoteSelector.OwnCode,
                            RateId = "1",
                            DisplayName = local.DisplayName,
                            Cost = new RateCost(local.Currency, cost),
                            TransitTime = TransitTime.BusinessDays(settings.DispatchDays),
                            DispatchDate = DispatchClock.Format(dispatch),
                        },
                    ],
                },
            ],
        };
    }
}
