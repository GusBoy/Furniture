using Shipper.Application.Contracts;
using Shipper.Application.Freight;
using Shipper.Application.Options;

namespace Shipper.Application.Rates;

/// <summary>Turns FreightClub's quotes into the quotes the shopper sees (filters, names, markup, order).</summary>
public static class QuoteSelector
{
    public static IReadOnlyList<RateQuote> Select(
        IReadOnlyList<FreightQuote> quotes,
        string chargeUnit,
        IReadOnlyList<string> serviceLevels,
        QuoteOptions options,
        int dispatchDays,
        string dispatchDate) => throw new NotImplementedException();
}
