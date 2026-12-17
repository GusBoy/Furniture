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

    public async Task<RateResponse?> HandleAsync(RateRequest request, string? storeId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.BaseOptions is not { Origin: { } origin, Destination: { } destination, Items.Count: > 0 }
            || string.IsNullOrEmpty(origin.AddressType)
            || string.IsNullOrEmpty(destination.AddressType))
        {
            LogMalformed();
            return null;
        }

        var settings = options.Value;
        var dispatch = clock.DispatchMoment();
        if (localDelivery.TryQuote(request, dispatch) is { } local)
        {
            return local;
        }

        var draft = await builder.BuildAsync(request, storeId, cancellationToken).ConfigureAwait(false);
        if (draft is null)
        {
            LogNothingToShip(storeId);
            return null;
        }

        var freightRequest = new FreightRateRequest(
            draft.OrderReference,
            DateOnly.FromDateTime(dispatch.DateTime),
            Location(origin, trim: false),
            Location(destination, trim: true),
            draft.TotalDeclaredValue,
            settings.Freight.ServiceLevel)
        {
            Accessorials = settings.Freight.Accessorials is { Count: > 0 } accessorials ? accessorials : null,
            Boxes = draft.Boxes,
            Pallets = draft.Pallets,
        };

        var result = await freight.GetRatesAsync(freightRequest, cancellationToken).ConfigureAwait(false);
        switch (result)
        {
            case FreightRateResult.Refused refused:
                var id = Guid.NewGuid();
                LogRefused(id, refused.Error);
                return new RateResponse
                {
                    QuoteId = "error" + id,
                    Messages = [RateMessage.Error(ErrorText + id)],
                    CarrierQuotes = [],
                };

            case FreightRateResult.Quoted quoted:
                return Answer(quoted, draft, settings, dispatch);

            default:
                return null;
        }
    }

    private static RateResponse? Answer(FreightRateResult.Quoted quoted, ShipmentDraft draft, ShipperOptions settings, DateTimeOffset dispatch)
    {
        IReadOnlyList<CarrierQuotes>? carrierQuotes = null;
        if (quoted.Quotes is not null)
        {
            if (quoted.ChargeUnit is null)
            {
                // The legacy code threw on the missing unit and answered with an empty body.
                return null;
            }

            var levels = draft.NeedsAssembly == false && settings.Quotes.ServiceLevelsWithoutAssembly.Count > 0
                ? settings.Quotes.ServiceLevelsWithoutAssembly
                : settings.Quotes.ServiceLevels;
            carrierQuotes =
            [
                new CarrierQuotes
                {
                    CarrierInfo = new CarrierInfo(settings.CarrierCode, settings.CarrierDisplayName),
                    Quotes = QuoteSelector.Select(
                        quoted.Quotes,
                        quoted.ChargeUnit,
                        levels,
                        settings.Quotes,
                        settings.DispatchDays,
                        DispatchClock.Format(dispatch)),
                },
            ];
        }

        return new RateResponse
        {
            QuoteId = quoted.QuoteId,
            Messages = [RateMessage.Info(DeliveryTimeNote), .. draft.Problems],
            CarrierQuotes = carrierQuotes,
        };
    }

    private static FreightLocation Location(RateAddress address, bool trim) =>
        new(
            trim ? address.Street1?.Trim() : address.Street1,
            trim ? address.Street2?.Trim() : address.Street2,
            address.City,
            address.Zip,
            address.CountryIso2,
            FirstCharToUpper(address.AddressType!));

    private static string FirstCharToUpper(string text) =>
        string.Concat(text[..1].ToUpperInvariant(), text.AsSpan(1));

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rate request without origin, destination, address type or items")]
    private partial void LogMalformed();

    [LoggerMessage(Level = LogLevel.Information, Message = "Nothing to ship for store {StoreId}")]
    private partial void LogNothingToShip(string? storeId);

    [LoggerMessage(Level = LogLevel.Error, Message = "FreightClub refused the rate request; error id {ErrorId}: {Error}")]
    private partial void LogRefused(Guid errorId, string error);
}
