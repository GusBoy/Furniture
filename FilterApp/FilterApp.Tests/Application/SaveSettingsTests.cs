using FilterApp.Application;
using FilterApp.Application.Settings;
using FurnitureCommon.Filters;

namespace FilterApp.Tests.Application;

public sealed class SaveSettingsTests
{
    private readonly HandlerFixture f = new();

    private static SettingsForm Form(
        bool on = true, string? sorting = "price_asc", string? synonyms = "sofa, couch",
        bool[]? filters = null, bool[]? ranges = null) =>
        new(on, sorting, synonyms, filters ?? [false, true], ranges ?? [true, false, true, false, true]);

    [Fact]
    public async Task Saves_the_switch_the_sorting_the_synonyms_and_the_ticks()
    {
        f.Installed();
        f.WithSettings();

        Assert.IsType<SaveSettingsResult.Saved>(await f.Save().HandleAsync(f.Hash, Form(), TestContext.Current.CancellationToken));

        var saved = f.Settings.Get(HandlerFixture.Store)!;
        Assert.True(saved.On);
        Assert.Equal("price_asc", saved.SortingValue);
        Assert.Equal("sofa, couch", saved.SearchSynonyms);
        Assert.Equal([false, true], saved.FiltersViewModels.Select(x => x.IsChecked));
        Assert.Equal([true, false, true, false, true], saved.RangesViewModels.Select(x => x.IsChecked));
    }

    [Fact]
    public async Task Ticks_are_matched_by_position_because_range_ids_repeat()
    {
        f.Installed();
        f.WithSettings();

        await f.Save().HandleAsync(f.Hash, Form(ranges: [true, true, false, true, true]), TestContext.Current.CancellationToken);

        var ranges = f.Settings.Get(HandlerFixture.Store)!.RangesViewModels;
        Assert.Equal(["Price", "Width", "Height", "Depth ", "Weight "], ranges.Select(x => x.Text));
        Assert.False(ranges[2].IsChecked);
    }

    [Fact]
    public async Task Extra_ticks_are_ignored_and_missing_ticks_keep_the_file_value()
    {
        f.Installed();
        f.WithSettings();

        await f.Save().HandleAsync(f.Hash, Form(filters: [false], ranges: [false, false, false, false, false, true, true]), TestContext.Current.CancellationToken);

        var saved = f.Settings.Get(HandlerFixture.Store)!;
        Assert.Equal([false, false], saved.FiltersViewModels.Select(x => x.IsChecked));
        Assert.Equal(5, saved.RangesViewModels.Count);
    }

    [Fact]
    public async Task Fields_the_form_does_not_own_are_kept()
    {
        f.Installed();
        var settings = f.WithSettings();
        settings.StorefrontToken = "sf-token";
        settings.TokenExpires = 1_900_000_000;
        settings.SearchSuggestions = true;
        f.Settings.Put(HandlerFixture.Store, settings);

        await f.Save().HandleAsync(f.Hash, Form(), TestContext.Current.CancellationToken);

        var saved = f.Settings.Get(HandlerFixture.Store)!;
        Assert.Equal("sf-token", saved.StorefrontToken);
        Assert.Equal(1_900_000_000, saved.TokenExpires);
        Assert.True(saved.SearchSuggestions);
        Assert.Equal(HandlerFixture.Store, saved.StoreId);
    }

    [Fact]
    public async Task Saving_republishes_the_config_without_creating_tags()
    {
        f.Installed();
        f.WithSettings();
        await f.Save().HandleAsync(f.Hash, Form(), TestContext.Current.CancellationToken);
        Assert.Equal(["publish:update"], f.Storefront.Calls);
    }

    [Fact]
    public async Task Synonyms_over_the_limit_save_nothing_and_return_what_was_typed()
    {
        f.Installed();
        f.WithSettings();
        var tooMany = string.Join("\n", Enumerable.Range(0, SearchSynonymParser.MaxGroups + 1).Select(i => $"a{i}, b{i}"));

        var invalid = Assert.IsType<SaveSettingsResult.Invalid>(await f.Save().HandleAsync(f.Hash, Form(synonyms: tooMany), TestContext.Current.CancellationToken));

        Assert.Equal(AppMessages.NotSaved, invalid.Message);
        Assert.Contains("at most 200 groups", invalid.SynonymsError, StringComparison.Ordinal);
        Assert.Equal(tooMany, invalid.Settings.SearchSynonyms);
        Assert.Equal(0, f.Settings.Writes);
        Assert.Empty(f.Storefront.Calls);
    }

    [Fact]
    public async Task A_failed_write_says_so_and_publishes_nothing()
    {
        f.Installed();
        f.WithSettings();
        f.Settings.FailOnWrite = true;

        var failed = Assert.IsType<SaveSettingsResult.Failed>(await f.Save().HandleAsync(f.Hash, Form(), TestContext.Current.CancellationToken));

        Assert.Equal(AppMessages.SaveFailed, failed.Message);
        Assert.Empty(f.Storefront.Calls);
    }

    [Fact]
    public async Task Without_a_record_nothing_is_saved()
    {
        f.WithSettings();
        Assert.IsType<SaveSettingsResult.NotInstalled>(await f.Save().HandleAsync(f.Hash, Form(), TestContext.Current.CancellationToken));
        Assert.Equal(0, f.Settings.Writes);
    }

    [Fact]
    public async Task Without_a_settings_file_nothing_is_saved()
    {
        f.Installed();
        Assert.IsType<SaveSettingsResult.NotReady>(await f.Save().HandleAsync(f.Hash, Form(), TestContext.Current.CancellationToken));
        Assert.Equal(0, f.Settings.Writes);
    }
}
