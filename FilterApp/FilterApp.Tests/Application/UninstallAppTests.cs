using FilterApp.Application.Stores;

namespace FilterApp.Tests.Application;

public sealed class UninstallAppTests
{
    private readonly HandlerFixture f = new();

    [Fact]
    public async Task Removes_the_tags_then_deletes_the_record()
    {
        f.Installed();
        await f.Uninstall().HandleAsync(f.Hash, TestContext.Current.CancellationToken);

        Assert.Equal(["remove"], f.Storefront.Calls);
        Assert.Null(f.Stores.Get(HandlerFixture.Store));
    }

    [Fact]
    public async Task A_failed_tag_removal_still_deletes_the_record()
    {
        f.Installed();
        f.Storefront.RemoveSucceeds = false;

        await f.Uninstall().HandleAsync(f.Hash, TestContext.Current.CancellationToken);

        Assert.Null(f.Stores.Get(HandlerFixture.Store));
    }

    [Fact]
    public async Task A_store_without_a_record_is_still_deleted_and_BigCommerce_is_not_called()
    {
        await f.Uninstall().HandleAsync(f.Hash, TestContext.Current.CancellationToken);

        Assert.Empty(f.Storefront.Calls);
        Assert.Equal([HandlerFixture.Store], f.Stores.Deleted);
    }

    [Fact]
    public async Task A_record_without_a_token_is_deleted_without_calling_BigCommerce()
    {
        f.Stores.Add(new StoreRecord(f.Hash, "client", string.Empty, null, null));
        await f.Uninstall().HandleAsync(f.Hash, TestContext.Current.CancellationToken);

        Assert.Empty(f.Storefront.Calls);
        Assert.Null(f.Stores.Get(HandlerFixture.Store));
    }
}
