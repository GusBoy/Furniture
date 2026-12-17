using FilterApp.Application.Abstractions;
using FurnitureCommon.Filters;

namespace FilterApp.Tests.Application;

/// <summary>Task 5.3.1: the app applies the analytics mode Gus asked for in the console.</summary>
public sealed class ApplyModeRequestTests
{
    private readonly HandlerFixture f = new();

    private ModeRequest Request(string mode, double? sample = null) => new(7, f.Hash, mode, sample);

    private Task<ModeRequestOutcome> ApplyAsync(string mode, double? sample = null) =>
        f.ApplyMode().HandleAsync(Request(mode, sample), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Writes_the_mode_and_sample_republishes_and_reports_it_by_the_console()
    {
        f.Installed();
        f.WithSettings();

        Assert.Equal(ModeRequestOutcome.Applied, await ApplyAsync("full", 0.5));

        var saved = f.Settings.Get(HandlerFixture.Store)!;
        Assert.Equal("full", saved.CurrentAnalyticsMode());
        Assert.Equal(0.5, saved.AnalyticsSample);
        Assert.False(string.IsNullOrEmpty(saved.AnalyticsKey));
        Assert.Equal(["publish:update"], f.Storefront.Calls);
        Assert.Equal([$"mode_changed:{HandlerFixture.Store}:counts>full:console"], f.Admin.Events);
    }

    [Fact]
    public async Task A_request_without_a_sample_keeps_the_stores_sample()
    {
        f.Installed();
        var settings = f.WithSettings();
        settings.ApplyAnalyticsMode("counts");
        settings.AnalyticsSample = 0.25;
        f.Settings.Put(HandlerFixture.Store, settings);

        Assert.Equal(ModeRequestOutcome.Applied, await ApplyAsync("off"));

        var saved = f.Settings.Get(HandlerFixture.Store)!;
        Assert.Equal("off", saved.CurrentAnalyticsMode());
        Assert.Equal(0.25, saved.AnalyticsSample);
        Assert.Equal([$"mode_changed:{HandlerFixture.Store}:counts>off:console"], f.Admin.Events);
    }

    [Fact]
    public async Task Only_a_new_sample_is_still_a_change()
    {
        f.Installed();
        var settings = f.WithSettings();
        settings.ApplyAnalyticsMode("full");
        f.Settings.Put(HandlerFixture.Store, settings);

        Assert.Equal(ModeRequestOutcome.Applied, await ApplyAsync("full", 0.1));

        Assert.Equal(0.1, f.Settings.Get(HandlerFixture.Store)!.AnalyticsSample);
        Assert.Equal([$"mode_changed:{HandlerFixture.Store}:full>full:console"], f.Admin.Events);
    }

    [Fact]
    public async Task The_mode_the_store_already_has_changes_nothing()
    {
        f.Installed();
        f.WithSettings(); // a new store collects counts

        Assert.Equal(ModeRequestOutcome.Applied, await ApplyAsync("counts"));

        Assert.Equal(0, f.Settings.Writes);
        Assert.Empty(f.Storefront.Calls);
        Assert.Empty(f.Admin.Events);
    }

    [Fact]
    public async Task An_uninstalled_store_is_not_touched()
    {
        f.WithSettings();

        Assert.Equal(ModeRequestOutcome.NotInstalled, await ApplyAsync("full"));
        Assert.Equal(0, f.Settings.Writes);
        Assert.Empty(f.Admin.Events);
    }

    [Fact]
    public async Task A_store_without_a_settings_file_is_not_ready()
    {
        f.Installed();

        Assert.Equal(ModeRequestOutcome.NotReady, await ApplyAsync("full"));
        Assert.Null(f.Settings.Get(HandlerFixture.Store));
    }

    [Theory]
    [InlineData("everything", null)]
    [InlineData("full", 0.0)]
    [InlineData("full", 1.5)]
    public async Task An_unknown_mode_or_a_sample_outside_0_to_1_fails_without_a_write(string mode, double? sample)
    {
        f.Installed();
        f.WithSettings();

        Assert.Equal(ModeRequestOutcome.Failed, await ApplyAsync(mode, sample));
        Assert.Equal(0, f.Settings.Writes);
        Assert.Empty(f.Admin.Events);
    }

    [Fact]
    public async Task A_failed_write_fails_and_reports_nothing()
    {
        f.Installed();
        f.WithSettings();
        f.Settings.FailOnWrite = true;

        Assert.Equal(ModeRequestOutcome.Failed, await ApplyAsync("full"));
        Assert.Empty(f.Storefront.Calls);
        Assert.Empty(f.Admin.Events);
    }

    [Fact]
    public async Task A_failed_republish_fails_although_the_file_has_the_new_mode()
    {
        f.Installed();
        f.WithSettings();
        f.Storefront.PublishSucceeds = false;

        Assert.Equal(ModeRequestOutcome.Failed, await ApplyAsync("full"));
        Assert.Equal("full", f.Settings.Get(HandlerFixture.Store)!.CurrentAnalyticsMode());
    }

    [Fact]
    public async Task A_record_without_a_token_writes_the_file_but_does_not_call_BigCommerce()
    {
        f.Installed(token: "");
        f.WithSettings();

        Assert.Equal(ModeRequestOutcome.Applied, await ApplyAsync("full"));
        Assert.Empty(f.Storefront.Calls);
        Assert.Equal(AnalyticsModes.Full, f.Settings.Get(HandlerFixture.Store)!.CurrentAnalyticsMode());
    }
}
