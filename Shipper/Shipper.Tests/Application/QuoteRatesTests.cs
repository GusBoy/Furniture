using Microsoft.Extensions.Logging.Abstractions;
using Shipper.Application.Contracts;
using Shipper.Application.Freight;
using Shipper.Application.Options;
using Shipper.Application.Rates;
using Shipper.Application.Shipments;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Application;

/// <summary>The whole rate call for both sites, with FreightClub and the catalogs replaced.</summary>
public sealed class QuoteRatesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 20, 30, 0, TimeSpan.Zero);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeFreight freight = new();
    private readonly InMemoryBoxCatalog boxes = new();
    private readonly InMemoryStoreProducts products = new();

    private QuoteRates Furniture(ShipperOptions? options = null)
    {
        var o = Opt.Of(options ?? Sites.Furniture());
        var clock = new DispatchClock(new ManualTimeProvider(Now), o);
        return new QuoteRates(
            new CatalogBoxShipmentBuilder(boxes, o),
            freight,
            new LocalDeliveryRule(new Zones("20001"), o),
            clock,
            o,
            NullLogger<QuoteRates>.Instance);
    }

    private QuoteRates Boats()
    {
        var o = Opt.Of(Sites.Boats());
        var clock = new DispatchClock(new ManualTimeProvider(Now), o);
        return new QuoteRates(
            new StoreProductShipmentBuilder(products, o),
            freight,
            new LocalDeliveryRule(new Zones(), o),
            clock,
            o,
            NullLogger<QuoteRates>.Instance);
    }

    [Fact]
    public async Task A_local_zip_gets_the_local_quote_without_asking_freightclub()
    {
        var response = await Furniture().HandleAsync(Carts.Request("20001", Carts.Item("A1")), null, Ct);

        Assert.StartsWith("local", response!.QuoteId, StringComparison.Ordinal);
        Assert.Empty(freight.Received);
    }

    [Fact]
    public async Task Furniture_sends_the_boxes_to_freightclub_and_returns_its_quotes()
    {
        boxes.Add("A1", "Bedroom", needsAssembly: false, new CatalogBox(10, 20, 30, 40, 100));
        freight.Result = new FreightRateResult.Quoted(
            "Q-1",
            "usd",
            [FakeFreight.Quote("AAAA", "Threshold", 150), FakeFreight.Quote("BBBB", "WhiteGlove", 90)]);

        var response = await Furniture().HandleAsync(Carts.Request(Carts.Item("A1")), null, Ct);

        var sent = Assert.Single(freight.Received);
        Assert.Equal("c77", sent.OrderReference);
        Assert.Equal(new DateOnly(2026, 12, 20), sent.PickupDate);
        Assert.Equal(new FreightLocation("1 Warehouse Way", null, "Origin City", "45001", "US", "Commercial"), sent.Pickup);
        Assert.Equal(new FreightLocation("2 Test Street", "Unit 3", "Test City", "10001", "US", "Residential"), sent.DropOff);
        Assert.Equal("Threshold", sent.ServiceLevel);
        Assert.Equal(["LiftGate"], sent.Accessorials);
        Assert.Equal("A1[1]", Assert.Single(sent.Boxes!).Sku);
        Assert.Null(sent.Pallets);
        Assert.Equal(new FreightMoney("USD", (float)119.99), sent.TotalDeclaredValue);

        Assert.NotNull(response);
        Assert.Equal("Q-1", response.QuoteId);
        Assert.Equal([RateMessage.Info("Delivery time starts from the day the goods are shipped.")], response.Messages);
        var carrier = Assert.Single(response.CarrierQuotes!);
        Assert.Equal(new CarrierInfo(Sites.FurnitureCarrier, "BB Shipping"), carrier.CarrierInfo);

        // Nothing needs assembly, so only the "without assembly" levels are offered.
        var quote = Assert.Single(carrier.Quotes);
        Assert.Equal("AAAA", quote.Code);
        Assert.Equal("2026-12-20T15:30:00-05:00", quote.DispatchDate);
    }

    [Fact]
    public async Task Furniture_offers_the_assembly_levels_when_a_product_needs_assembly()
    {
        boxes.Add("A1", "Bedroom", needsAssembly: true, new CatalogBox(10, 20, 30, 40, 100));
        freight.Result = new FreightRateResult.Quoted(
            "Q-1",
            "usd",
            [FakeFreight.Quote("AAAA", "Threshold", 150), FakeFreight.Quote("BBBB", "WhiteGlove", 90)]);

        var response = await Furniture().HandleAsync(Carts.Request(Carts.Item("A1")), null, Ct);

        Assert.Equal(["BBBB", "AAAA"], response!.CarrierQuotes![0].Quotes.Select(q => q.Code));
    }

    [Fact]
    public async Task Problems_with_the_cart_follow_the_delivery_time_note()
    {
        boxes.Add("FLAT", "Bedroom", needsAssembly: false, new CatalogBox(0, 20, 30, 40, 100));

        var response = await Furniture().HandleAsync(Carts.Request(Carts.Item("FLAT")), null, Ct);

        Assert.Equal(
            [
                RateMessage.Info("Delivery time starts from the day the goods are shipped."),
                RateMessage.Error("There isn't dimensions of the product FLAT. Can't calculate delivery"),
            ],
            response!.Messages);
    }

    [Fact]
    public async Task A_freightclub_refusal_becomes_an_error_with_an_id_and_no_quotes()
    {
        freight.Result = new FreightRateResult.Refused("Error Code 12: bad zip");

        var response = await Furniture().HandleAsync(Carts.Request(Carts.Item("A1")), null, Ct);

        Assert.NotNull(response);
        Assert.StartsWith("error", response.QuoteId, StringComparison.Ordinal);
        var id = response.QuoteId!["error".Length..];
        Assert.True(Guid.TryParse(id, out _));
        Assert.Equal([RateMessage.Error("Error Retrieving Data, please contact the store administrator ID of the error:" + id)], response.Messages);
        Assert.NotNull(response.CarrierQuotes);
        Assert.Empty(response.CarrierQuotes);
    }

    [Fact]
    public async Task An_answer_without_quotes_has_no_carrier_quotes()
    {
        freight.Result = new FreightRateResult.Quoted("Q-2", "usd", null);

        var response = await Furniture().HandleAsync(Carts.Request(Carts.Item("A1")), null, Ct);

        Assert.Equal("Q-2", response!.QuoteId);
        Assert.Null(response.CarrierQuotes);
    }

    [Fact]
    public async Task Freightclub_out_of_reach_means_an_empty_answer()
    {
        freight.Result = new FreightRateResult.Unavailable();

        Assert.Null(await Furniture().HandleAsync(Carts.Request(Carts.Item("A1")), null, Ct));
    }

    [Fact]
    public async Task A_malformed_request_means_an_empty_answer_without_asking_freightclub()
    {
        Assert.Null(await Furniture().HandleAsync(new RateRequest(), null, Ct));
        Assert.Null(await Furniture().HandleAsync(Carts.Request(), null, Ct));

        var noAddressType = Carts.Request(Carts.Item("A1"));
        var broken = new RateRequest
        {
            BaseOptions = new BaseOptions
            {
                Origin = noAddressType.BaseOptions!.Origin,
                Destination = new RateAddress { Zip = "10001", CountryIso2 = "US" },
                Items = noAddressType.BaseOptions.Items,
                Customer = noAddressType.BaseOptions.Customer,
            },
        };
        Assert.Null(await Furniture().HandleAsync(broken, null, Ct));
        Assert.Empty(freight.Received);
    }

    [Fact]
    public async Task Boats_quote_the_listed_products_of_the_calling_store()
    {
        products.Add("store1", InMemoryStoreProducts.Product("B1"));
        freight.Result = new FreightRateResult.Quoted("Q-3", "usd", [FakeFreight.Quote("AAAA", "Curbside", 100, carrierName: "Alpha")]);

        var response = await Boats().HandleAsync(Carts.Request(Carts.Item("B1")), "store1", Ct);

        var sent = Assert.Single(freight.Received);
        Assert.Equal("CurbsideLiftGate", sent.ServiceLevel);
        Assert.Null(sent.Accessorials);
        Assert.Equal("B1", Assert.Single(sent.Pallets!).Sku);
        Assert.Equal(new DateOnly(2026, 12, 19), sent.PickupDate);
        var carrier = Assert.Single(response!.CarrierQuotes!);
        Assert.Equal(new CarrierInfo(Sites.BoatsCarrier, "Boats Shipping"), carrier.CarrierInfo);
        Assert.Equal("Alpha - Curbside service ", Assert.Single(carrier.Quotes).DisplayName);
    }

    [Fact]
    public async Task Boats_without_a_store_or_listed_product_get_an_empty_answer()
    {
        Assert.Null(await Boats().HandleAsync(Carts.Request(Carts.Item("B1")), null, Ct));
        Assert.Null(await Boats().HandleAsync(Carts.Request(Carts.Item("B1")), "store1", Ct));
        Assert.Empty(freight.Received);
    }
}
