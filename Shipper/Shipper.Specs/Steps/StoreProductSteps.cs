using Shipper.Application;
using Shipper.Application.Install;
using Shipper.Application.Products;
using Shipper.Tests.Fakes;

namespace Shipper.Specs.Steps;

[Binding]
public sealed class StoreProductSteps(ShipperWorld world)
{
    private static string Input(string typed) => typed.Replace("\\n", "\n", StringComparison.Ordinal);

    [Given("store {string} has installed the app")]
    public void GivenInstalled(string store) =>
        world.Installations.Saved[store] = new Installation(StoreHash.Parse(store), "42", "owner@example.com", "token-1");

    [Given("the store sells {string} and {string}")]
    public void GivenStoreSells(string first, string second)
    {
        world.StoreCatalog.Products[first] = InMemoryStoreProducts.Product(first, 1);
        world.StoreCatalog.Products[second] = InMemoryStoreProducts.Product(second, 2);
    }

    [Given("the merchant listed {string}")]
    [When("the merchant lists {string}")]
    public async Task WhenMerchantLists(string typed) =>
        world.Import = await world.Importer().HandleAsync(StoreHash.Parse(ShipperWorld.Store), Input(typed), TestContext.Current.CancellationToken);

    [Then("the app ships {string} and {string} for store {string}")]
    public void ThenShipsBoth(string first, string second, string store) =>
        Assert.Equal([first, second], world.Products.Files[store].Select(p => p.Sku));

    [Then("the app ships only {string} for store {string}")]
    public void ThenShipsOnly(string sku, string store) =>
        Assert.Equal([sku], world.Products.Files[store].Select(p => p.Sku));

    [Then("the merchant is told that {string} was not found")]
    public void ThenNotFound(string sku) =>
        Assert.Equal([sku], Assert.IsType<ImportResult.Imported>(world.Import).NotFound);

    [Then("the merchant is told {string}")]
    public void ThenTold(string message)
    {
        Assert.Equal(AppMessages.NoSkus, message);
        Assert.IsType<ImportResult.NoSkus>(world.Import);
    }
}
