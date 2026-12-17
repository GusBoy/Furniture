using FilterApp.Application.Abstractions;
using FilterApp.Application.Install;
using FilterApp.Application.Settings;
using FurnitureCommon.Filters;

namespace FilterApp.Tests.Application;

/// <summary>
/// Which admin events each use case reports (openspec filter-analytics, admin-setup.feature and task 5.4.0): the same
/// events the legacy FilterAppWeb sends, now from the use cases of the .NET 10 app.
/// </summary>
public sealed class AdminEventsTests
{
    private const string User = "77";

    private readonly HandlerFixture f = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static SettingsForm Form(string? synonyms = "sofa, couch", string? mode = null) =>
        new(true, "price_asc", synonyms, [false, true], [true, false, true, false, true], mode);

    [Fact]
    public async Task Install_reports_the_store_with_the_installing_user()
    {
        await f.Install().HandleAsync(new OAuthCallback("c", "store_v2_content", "stores/abc123"), Ct);

        Assert.Equal(["installed:abc123:42"], f.Admin.Events);
    }

    [Fact]
    public async Task A_failed_install_reports_nothing()
    {
        f.OAuth.Respond = _ => null;

        await f.Install().HandleAsync(new OAuthCallback("c", "store_v2_content", "stores/abc123"), Ct);

        Assert.Empty(f.Admin.Events);
    }

    [Fact]
    public async Task Uninstall_is_reported_even_without_a_store_record()
    {
        await f.Uninstall().HandleAsync(f.Hash, Ct);

        Assert.Equal(["uninstalled:abc123"], f.Admin.Events);
    }

    [Fact]
    public async Task Opening_reports_whether_the_settings_are_ready()
    {
        f.Installed();
        await f.Open().HandleAsync(f.Hash, User, Ct);
        f.WithSettings();
        await f.Open().HandleAsync(f.Hash, User, Ct);

        Assert.Equal(["opened:abc123:77:not-ready", "opened:abc123:77:ready"], f.Admin.Events);
    }

    [Fact]
    public async Task Opening_a_store_that_is_not_installed_reports_nothing()
    {
        await f.Open().HandleAsync(f.Hash, User, Ct);

        Assert.Empty(f.Admin.Events);
    }

    [Theory]
    [InlineData(TokenCheck.MissingScope, "missing_scope")]
    [InlineData(TokenCheck.Failed, "failed")]
    public async Task A_token_problem_on_opening_is_reported(TokenCheck check, string reason)
    {
        f.Installed();
        f.WithSettings();
        f.Storefront.NextToken = check;

        await f.Open().HandleAsync(f.Hash, User, Ct);

        Assert.Equal(["token_problem:abc123:" + reason, "opened:abc123:77:ready"], f.Admin.Events);
    }

    [Fact]
    public async Task Saving_reports_the_settings_before_and_after()
    {
        f.Installed();
        f.WithSettings();

        await f.Save().HandleAsync(f.Hash, Form(), User, Ct);

        Assert.Equal(["saved:abc123:77"], f.Admin.Events);
        var (before, after) = Assert.Single(f.Admin.Snapshots);
        Assert.Equal([true, false], before!.FiltersViewModels.Select(x => x.IsChecked));
        Assert.Equal([false, true], after.FiltersViewModels.Select(x => x.IsChecked));
    }

    [Fact]
    public async Task Synonyms_over_the_limit_are_reported_as_a_failed_save()
    {
        f.Installed();
        f.WithSettings();
        var tooMany = string.Join("\n", Enumerable.Range(0, SearchSynonymParser.MaxGroups + 1).Select(i => $"a{i}, b{i}"));

        await f.Save().HandleAsync(f.Hash, Form(synonyms: tooMany), User, Ct);

        Assert.Equal(["save_failed:abc123:77:synonyms"], f.Admin.Events);
    }

    [Fact]
    public async Task A_failed_write_is_reported_as_a_failed_save()
    {
        f.Installed();
        f.WithSettings();
        f.Settings.FailOnWrite = true;

        await f.Save().HandleAsync(f.Hash, Form(), User, Ct);

        Assert.Equal(["save_failed:abc123:77:exception"], f.Admin.Events);
    }

    [Fact]
    public async Task The_form_switches_the_analytics_mode_and_the_snapshots_show_it()
    {
        f.Installed();
        f.WithSettings();

        await f.Save().HandleAsync(f.Hash, Form(mode: "full"), User, Ct);

        Assert.Equal(AnalyticsModes.Full, f.Settings.Get(HandlerFixture.Store)!.CurrentAnalyticsMode());
        var (before, after) = Assert.Single(f.Admin.Snapshots);
        Assert.Equal(AnalyticsModes.Counts, before!.CurrentAnalyticsMode());
        Assert.Equal(AnalyticsModes.Full, after.CurrentAnalyticsMode());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("everything")]
    public async Task A_missing_or_unknown_mode_keeps_the_mode(string? mode)
    {
        f.Installed();
        f.WithSettings();

        await f.Save().HandleAsync(f.Hash, Form(mode: mode), User, Ct);

        Assert.Equal(AnalyticsModes.Counts, f.Settings.Get(HandlerFixture.Store)!.CurrentAnalyticsMode());
    }

    [Fact]
    public async Task Turning_analytics_on_for_an_old_store_gives_it_a_key()
    {
        f.Installed();
        var settings = f.WithSettings();
        settings.AnalyticsMode = null;
        settings.AnalyticsKey = null;
        f.Settings.Put(HandlerFixture.Store, settings);

        await f.Save().HandleAsync(f.Hash, Form(mode: "counts"), User, Ct);

        var saved = f.Settings.Get(HandlerFixture.Store)!;
        Assert.Equal(AnalyticsModes.Counts, saved.CurrentAnalyticsMode());
        Assert.False(string.IsNullOrWhiteSpace(saved.AnalyticsKey));
    }
}
