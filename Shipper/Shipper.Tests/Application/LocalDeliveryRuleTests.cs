using Shipper.Application.Contracts;
using Shipper.Application.Options;
using Shipper.Application.Rates;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Application;

/// <summary>Furniture's own delivery for nearby zips (legacy LocalDelivery).</summary>
public sealed class LocalDeliveryRuleTests
{
    private static readonly DateTimeOffset Dispatch = new(2026, 12, 20, 15, 30, 0, TimeSpan.FromHours(-5));

    private readonly ShipperOptions options = Sites.Furniture();

    private RateResponse? Quote(string zip, params int[] quantities) =>
        new LocalDeliveryRule(new Zones("10001", "10002"), Opt.Of(options))
            .TryQuote(Carts.Request(zip, [.. quantities.Select((q, i) => Carts.Item("S" + i, quantity: q))]), Dispatch);

    [Fact]
    public void A_zip_in_the_list_gets_the_flat_local_quote()
    {
        var response = Quote("10001", 1, 2);

        Assert.NotNull(response);
        Assert.StartsWith("local", response.QuoteId, StringComparison.Ordinal);
        Assert.True(Guid.TryParse(response.QuoteId!["local".Length..], out _));
        Assert.Equal([RateMessage.Info("Local delivery available")], response.Messages);
        var carrier = Assert.Single(response.CarrierQuotes!);
        Assert.Equal(new CarrierInfo(Sites.FurnitureCarrier, "BB Shipping"), carrier.CarrierInfo);
        var quote = Assert.Single(carrier.Quotes);
        Assert.Equal("own", quote.Code);
        Assert.Equal("1", quote.RateId);
        Assert.Equal("Local(20 mil)", quote.DisplayName);
        Assert.Equal(new RateCost("USD", 99), quote.Cost);
        Assert.Equal(TransitTime.BusinessDays(3), quote.TransitTime);
        Assert.Equal("2026-12-20T15:30:00-05:00", quote.DispatchDate);
    }

    [Fact]
    public void Items_over_the_base_limit_cost_extra()
    {
        var response = Quote("10001", 2, 3);

        Assert.Equal(99 + (2 * 25), response!.CarrierQuotes![0].Quotes[0].Cost.Amount);
    }

    [Fact]
    public void Other_zips_and_a_switched_off_rule_get_nothing()
    {
        Assert.Null(Quote("99999", 1));

        options.LocalDelivery.Enabled = false;
        Assert.Null(Quote("10001", 1));
    }
}
