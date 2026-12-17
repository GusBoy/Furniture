using FilterApp.Application;
using FilterApp.Application.Abstractions;
using FilterApp.Application.Install;
using FilterApp.Application.Stores;
using Reqnroll;
using Xunit;

namespace FilterApp.Specs.Steps;

[Binding]
public sealed class InstallSteps(AppWorld world)
{
    private static OAuthCallback Callback(string store, string code = "code-1") =>
        new(code, "store_v2_content store_storefront_api", "stores/" + store);

    [Given("BigCommerce accepts the install code")]
    public static void GivenBigCommerceAcceptsTheCode()
    {
        // The default of the fake OAuth client.
    }

    [Given("BigCommerce refuses the install code")]
    public void GivenBigCommerceRefusesTheCode() => world.OAuth.Respond = _ => null;

    [Given("the store did not grant the storefront token permission")]
    public void GivenNoStorefrontScope() => world.Storefront.NextToken = TokenCheck.MissingScope;

    [Given("store {string} has the filters switched on")]
    public void GivenFiltersOn(string store)
    {
        var settings = FurnitureCommon.Filters.FilterSettings.ForNewStore(store);
        settings.On = true;
        world.Settings.Put(store, settings);
    }

    [When("store {string} installs the app")]
    [When("store {string} installs the app with the same code again")]
    public async Task WhenStoreInstalls(string store)
    {
        world.Store = StoreHash.Parse(store);
        world.InstallResult = await world.Install().HandleAsync(Callback(store), TestContext.Current.CancellationToken);
    }

    [Then("the install succeeds")]
    public void ThenInstallSucceeds() => Assert.IsType<InstallResult.Installed>(world.InstallResult);

    [Then("the install fails with a message to try again")]
    public void ThenInstallFails() =>
        Assert.Equal(AppMessages.InstallFailed, Assert.IsType<InstallResult.Failed>(world.InstallResult).Message);

    [Then("the store {string} is remembered with the new token")]
    public void ThenStoreRemembered(string store) => Assert.Equal("token-code-1", world.Stores.Get(store)?.AccessToken);

    [Then("nothing is saved for store {string}")]
    public void ThenNothingSaved(string store)
    {
        Assert.Null(world.Stores.Get(store));
        Assert.Null(world.Settings.Get(store));
        Assert.Empty(world.Storefront.Calls);
    }

    [Then("the store has default settings with the filters switched off")]
    public void ThenDefaultSettings()
    {
        var settings = world.Settings.Get(world.Store.Value);
        Assert.NotNull(settings);
        Assert.False(settings.On);
    }

    [Then("the filters of store {string} are still switched on")]
    public void ThenStillOn(string store) => Assert.True(world.Settings.Get(store)!.On);

    [Then("the storefront token is issued and the page tags are created")]
    public void ThenTokenAndTags() => Assert.Equal(["token", "publish:create"], world.Storefront.Calls);

    [Then("the team gets one {string} notification")]
    public void ThenOneNotification(string _) => Assert.Single(world.Notifier.Sent);

    [Then("the merchant is told to reinstall and approve the permissions")]
    public void ThenMissingScopeMessage() =>
        Assert.Equal(AppMessages.MissingScope, Assert.IsType<InstallResult.Installed>(world.InstallResult).Message);
}
