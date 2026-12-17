using Shipper.Application.Contracts;
using Shipper.Application.Freight;
using Shipper.Application.Options;

namespace Shipper.Application.Rates;

/// <summary>Turns FreightClub's quotes into the quotes the shopper sees (filters, names, markup, order).</summary>
public static class QuoteSelector
{
    /// <summary>The code of the store's own quotes (local delivery, local pickup).</summary>
    internal const string OwnCode = "own";

    public static IReadOnlyList<RateQuote> Select(
        IReadOnlyList<FreightQuote> quotes,
        string chargeUnit,
        IReadOnlyList<string> serviceLevels,
        QuoteOptions options,
        int dispatchDays,
        string dispatchDate)
    {
        ArgumentNullException.ThrowIfNull(quotes);
        ArgumentNullException.ThrowIfNull(chargeUnit);
        ArgumentNullException.ThrowIfNull(serviceLevels);
        ArgumentNullException.ThrowIfNull(options);

        var currency = chargeUnit.ToUpperInvariant();
        var preferredOnly = options.PreferredCarriers.Count > 0;
        var shown = Collect(quotes, currency, serviceLevels, options, dispatchDays, dispatchDate, preferredOnly);

        // The boats site meant to fall back to every carrier when no preferred one quoted; the legacy loop never did (Q-14).
        if (preferredOnly && options.FallbackToAllCarriers && !shown.Any(q => q.ServiceLevel is not null))
        {
            shown = Collect(quotes, currency, serviceLevels, options, dispatchDays, dispatchDate, preferredOnly: false);
        }

        // OrderBy is stable: equal costs keep FreightClub's order, as before.
        var byCost = shown.OrderBy(q => q.Cost.Amount).ToList();
        if (options.Ordering == QuoteOrdering.ByCost)
        {
            return byCost;
        }

        // One per service level, in the configured order. The local pickup has no level, so it drops out (as before).
        return [.. serviceLevels
            .Select(level => byCost.FirstOrDefault(q => q.ServiceLevel == level))
            .OfType<RateQuote>()];
    }

    private static List<RateQuote> Collect(
        IReadOnlyList<FreightQuote> quotes,
        string currency,
        IReadOnlyList<string> serviceLevels,
        QuoteOptions options,
        int dispatchDays,
        string dispatchDate,
        bool preferredOnly)
    {
        var shown = new List<RateQuote>();
        if (options.LocalPickup.Enabled)
        {
            shown.Add(new RateQuote
            {
                Code = OwnCode,
                RateId = "1",
                DisplayName = options.LocalPickup.DisplayName,
                Cost = new RateCost(currency, 0),
                TransitTime = TransitTime.BusinessDays(dispatchDays),
                DispatchDate = dispatchDate,
            });
        }

        foreach (var quote in quotes)
        {
            if (options.IgnoredCarriers.Contains(quote.CarrierScac ?? string.Empty))
            {
                continue;
            }

            if (quote.ServiceLevel is null || !serviceLevels.Contains(quote.ServiceLevel))
            {
                continue;
            }

            if (preferredOnly && !options.PreferredCarriers.Contains(quote.CarrierScac ?? string.Empty))
            {
                continue;
            }

            shown.Add(Shown(quote, currency, options, dispatchDays, dispatchDate));

            // Legacy cap: counted in FreightClub's order, before sorting, with the pickup included.
            if (shown.Count == options.MaxQuotes)
            {
                break;
            }
        }

        return shown;
    }

    private static RateQuote Shown(FreightQuote quote, string currency, QuoteOptions options, int dispatchDays, string dispatchDate)
    {
        var level = quote.ServiceLevel!;
        var name = options.ServiceLevelNames.GetValueOrDefault(level) ?? quote.ServiceLevelDescription;
        if (options.ShowCarrierName)
        {
            name = (quote.CarrierName ?? string.Empty).TrimEnd('.') + " - " + name + " ";
        }

        var cost = quote.NetCharge;
        if (options.MarkupFactor != 0)
        {
            cost *= options.MarkupFactor;
        }

        if (options.RoundCost)
        {
            // Math.Round rounds half to even, as the legacy code did.
            cost = (float)Math.Round((double)cost);
        }

        return new RateQuote
        {
            Code = quote.CarrierScac,
            RateId = quote.CarrierId?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
            DisplayName = name,
            Cost = new RateCost(currency, cost),
            TransitTime = TransitTime.BusinessDays(Convert.ToInt32(quote.TransitDays + dispatchDays)),
            DispatchDate = dispatchDate,
            ServiceLevel = level,
        };
    }
}
