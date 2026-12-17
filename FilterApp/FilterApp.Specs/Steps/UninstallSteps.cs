using FilterApp.Application.Stores;
using Reqnroll;
using Xunit;

namespace FilterApp.Specs.Steps;

[Binding]
public sealed class UninstallSteps(AppWorld world)
{
    [Given("BigCommerce fails to remove the tags")]
    public void GivenRemoveFails() => world.Storefront.RemoveSucceeds = false;

    [When("store {string} uninstalls the app")]
    public async Task WhenUninstalls(string store) =>
        await world.Uninstall().HandleAsync(StoreHash.Parse(store), TestContext.Current.CancellationToken);

    [Then("the page tags are removed")]
    public void ThenTagsRemoved() => Assert.Contains("remove", world.Storefront.Calls);

    [Then("the store {string} is forgotten")]
    public void ThenForgotten(string store) => Assert.Null(world.Stores.Get(store));
}
