using FilterApp.Application;
using FilterApp.Application.Settings;
using FilterApp.Application.Stores;
using FilterApp.Tests.Fakes;
using FurnitureCommon.Filters;
using Reqnroll;
using Xunit;

namespace FilterApp.Specs.Steps;

[Binding]
public sealed class SettingsSteps(AppWorld world)
{
    private static string[] Names(string list) => list.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    [Given("store {string} has installed the app")]
    public void GivenInstalled(string store)
    {
        world.Store = StoreHash.Parse(store);
        world.Stores.Add(new StoreRecord(world.Store, FakeOAuthClient.ClientId, "token-1", "42", "owner@example.com"));
    }

    [Given("store {string} has uninstalled the app")]
    public async Task GivenUninstalled(string store) =>
        await world.Stores.DeleteAsync(StoreHash.Parse(store), TestContext.Current.CancellationToken);

    [Given("its settings list the facets {string} with {string} ticked")]
    public void GivenFacets(string facets, string ticked)
    {
        var settings = FilterSettings.ForNewStore(world.Store.Value);
        settings.FiltersViewModels = Names(facets)
            .Select((name, i) => new CheckBoxViewModel { Id = i + 1, Text = name, IsChecked = Names(ticked).Contains(name) })
            .ToList();
        world.Settings.Put(world.Store.Value, settings);
    }

    [Given("the store has no settings file")]
    public void GivenNoSettingsFile() => world.Settings.Remove(world.Store.Value);

    [When("the merchant opens the app")]
    public async Task WhenOpens() => world.Page = await world.Open().HandleAsync(world.Store, TestContext.Current.CancellationToken);

    [When("the merchant switches the filters on, ticks only {string}, sorts by {string} and saves")]
    public async Task WhenSaves(string facet, string sorting)
    {
        var current = world.Settings.Get(world.Store.Value)!;
        var ticks = current.FiltersViewModels.Select(x => x.Text == facet).ToList();
        var ranges = current.RangesViewModels.Select(x => x.IsChecked).ToList();
        world.SaveResult = await world.Save().HandleAsync(
            world.Store, new SettingsForm(true, sorting, null, ticks, ranges), TestContext.Current.CancellationToken);
    }

    [When("the merchant enters {int} synonym groups and saves")]
    public async Task WhenEntersSynonyms(int groups)
    {
        world.TypedSynonyms = string.Join("\n", Enumerable.Range(0, groups).Select(i => $"word{i}, other{i}"));
        world.SaveResult = await world.Save().HandleAsync(
            world.Store, new SettingsForm(true, "featured", world.TypedSynonyms, [], []), TestContext.Current.CancellationToken);
    }

    [Then("the settings form is shown")]
    public void ThenFormShown() => Assert.Equal(SettingsPageState.Ready, world.Page!.State);

    [Then("the facets {string} are listed")]
    public void ThenFacetsListed(string facets) =>
        Assert.Equal(Names(facets), world.Page!.Settings!.FiltersViewModels.Select(x => x.Text));

    [Then("the page says the filter settings are not ready yet")]
    public void ThenNotReady() => Assert.Equal(AppMessages.NotReady, world.Page!.Message);

    [Then("the page says the app is not installed on this store")]
    public void ThenNotInstalled() => Assert.Equal(AppMessages.NotInstalled, world.Page!.Message);

    [Then("the settings are saved")]
    public void ThenSaved()
    {
        Assert.IsType<SaveSettingsResult.Saved>(world.SaveResult);
        Assert.True(world.Settings.Get(world.Store.Value)!.On);
    }

    [Then("only the facet {string} is ticked")]
    public void ThenOnlyTicked(string facet) =>
        Assert.Equal([facet], world.Settings.Get(world.Store.Value)!.FiltersViewModels.Where(x => x.IsChecked).Select(x => x.Text));

    [Then("the storefront config is republished without creating new tags")]
    public void ThenRepublished() => Assert.Equal(["publish:update"], world.Storefront.Calls);

    [Then("the settings are not saved")]
    public void ThenNotSaved()
    {
        Assert.IsType<SaveSettingsResult.Invalid>(world.SaveResult);
        Assert.Equal(0, world.Settings.Writes);
    }

    [Then("the merchant is told the synonyms allow at most {int} groups")]
    public void ThenSynonymLimit(int max) =>
        Assert.Contains($"at most {max} groups", Assert.IsType<SaveSettingsResult.Invalid>(world.SaveResult).SynonymsError, StringComparison.Ordinal);

    [Then("the form keeps what the merchant typed")]
    public void ThenKeepsTyped() =>
        Assert.Equal(world.TypedSynonyms, Assert.IsType<SaveSettingsResult.Invalid>(world.SaveResult).Settings.SearchSynonyms);
}
