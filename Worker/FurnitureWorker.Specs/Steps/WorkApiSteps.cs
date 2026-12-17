using System.Globalization;
using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Application.Work;
using FurnitureWorker.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureWorker.Specs.Steps;

[Binding]
public sealed class WorkApiSteps : IAsyncDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);

    private readonly CountingTimeProvider time = new(Start);
    private readonly InMemoryFilterStores stores = new();
    private readonly GatedFilterFeed feed = new();
    private readonly InMemorySkuBoxSource boxSource = new();
    private readonly SkuBoxCache boxes;
    private readonly JobRunner runner;
    private string key = "";
    private string login = "";
    private WorkReply? reply;

    public WorkApiSteps()
    {
        boxes = new SkuBoxCache(boxSource, NullLogger<SkuBoxCache>.Instance);
        runner = new JobRunner(time, NullLogger<JobRunner>.Instance);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private WorkApi Api() => new(Opt.Monitor(Opt.Worker(key)), stores, feed, boxes, runner, time, NullLogger<WorkApi>.Instance);

    private static string RunningSince => WorkMessages.RunningSince + Start.UtcDateTime.ToString(CultureInfo.CurrentCulture);

    public async ValueTask DisposeAsync()
    {
        feed.FinishAll();
        await runner.DrainAsync(CancellationToken.None);
    }

    [Given("the service key is {string}")]
    public void GivenTheServiceKey(string value) => key = value;

    [Given("the merchant {string} has the stores {string} and {string}")]
    public void GivenTheMerchantHasStores(string merchant, string first, string second)
    {
        login = merchant;
        stores.Stores.Add(InMemoryFilterStores.Store(first, merchant));
        stores.Stores.Add(InMemoryFilterStores.Store(second, merchant));
    }

    [Given(@"the box list has loaded with ""(.*)"" in (\d+) boxes and ""(.*)"" in (\d+) box")]
    public async Task GivenTheBoxListHasLoaded(string first, int firstBoxes, string second, int secondBoxes)
    {
        boxSource.Rows.Add(new SkuBox(first, "Beds", "[" + firstBoxes + "]", 1));
        boxSource.Rows.Add(new SkuBox(second, "Sofas", "[" + secondBoxes + "]", 0));
        Assert.True(await boxes.ReloadAsync(Ct));
    }

    [When("a site with the key asks for the boxes of {string} and {string}")]
    public void WhenASiteAsks(string first, string second) => reply = Api().GetBoxes(key, [first, second]);

    [When("a site with the key {string} asks for the boxes of {string} and {string}")]
    public void WhenASiteWithKeyAsks(string clientId, string first, string second) => reply = Api().GetBoxes(clientId, [first, second]);

    [Then("it gets the boxes of {string} only")]
    public void ThenItGetsTheBoxesOf(string sku) =>
        Assert.Equal(sku, Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<SkuBox>>(reply!.Body)).ComplexSku);

    [Then("it is told {string}")]
    [Then("they are told {string}")]
    public void ThenTheyAreTold(string text) => Assert.Equal(text, reply!.Body);

    [Then("they are told \"Running since\" the start time")]
    public void ThenTheyAreToldRunningSince() => Assert.Equal(RunningSince, reply!.Body);

    [Given("the merchant started the filter run of {string}")]
    [When("the merchant starts the filter run of {string}")]
    public async Task WhenTheMerchantStarts(string store) => reply = await Api().RunFilterAsync(key, login, store, CancellationToken.None, Ct);

    [When("the merchant {string} starts the filter run of {string}")]
    public async Task WhenAnotherMerchantStarts(string merchant, string store) =>
        reply = await Api().RunFilterAsync(key, merchant, store, CancellationToken.None, Ct);

    [Then("the status of {string} is \"Running since\" the start time")]
    public async Task ThenTheStatusIsRunningSince(string store) =>
        Assert.Equal(RunningSince, (await Api().StatusFilterAsync(key, login, store, Ct)).Body);

    [Then("the status of {string} is {string}")]
    public async Task ThenTheStatusIs(string store, string status) =>
        Assert.Equal(status, (await Api().StatusFilterAsync(key, login, store, Ct)).Body);

    [Then("the filter of {string} was started once")]
    public async Task ThenTheFilterWasStartedOnce(string store)
    {
        await Wait.UntilAsync(() => !feed.Started.IsEmpty);
        Assert.Equal([store], feed.Started);
    }

    [When("the admin asks for the stores of {string}")]
    public async Task WhenTheAdminAsks(string merchant) => reply = await Api().StatusAllAsync(key, merchant, Ct);

    [Then("the stores are:")]
    public void ThenTheStoresAre(DataTable table)
    {
        var list = Assert.IsAssignableFrom<IReadOnlyList<DomainInfo>>(reply!.Body);
        Assert.Equal(table.Rows.Select(r => r["store"]), list.Select(d => d.StoreID));
        foreach (var (row, domain) in table.Rows.Zip(list))
        {
            Assert.StartsWith(row["status"], domain.Status, StringComparison.Ordinal);
        }
    }
}
