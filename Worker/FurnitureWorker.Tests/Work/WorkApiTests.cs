using System.Globalization;
using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Application.Work;
using FurnitureWorker.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureWorker.Tests.Work;

/// <summary>The legacy WorkController rules, one by one, and where the port is stricter.</summary>
public sealed class WorkApiTests
{
    private const string Key = "key-1";
    private const string Login = "owner@example.com";
    private static readonly DateTimeOffset Start = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);

    private readonly CountingTimeProvider time = new(Start);
    private readonly InMemoryFilterStores stores = new();
    private readonly GatedFilterFeed feed = new();
    private readonly InMemorySkuBoxSource boxSource = new();
    private readonly SkuBoxCache boxes;
    private readonly JobRunner runner;
    private string clientKey = Key;

    public WorkApiTests()
    {
        boxes = new SkuBoxCache(boxSource, NullLogger<SkuBoxCache>.Instance);
        runner = new JobRunner(time, NullLogger<JobRunner>.Instance);
        stores.Stores.Add(InMemoryFilterStores.Store("store1", Login));
        stores.Stores.Add(InMemoryFilterStores.Store("store2", Login));
        stores.Stores.Add(InMemoryFilterStores.Store("other", "someone@example.com"));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private WorkApi Api() =>
        new(Opt.Monitor(Opt.Worker(clientKey)), stores, feed, boxes, runner, time, NullLogger<WorkApi>.Instance);

    private static string RunningSince(DateTimeOffset since) =>
        WorkMessages.RunningSince + since.UtcDateTime.ToString(CultureInfo.CurrentCulture);

    // GetBoxes

    [Fact]
    public async Task GetBoxes_answers_the_boxes_of_the_skus()
    {
        boxSource.Rows.AddRange([new SkuBox("A1", "Beds", "[1]", 1), new SkuBox("B2", "Sofas", "[2]", 0)]);
        await boxes.ReloadAsync(Ct);

        var reply = Api().GetBoxes(Key, ["B2"]);

        var list = Assert.IsAssignableFrom<IReadOnlyList<SkuBox>>(reply.Body);
        Assert.Equal("B2", Assert.Single(list).ComplexSku);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("wrong")]
    [InlineData("KEY-1")]
    public void GetBoxes_needs_the_key(string? clientId) =>
        Assert.Equal(WorkMessages.AccessDenied, Api().GetBoxes(clientId, ["A1"]).Body);

    [Fact]
    public void An_empty_key_setting_lets_nobody_in()
    {
        // Legacy: "" == "" let a caller without the header in when the setting was empty.
        clientKey = "";

        Assert.Equal(WorkMessages.AccessDenied, Api().GetBoxes(null, ["A1"]).Body);
        Assert.Equal(WorkMessages.AccessDenied, Api().GetBoxes("", ["A1"]).Body);
    }

    [Fact]
    public async Task GetBoxes_with_no_match_says_it_cannot_find_it()
    {
        boxSource.Rows.Add(new SkuBox("A1", "Beds", "[1]", 1));
        await boxes.ReloadAsync(Ct);

        Assert.Equal(WorkMessages.NotFound, Api().GetBoxes(Key, ["Z9"]).Body);
        Assert.Equal(WorkMessages.NotFound, Api().GetBoxes(Key, null).Body);
    }

    [Fact]
    public void GetBoxes_before_the_boxes_are_loaded_says_it_cannot_find_it_instead_of_failing() =>
        Assert.Equal(WorkMessages.NotFound, Api().GetBoxes(Key, ["A1"]).Body);

    // RunFilter

    [Fact]
    public async Task RunFilter_starts_the_store_s_run()
    {
        var reply = await Api().RunFilterAsync(Key, Login, "store1", Ct, Ct);

        Assert.Equal(WorkMessages.Executed, reply.Body);
        await Wait.UntilAsync(() => feed.Started.Contains("store1"));
        feed.Finish("store1");
        await runner.DrainAsync(Ct);
    }

    [Fact]
    public async Task RunFilter_while_the_run_is_going_says_since_when_and_starts_nothing()
    {
        var api = Api();
        await api.RunFilterAsync(Key, Login, "store1", Ct, Ct);
        time.Advance(TimeSpan.FromMinutes(3));

        var reply = await api.RunFilterAsync(Key, Login, "store1", Ct, Ct);

        Assert.Equal(RunningSince(Start), reply.Body);
        await Wait.UntilAsync(() => !feed.Started.IsEmpty);
        Assert.Single(feed.Started);
        feed.Finish("store1");
        await runner.DrainAsync(Ct);
        Assert.Equal(WorkMessages.Executed, (await api.RunFilterAsync(Key, Login, "store1", Ct, Ct)).Body);
        feed.Finish("store1");
        await runner.DrainAsync(Ct);
    }

    [Fact]
    public async Task Two_stores_run_at_the_same_time()
    {
        var api = Api();

        Assert.Equal(WorkMessages.Executed, (await api.RunFilterAsync(Key, Login, "store1", Ct, Ct)).Body);
        Assert.Equal(WorkMessages.Executed, (await api.RunFilterAsync(Key, Login, "store2", Ct, Ct)).Body);

        feed.Finish("store1");
        feed.Finish("store2");
        await runner.DrainAsync(Ct);
    }

    [Theory]
    [InlineData("wrong", Login, "store1")]
    [InlineData(Key, "someone@example.com", "store1")]
    [InlineData(Key, null, "store1")]
    [InlineData(Key, Login, "other")]
    [InlineData(Key, Login, "missing")]
    [InlineData(Key, Login, null)]
    [InlineData(Key, Login, "STORE1")]
    public async Task RunFilter_needs_the_key_and_the_store_s_own_login(string? clientId, string? login, string? id)
    {
        var reply = await Api().RunFilterAsync(clientId, login, id, Ct, Ct);

        Assert.Equal(WorkMessages.AccessDenied, reply.Body);
        Assert.Empty(feed.Started);
    }

    [Fact]
    public async Task A_failed_run_is_not_running_any_more()
    {
        var api = Api();
        await api.RunFilterAsync(Key, Login, "store1", Ct, Ct);
        await Wait.UntilAsync(() => !feed.Started.IsEmpty);

        feed.Fail("store1");
        await runner.DrainAsync(Ct);

        Assert.Equal(WorkMessages.NotRunning, (await api.StatusFilterAsync(Key, Login, "store1", Ct)).Body);
    }

    [Fact]
    public async Task A_database_error_answers_a_plain_service_error_not_the_exception_text()
    {
        stores.Failure = new InvalidOperationException("Login failed for user 'sa' on server sql01");

        Assert.Equal(WorkMessages.ServiceError, (await Api().RunFilterAsync(Key, Login, "store1", Ct, Ct)).Body);
        Assert.Equal(WorkMessages.ServiceError, (await Api().StatusFilterAsync(Key, Login, "store1", Ct)).Body);
        Assert.Equal(WorkMessages.ServiceError, (await Api().StatusAllAsync(Key, Login, Ct)).Body);
        Assert.Equal(WorkMessages.DomainsError, (await Api().GetFilterDomainsAsync(Key, Login, Ct)).Body);
    }

    // StatusFilter

    [Fact]
    public async Task StatusFilter_says_not_running_or_since_when()
    {
        var api = Api();
        Assert.Equal(WorkMessages.NotRunning, (await api.StatusFilterAsync(Key, Login, "store1", Ct)).Body);

        await api.RunFilterAsync(Key, Login, "store1", Ct, Ct);

        Assert.Equal(RunningSince(Start), (await api.StatusFilterAsync(Key, Login, "store1", Ct)).Body);
        feed.Finish("store1");
        await runner.DrainAsync(Ct);
    }

    [Theory]
    [InlineData("wrong", Login, "store1")]
    [InlineData(Key, "someone@example.com", "store1")]
    public async Task StatusFilter_needs_the_key_and_the_login(string? clientId, string? login, string id) =>
        Assert.Equal(WorkMessages.AccessDenied, (await Api().StatusFilterAsync(clientId, login, id, Ct)).Body);

    [Fact]
    public async Task StatusFilter_without_a_store_lists_the_login_s_stores_with_their_status()
    {
        var api = Api();
        await api.RunFilterAsync(Key, Login, "store2", Ct, Ct);

        var reply = await api.StatusAllAsync(Key, Login, Ct);

        var list = Assert.IsAssignableFrom<IReadOnlyList<DomainInfo>>(reply.Body);
        Assert.Equal(
            [
                new DomainInfo("Store store1", "store1.example.com", "store1", "/dav/store1", false, false, WorkMessages.NotRunning, "---"),
                new DomainInfo("Store store2", "store2.example.com", "store2", "/dav/store2", false, false, RunningSince(Start), "---"),
            ],
            list);
        feed.Finish("store2");
        await runner.DrainAsync(Ct);
    }

    [Fact]
    public async Task The_store_list_needs_the_key_now() =>
        // Legacy StatusFilter() and GetFilterDomains() did not check Client_Id; the client admin always sends it.
        Assert.Equal(WorkMessages.AccessDenied, (await Api().StatusAllAsync(null, Login, Ct)).Body);

    // GetFilterDomains

    [Fact]
    public async Task GetFilterDomains_lists_the_login_s_stores_with_their_settings()
    {
        var reply = await Api().GetFilterDomainsAsync(Key, Login, Ct);

        var list = Assert.IsAssignableFrom<IReadOnlyList<DomainInfo>>(reply.Body);
        Assert.Equal(
            [
                new DomainInfo("Store store1", "store1.example.com", "store1", "/dav/store1", false, true, null, null),
                new DomainInfo("Store store2", "store2.example.com", "store2", "/dav/store2", false, true, null, null),
            ],
            list);
    }

    [Fact]
    public async Task GetFilterDomains_needs_the_key_now() =>
        Assert.Equal(WorkMessages.AccessDenied, (await Api().GetFilterDomainsAsync("wrong", Login, Ct)).Body);

    [Fact]
    public async Task A_login_without_stores_gets_an_empty_list() =>
        Assert.Empty(Assert.IsAssignableFrom<IReadOnlyList<DomainInfo>>((await Api().GetFilterDomainsAsync(Key, "nobody", Ct)).Body));
}
