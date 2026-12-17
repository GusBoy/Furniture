using FilterApp.Application;
using FilterApp.Application.Abstractions;
using FilterApp.Application.Install;
using FilterApp.Application.Stores;

namespace FilterApp.Tests.Application;

public sealed class InstallAppTests
{
    private readonly HandlerFixture f = new();
    private static readonly OAuthCallback Callback = new("code-1", "store_v2_content store_storefront_api", "stores/abc123");

    [Fact]
    public async Task Saves_the_store_with_the_token_and_the_installer()
    {
        var result = await f.Install().HandleAsync(Callback, TestContext.Current.CancellationToken);

        var installed = Assert.IsType<InstallResult.Installed>(result);
        Assert.Equal(new StoreSession(f.Hash, "42", "owner@example.com"), installed.Session);
        Assert.Null(installed.Message);
        Assert.Equal(new StoreRecord(f.Hash, "test-client", "token-code-1", "42", "owner@example.com"), f.Stores.Get("abc123"));
        Assert.Equal(Callback, Assert.Single(f.OAuth.Received));
    }

    [Fact]
    public async Task A_new_store_gets_default_settings_with_the_filters_off()
    {
        await f.Install().HandleAsync(Callback, TestContext.Current.CancellationToken);

        var settings = f.Settings.Get("abc123");
        Assert.NotNull(settings);
        Assert.False(settings.On);
        Assert.Equal("featured", settings.SortingValue);
        Assert.Equal(5, settings.RangesViewModels.Count);
    }

    [Fact]
    public async Task A_reinstall_keeps_the_merchants_settings()
    {
        var existing = f.WithSettings();
        existing.On = true;
        f.Settings.Put(HandlerFixture.Store, existing);

        await f.Install().HandleAsync(Callback, TestContext.Current.CancellationToken);

        Assert.True(f.Settings.Get("abc123")!.On);
        Assert.Equal(2, f.Settings.Get("abc123")!.FiltersViewModels.Count);
    }

    [Fact]
    public async Task Issues_the_token_then_creates_the_page_tags()
    {
        await f.Install().HandleAsync(Callback, TestContext.Current.CancellationToken);
        Assert.Equal(["token", "publish:create"], f.Storefront.Calls);
    }

    [Fact]
    public async Task A_new_token_is_published_to_existing_tags_before_the_tags_are_created()
    {
        f.Storefront.NextToken = TokenCheck.Issued;
        await f.Install().HandleAsync(Callback, TestContext.Current.CancellationToken);
        Assert.Equal(["token", "publish:update", "publish:create"], f.Storefront.Calls);
    }

    [Fact]
    public async Task A_missing_scope_installs_and_tells_the_merchant()
    {
        f.Storefront.NextToken = TokenCheck.MissingScope;
        var installed = Assert.IsType<InstallResult.Installed>(await f.Install().HandleAsync(Callback, TestContext.Current.CancellationToken));
        Assert.Equal(AppMessages.MissingScope, installed.Message);
    }

    [Fact]
    public async Task Sends_one_notification_for_a_new_store()
    {
        await f.Install().HandleAsync(Callback, TestContext.Current.CancellationToken);
        Assert.Equal("abc123", Assert.Single(f.Notifier.Sent).Store.Value);
    }

    [Fact]
    public async Task A_repeated_callback_with_the_same_token_sends_no_notification()
    {
        f.Installed(token: "token-code-1");
        await f.Install().HandleAsync(Callback, TestContext.Current.CancellationToken);
        Assert.Empty(f.Notifier.Sent);
    }

    [Fact]
    public async Task A_failed_notification_does_not_fail_the_install()
    {
        f.Notifier.Fail = true;
        Assert.IsType<InstallResult.Installed>(await f.Install().HandleAsync(Callback, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_refused_code_installs_nothing()
    {
        f.OAuth.Respond = _ => null;

        var failed = Assert.IsType<InstallResult.Failed>(await f.Install().HandleAsync(Callback, TestContext.Current.CancellationToken));

        Assert.Equal(AppMessages.InstallFailed, failed.Message);
        Assert.Null(f.Stores.Get("abc123"));
        Assert.Empty(f.Storefront.Calls);
    }

    [Fact]
    public async Task A_grant_for_a_malformed_store_installs_nothing()
    {
        f.OAuth.Respond = c => new OAuthGrant("test-client", "t", "stores/../x", "42", null);
        Assert.IsType<InstallResult.Failed>(await f.Install().HandleAsync(Callback, TestContext.Current.CancellationToken));
        Assert.Empty(f.Storefront.Calls);
    }

    [Fact]
    public async Task A_database_failure_is_not_hidden()
    {
        f.Stores.FailOnSave = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Install().HandleAsync(Callback, TestContext.Current.CancellationToken));
    }
}
