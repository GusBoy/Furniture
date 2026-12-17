using System.Globalization;
using Shipper.Application.Contracts;
using Shipper.Application.Freight;
using Shipper.Application.Options;
using Shipper.Application.Shipments;
using Shipper.Tests.Fakes;

namespace Shipper.Specs.Steps;

[Binding]
public sealed class RateSteps(ShipperWorld world)
{
    private static float Number(string value) => float.Parse(value, CultureInfo.InvariantCulture);

    [Given("the {word} site")]
    public void GivenSite(string site) => world.Options = site == "boats" ? Sites.Boats() : Sites.Furniture();

    [Given(@"product ""(.*)"" ships in one box of (\S+) x (\S+) x (\S+) inches, (\S+) lb, priced (\S+) and needs assembly")]
    public void GivenProductWithAssembly(string sku, string height, string width, string depth, string weight, string price) =>
        AddProduct(sku, height, width, depth, weight, price, needsAssembly: true);

    [Given(@"product ""(.*)"" ships in one box of (\S+) x (\S+) x (\S+) inches, (\S+) lb, priced (\S+) and needs no assembly")]
    public void GivenProductWithoutAssembly(string sku, string height, string width, string depth, string weight, string price) =>
        AddProduct(sku, height, width, depth, weight, price, needsAssembly: false);

    [Given("the merchant listed product {string}")]
    public void GivenListedProduct(string sku)
    {
        var list = world.Products.Files.GetValueOrDefault(ShipperWorld.Store) ?? [];
        list.Add(InMemoryStoreProducts.Product(sku, list.Count + 1));
        world.Products.Files[ShipperWorld.Store] = list;
    }

    [Given("zip {string} is in the local delivery area")]
    public void GivenLocalZip(string zip) => world.LocalZips.Add(zip);

    [Given("FreightClub quotes:")]
    public void GivenFreightQuotes(DataTable table) =>
        world.Freight.Result = new FreightRateResult.Quoted(
            "Q-1",
            "usd",
            [.. table.Rows.Select(r => FakeFreight.Quote(r["carrier"], r["service level"], Number(r["cost"])))]);

    [Given("FreightClub refuses with {string}")]
    public void GivenFreightRefuses(string error) => world.Freight.Result = new FreightRateResult.Refused(error);

    [When(@"a shopper in ""(.*)"" asks for rates for (\d+) of ""([^""]*)""")]
    public Task WhenShopperAsks(string zip, int quantity, string sku) => AskAsync(zip, Carts.Item(sku, quantity: quantity));

    [When(@"a shopper in ""(.*)"" asks for rates for (\d+) of ""([^""]*)"" and (\d+) of ""([^""]*)""")]
    public Task WhenShopperAsksForTwo(string zip, int quantity, string sku, int secondQuantity, string secondSku) =>
        AskAsync(zip, Carts.Item(sku, quantity: quantity), Carts.Item(secondSku, quantity: secondQuantity));

    [Then("the shopper sees these quotes:")]
    public void ThenQuotes(DataTable table)
    {
        var quotes = Assert.Single(world.Response!.CarrierQuotes!).Quotes;
        Assert.Equal(
            table.Rows.Select(r => (r["carrier"], r["name"], Number(r["cost"]))),
            quotes.Select(q => (q.Code!, q.DisplayName!.TrimEnd(), q.Cost.Amount)));
    }

    [Then("the shopper sees no quotes")]
    public void ThenNoQuotes() => Assert.Empty(world.Response!.CarrierQuotes!);

    [Then("the shopper gets no rates")]
    public void ThenNoRates() => Assert.Null(world.Response);

    [Then("the shopper is told that delivery time starts when the goods are shipped")]
    public void ThenDeliveryNote() =>
        Assert.Contains(RateMessage.Info("Delivery time starts from the day the goods are shipped."), world.Response!.Messages);

    [Then("the shopper is told {string}")]
    public void ThenToldError(string text) => Assert.Contains(RateMessage.Error(text), world.Response!.Messages);

    [Then("the shopper is told to contact the store with the ID of the error")]
    public void ThenToldToContact()
    {
        var message = Assert.Single(world.Response!.Messages);
        Assert.Equal("ERROR", message.Type);
        Assert.StartsWith("Error Retrieving Data, please contact the store administrator ID of the error:", message.Text, StringComparison.Ordinal);
        Assert.EndsWith(world.Response.QuoteId!["error".Length..], message.Text, StringComparison.Ordinal);
    }

    [Then("FreightClub was not asked")]
    public void ThenFreightNotAsked() => Assert.Empty(world.Freight.Received);

    [Then("FreightClub was asked to ship only {string}")]
    public void ThenFreightAskedFor(string boxSku) =>
        Assert.Equal([boxSku], Assert.Single(world.Freight.Received).Boxes!.Select(b => b.Sku));

    private void AddProduct(string sku, string height, string width, string depth, string weight, string price, bool needsAssembly) =>
        world.Boxes.Add(sku, "Bedroom", needsAssembly, new CatalogBox(Number(height), Number(width), Number(depth), Number(weight), Number(price)));

    private async Task AskAsync(string zip, params CartItem[] items)
    {
        var storeId = world.Options.Shipment == ShipmentSource.StoreProducts ? ShipperWorld.Store : null;
        world.Response = await world.Rates().HandleAsync(Carts.Request(zip, items), storeId, TestContext.Current.CancellationToken);
    }
}
