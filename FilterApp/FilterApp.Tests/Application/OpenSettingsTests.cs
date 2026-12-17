using FilterApp.Application;
using FilterApp.Application.Abstractions;
using FilterApp.Application.Settings;
using FilterApp.Application.Stores;

namespace FilterApp.Tests.Application;

public sealed class OpenSettingsTests
{
    private readonly HandlerFixture f = new();

    [Fact]
    public async Task A_store_without_a_record_must_install_again()
    {
        var page = await f.Open().HandleAsync(f.Hash, TestContext.Current.CancellationToken);

        Assert.Equal(SettingsPageState.NotInstalled, page.State);
        Assert.Equal(AppMessages.NotInstalled, page.Message);
        Assert.Empty(f.Storefront.Calls);
    }

    [Fact]
    public async Task Without_a_settings_file_the_page_says_not_ready()
    {
        f.Installed();
        var page = await f.Open().HandleAsync(f.Hash, TestContext.Current.CancellationToken);

        Assert.Equal(SettingsPageState.NotReady, page.State);
        Assert.Null(page.Settings);
        Assert.Equal(AppMessages.NotReady, page.Message);
    }

    [Fact]
    public async Task With_a_settings_file_the_form_shows_it()
    {
        f.Installed();
        f.WithSettings();

        var page = await f.Open().HandleAsync(f.Hash, TestContext.Current.CancellationToken);

        Assert.Equal(SettingsPageState.Ready, page.State);
        Assert.Null(page.Message);
        Assert.Equal(["Color", "Size"], page.Settings!.FiltersViewModels.Select(x => x.Text));
    }

    [Fact]
    public async Task Opening_checks_the_storefront_token()
    {
        f.Installed();
        f.WithSettings();
        await f.Open().HandleAsync(f.Hash, TestContext.Current.CancellationToken);
        Assert.Equal(["token"], f.Storefront.Calls);
    }

    [Fact]
    public async Task A_new_token_is_published_without_creating_tags()
    {
        f.Installed();
        f.WithSettings();
        f.Storefront.NextToken = TokenCheck.Issued;

        await f.Open().HandleAsync(f.Hash, TestContext.Current.CancellationToken);

        Assert.Equal(["token", "publish:update"], f.Storefront.Calls);
    }

    [Fact]
    public async Task A_missing_scope_message_wins_over_not_ready()
    {
        f.Installed();
        f.Storefront.NextToken = TokenCheck.MissingScope;

        var page = await f.Open().HandleAsync(f.Hash, TestContext.Current.CancellationToken);

        Assert.Equal(SettingsPageState.NotReady, page.State);
        Assert.Equal(AppMessages.MissingScope, page.Message);
    }

    [Fact]
    public async Task A_record_without_a_token_does_not_call_BigCommerce()
    {
        f.Stores.Add(new StoreRecord(f.Hash, "client", string.Empty, null, null));
        f.WithSettings();

        Assert.Equal(SettingsPageState.Ready, (await f.Open().HandleAsync(f.Hash, TestContext.Current.CancellationToken)).State);
        Assert.Empty(f.Storefront.Calls);
    }
}
