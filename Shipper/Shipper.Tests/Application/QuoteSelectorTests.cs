using Shipper.Application.Contracts;
using Shipper.Application.Freight;
using Shipper.Application.Options;
using Shipper.Application.Rates;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Application;

/// <summary>Which FreightClub quotes the shopper sees and how (both legacy rate actions, quote loop).</summary>
public sealed class QuoteSelectorTests
{
    private const string Dispatch = "2026-12-20T15:30:00-05:00";

    private static IReadOnlyList<RateQuote> Select(QuoteOptions options, IReadOnlyList<string> levels, params FreightQuote[] quotes) =>
        QuoteSelector.Select(quotes, "usd", levels, options, dispatchDays: 3, Dispatch);

    [Fact]
    public void Furniture_shows_the_cheapest_quote_of_each_service_level_in_the_configured_order()
    {
        var options = Sites.Furniture().Quotes;

        var shown = Select(
            options,
            ["WhiteGlove", "Threshold"],
            FakeFreight.Quote("AAAA", "WhiteGlove", 300),
            FakeFreight.Quote("BBBB", "Threshold", 200),
            FakeFreight.Quote("CCCC", "Threshold", 150, transitDays: 5, carrierId: 12),
            FakeFreight.Quote("DDDD", "Curbside", 50));

        Assert.Collection(
            shown,
            white =>
            {
                Assert.Equal("AAAA", white.Code);
                Assert.Equal("White glove delivery", white.DisplayName);
                Assert.Equal(new RateCost("USD", 300), white.Cost);
            },
            threshold =>
            {
                Assert.Equal("CCCC", threshold.Code);
                Assert.Equal("12", threshold.RateId);
                Assert.Equal("Threshold service", threshold.DisplayName);
                Assert.Equal(new RateCost("USD", 150), threshold.Cost);
                Assert.Equal(TransitTime.BusinessDays(8), threshold.TransitTime);
                Assert.Equal(Dispatch, threshold.DispatchDate);
                Assert.Equal("Threshold", threshold.ServiceLevel);
            });
    }

    [Fact]
    public void Furniture_drops_the_local_pickup_quote_because_it_has_no_service_level()
    {
        var options = Sites.Furniture().Quotes;
        options.LocalPickup = new LocalPickupOptions { Enabled = true, DisplayName = "Pick up" };

        var shown = Select(options, ["Threshold"], FakeFreight.Quote("AAAA", "Threshold", 100));

        Assert.Equal(["AAAA"], shown.Select(q => q.Code));
    }

    [Fact]
    public void Boats_show_every_allowed_quote_cheapest_first_with_markup_rounding_and_carrier_name()
    {
        var options = Sites.Boats().Quotes;

        var shown = Select(
            options,
            ["CurbsideLiftGate", "Curbside"],
            FakeFreight.Quote("AAAA", "Curbside", 200, carrierName: "Alpha Freight Inc."),
            FakeFreight.Quote("BADX", "Curbside", 10),
            FakeFreight.Quote("BBBB", "CurbsideLiftGate", 100, carrierName: "Beta"),
            FakeFreight.Quote("CCCC", "WhiteGlove", 5));

        Assert.Collection(
            shown,
            beta =>
            {
                Assert.Equal("BBBB", beta.Code);
                Assert.Equal("Beta - CurbsideLiftGate service ", beta.DisplayName);
                Assert.Equal(new RateCost("USD", 110), beta.Cost);
            },
            alpha =>
            {
                Assert.Equal("Alpha Freight Inc - Curbside service ", alpha.DisplayName);
                Assert.Equal(new RateCost("USD", 220), alpha.Cost);
            });
    }

    [Fact]
    public void The_cap_counts_quotes_in_freightclub_order_before_sorting()
    {
        var options = new QuoteOptions { ServiceLevels = ["S"], Ordering = QuoteOrdering.ByCost, MaxQuotes = 2 };

        var shown = Select(
            options,
            ["S"],
            FakeFreight.Quote("XXXX", "S", 500),
            FakeFreight.Quote("YYYY", "S", 100),
            FakeFreight.Quote("ZZZZ", "S", 50));

        Assert.Equal(["YYYY", "XXXX"], shown.Select(q => q.Code));
    }

    [Fact]
    public void Local_pickup_comes_first_free_and_counts_towards_the_cap()
    {
        var options = new QuoteOptions
        {
            ServiceLevels = ["S"],
            Ordering = QuoteOrdering.ByCost,
            MaxQuotes = 2,
            LocalPickup = new LocalPickupOptions { Enabled = true, DisplayName = "Pick up at the marina" },
        };

        var shown = Select(options, ["S"], FakeFreight.Quote("XXXX", "S", 500), FakeFreight.Quote("YYYY", "S", 100));

        Assert.Collection(
            shown,
            pickup =>
            {
                Assert.Equal("own", pickup.Code);
                Assert.Equal("1", pickup.RateId);
                Assert.Equal("Pick up at the marina", pickup.DisplayName);
                Assert.Equal(new RateCost("USD", 0), pickup.Cost);
                Assert.Equal(TransitTime.BusinessDays(3), pickup.TransitTime);
                Assert.Equal(Dispatch, pickup.DispatchDate);
            },
            first => Assert.Equal("XXXX", first.Code));
    }

    [Theory]
    [InlineData(2.5f, 2)]
    [InlineData(3.5f, 4)]
    [InlineData(10.4f, 10)]
    public void Rounding_goes_to_the_even_dollar_like_math_round(float cost, float expected)
    {
        var options = new QuoteOptions { ServiceLevels = ["S"], Ordering = QuoteOrdering.ByCost, RoundCost = true };

        var shown = Select(options, ["S"], FakeFreight.Quote("XXXX", "S", cost));

        Assert.Equal(expected, shown[0].Cost.Amount);
    }

    [Theory]
    [InlineData(1.5f, 1, 2)]
    [InlineData(2.5f, 1, 4)]
    [InlineData(0.4f, 0, 0)]
    public void Transit_days_include_the_dispatch_days_rounded_to_even(float transitDays, int dispatchDays, int expected)
    {
        var options = new QuoteOptions { ServiceLevels = ["S"], Ordering = QuoteOrdering.ByCost };

        var shown = QuoteSelector.Select([FakeFreight.Quote("XXXX", "S", 1, transitDays)], "usd", ["S"], options, dispatchDays, Dispatch);

        Assert.Equal(expected, shown[0].TransitTime.Duration);
    }

    [Fact]
    public void Preferred_carriers_are_the_only_ones_shown()
    {
        var options = new QuoteOptions { ServiceLevels = ["S"], Ordering = QuoteOrdering.ByCost, PreferredCarriers = ["YYYY"] };

        var shown = Select(options, ["S"], FakeFreight.Quote("XXXX", "S", 5), FakeFreight.Quote("YYYY", "S", 9));

        Assert.Equal(["YYYY"], shown.Select(q => q.Code));
    }

    [Fact]
    public void Without_a_preferred_carrier_nothing_is_shown_unless_fallback_is_on()
    {
        var options = new QuoteOptions { ServiceLevels = ["S"], Ordering = QuoteOrdering.ByCost, PreferredCarriers = ["NONE"] };
        FreightQuote[] quotes = [FakeFreight.Quote("XXXX", "S", 5)];

        Assert.Empty(QuoteSelector.Select(quotes, "usd", ["S"], options, 3, Dispatch));

        options.FallbackToAllCarriers = true;
        Assert.Equal(["XXXX"], QuoteSelector.Select(quotes, "usd", ["S"], options, 3, Dispatch).Select(q => q.Code));
    }

    [Fact]
    public void A_quote_without_carrier_id_gets_an_empty_rate_id()
    {
        var options = new QuoteOptions { ServiceLevels = ["S"], Ordering = QuoteOrdering.ByCost };

        var shown = Select(options, ["S"], FakeFreight.Quote("XXXX", "S", 5, carrierId: null));

        Assert.Equal(string.Empty, shown[0].RateId);
    }
}
