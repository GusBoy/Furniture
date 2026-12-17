using OrangeFilters.Analytics.Jobs;
using OrangeFilters.Analytics.Partitions;
using OrangeFilters.Analytics.Specs.Support;
using Reqnroll;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Steps;

/// <summary>
/// Steps of features/data-deletion.feature that the nightly job answers (task 3.4): deletion after the app was uninstalled, the
/// retention of partitions and rollups, and one run with two copies of the service. Deletion from the console is task 5.
/// </summary>
[Binding]
public sealed class DeletionSteps(IngestWorld ingest, JobsWorld jobs)
{
    private const string StoreTables = "event daily_store daily_facet daily_search daily_zero admin_event settings_history";
    private NightlyJob[] _copies = [];

    private async Task<int> StoreAsync(string name)
    {
        if (ingest.StoreIds.TryGetValue(name, out var id)) return id;
        id = ingest.StoreIds.Count + 1;
        ingest.StoreIds[name] = id;
        await Database.ExecAsync($"INSERT INTO analytics.store (store_id, domain, store_hash, ingest_key, mode) VALUES ({id}, '{name}.com', '{name.Replace("-", "", StringComparison.Ordinal)}', 'k-{name}', 'counts')");
        // a little of everything a store has: events, rollups, admin events and settings history
        var now = ingest.Clock.GetUtcNow();
        await EventScript.InsertAsync(EventScript.Session(id, Guid.NewGuid(), Guid.NewGuid(), now.AddHours(-1),
            "list_view Sofas; filter_apply Color=Grey (3); product_click #7", jobs.Category));
        await Database.ExecAsync($"""
            INSERT INTO analytics.daily_store (store_id, day, list_views) VALUES ({id}, DATE '{now.AddDays(-1):yyyy-MM-dd}', 1);
            INSERT INTO analytics.daily_facet (store_id, day, facet, value, applies) VALUES ({id}, DATE '{now.AddDays(-1):yyyy-MM-dd}', 'Color', 'Grey', 1);
            INSERT INTO analytics.daily_search (store_id, day, term, searches) VALUES ({id}, DATE '{now.AddDays(-1):yyyy-MM-dd}', 'sofa', 1);
            INSERT INTO analytics.daily_zero (store_id, day, sel, views) VALUES ({id}, DATE '{now.AddDays(-1):yyyy-MM-dd}', 'Color=Pink', 1);
            INSERT INTO analytics.admin_event (store_id, at, name) VALUES ({id}, now(), 'settings_open');
            INSERT INTO analytics.settings_history (store_id, at, after, changed) VALUES ({id}, now(), jsonb_build_object(), ARRAY['On']);
            """);
        return id;
    }

    private static async Task<int> RowsOfAsync(int storeId)
    {
        var total = 0;
        foreach (var table in StoreTables.Split(' '))
            total += (int)await Database.ScalarAsync<long>($"SELECT count(*) FROM analytics.{table} WHERE store_id = {storeId}");
        return total + (int)await Database.ScalarAsync<long>($"SELECT count(*) FROM analytics.store WHERE store_id = {storeId}");
    }

    /// <summary>What must survive: the store, its 3 events, its old admin event and settings history (rollups are recomputed nightly; a reinstall adds its own admin event).</summary>
    private static async Task<string> KeptOfAsync(int storeId) => (await Database.ColumnAsync($"""
        SELECT concat_ws(' ', (SELECT count(*) FROM analytics.store WHERE store_id = {storeId}),
          (SELECT count(*) FROM analytics.event WHERE store_id = {storeId}),
          (SELECT count(*) FROM analytics.admin_event WHERE store_id = {storeId} AND name = 'settings_open'),
          (SELECT count(*) FROM analytics.settings_history WHERE store_id = {storeId}))
        """)).Single();

    // ---------- uninstalled stores ----------

    [Given(@"^магазин ""([^""]*)"" удалил приложение (\d+) дней назад$")]
    public async Task МагазинУдалилПриложение(string store, int days)
    {
        await StoreAsync("orange5"); // a store that stays, to see the deletion takes only the one store
        var id = await StoreAsync(store);
        await Database.ExecAsync($"UPDATE analytics.store SET uninstalled_at = '{ingest.Clock.GetUtcNow().AddDays(-days):O}' WHERE store_id = {id}");
    }

    [When(@"^отработала ночная задача удаления$")]
    [When(@"^отработала задача сроков хранения$")]
    public async Task ОтработалаНочнаяЗадача() => Assert.Equal(NightlyOutcome.Done, await jobs.RunNightAsync());

    [When(@"^магазин ""([^""]*)"" ставит приложение снова$")]
    public async Task СтавитПриложениеСнова(string store)
    {
        // what FilterAppWeb sends from its install callback
        var body = FilterAppWeb.Helper.AdminEvents.Installed(store, "1", FilterAppWeb.Helper.AdminEvents.Shop($"https://{store}.com", "counts", $"k-{store}", null));
        var response = await ingest.PostAdminAsync(body.ToString(Newtonsoft.Json.Formatting.None));
        Assert.Equal(System.Net.HttpStatusCode.NoContent, response.StatusCode);
    }

    [When(@"^проходит ещё (\d+) дней$")]
    public async Task ПроходитЕщёДней(int days)
    {
        for (var i = 0; i < days; i++)
        {
            ingest.Clock.Advance(TimeSpan.FromDays(1));
            Assert.Equal(NightlyOutcome.Done, await jobs.RunNightAsync()); // every night runs
        }
    }

    [Then(@"^данные ""([^""]*)"" на месте$")]
    public async Task ДанныеНаМесте(string store) => Assert.Equal("1 3 1 1", await KeptOfAsync(ingest.StoreIds[store]));

    [Then(@"^данные ""([^""]*)"" удалены$")]
    public async Task ДанныеУдалены(string store)
    {
        var id = ingest.StoreIds[store];
        Assert.Equal(0, await RowsOfAsync(id));
        Assert.Equal("1 3 1 1", await KeptOfAsync(ingest.StoreIds["orange5"]));
        Assert.Equal(1L, await Database.ScalarAsync<long>($"SELECT count(*) FROM analytics.audit_log WHERE action = 'delete_store_data' AND store_id = {id}"));
    }

    // ---------- retention ----------

    [Given(@"^есть сводки за ""([^""]*)"" и ""([^""]*)""$")]
    public async Task ЕстьСводкиЗа(string first, string second) =>
        await Database.ExecAsync($"""
            INSERT INTO analytics.daily_store (store_id, day, list_views) VALUES (1, DATE '{first}', 5), (1, DATE '{second}', 7);
            INSERT INTO analytics.daily_facet (store_id, day, facet, value, applies) VALUES (1, DATE '{first}', 'Color', 'Red', 1), (1, DATE '{second}', 'Color', 'Red', 1);
            """);

    [Then(@"^сводок за ""([^""]*)"" нет$")]
    public async Task СводокНет(string day) => Assert.Equal(0L, await RollupRowsAsync(day));

    [Then(@"^сводки за ""([^""]*)"" есть$")]
    public async Task СводкиЕсть(string day) => Assert.Equal(2L, await RollupRowsAsync(day));

    private static async Task<long> RollupRowsAsync(string day) => await Database.ScalarAsync<long>($"""
        SELECT (SELECT count(*) FROM analytics.daily_store WHERE day = DATE '{day}') + (SELECT count(*) FROM analytics.daily_facet WHERE day = DATE '{day}')
        """);

    [BeforeStep]
    public async Task MonthsOfHistoryAsync(ScenarioContext scenario)
    {
        // "Старые секции удаляются целиком": the service has run since January, so this month and the four before it have their
        // partitions, made by the partition job month after month
        if (scenario.StepContext.StepInfo.Text != "отработала задача сроков хранения") return;
        var month = MonthPartition.MonthOf(ingest.Clock.GetUtcNow());
        for (var i = 4; i >= 0; i--) await Database.ExecAsync(MonthPartition.CreateSql(month.AddMonths(-i)));
    }

    [Then(@"^секции ""([^""]*)"" нет$")]
    public async Task СекцииНет(string name) => Assert.DoesNotContain(name, await PartitionsAsync());

    [Then(@"^секции (.+) есть$")]
    public async Task СекцииЕсть(string list)
    {
        var names = await PartitionsAsync();
        foreach (var name in list.Split(',', StringSplitOptions.TrimEntries).Select(n => n.Trim('"'))) Assert.Contains(name, names);
    }

    private static Task<List<string>> PartitionsAsync() => Database.ColumnAsync("""
        SELECT c.relname FROM pg_inherits i JOIN pg_class c ON c.oid = i.inhrelid JOIN pg_class p ON p.oid = i.inhparent
        JOIN pg_namespace n ON n.oid = p.relnamespace WHERE n.nspname = 'analytics' AND p.relname = 'event'
        """);

    // ---------- one run with two copies ----------

    [Given(@"^два экземпляра службы$")]
    public void ДваЭкземпляра() => _copies = [jobs.NewJob(), jobs.NewJob()];

    [When(@"^оба запускают ночную задачу одновременно$")]
    public async Task ОбаЗапускают()
    {
        jobs.RunDay = NightlyPlan.RunDay(ingest.Clock.GetUtcNow(), TimeZoneInfo.Utc);
        using var start = new SemaphoreSlim(0);
        var runs = _copies.Select(async job => { await start.WaitAsync(); return await job.RunAsync(jobs.RunDay.Value, CancellationToken.None); }).ToList();
        start.Release(runs.Count);
        jobs.Outcomes.AddRange(await Task.WhenAll(runs));
    }

    [Then(@"^задача выполнена один раз$")]
    public void ВыполненаОдинРаз() => Assert.Single(jobs.Outcomes, o => o == NightlyOutcome.Done);

    [Then(@"^в analytics\.job_run одна запись за этот запуск$")]
    public async Task ОднаЗаписьВJobRun() => Assert.Equal(1L, await Database.ScalarAsync<long>(
        "SELECT count(*) FROM analytics.job_run WHERE job = 'nightly' AND run_for = @d", ("d", jobs.RunDay!.Value)));
}
