using System.Globalization;
using OrangeFilters.Analytics.Jobs;
using OrangeFilters.Analytics.Specs.Support;
using Reqnroll;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Steps;

/// <summary>
/// Steps of features/console-reports.feature that the nightly rollups answer (task 3.4). Until the console exists (task 5), the
/// "Гас открывает" steps read the rollup rows that its screens will show; task 5 rebinds them to the pages, and the numbers expected
/// stay the same.
/// </summary>
[Binding]
public sealed class ReportSteps(IngestWorld ingest, JobsWorld jobs)
{
    private int _store;
    private int? _category;

    private static DateOnly Day(string text) => DateOnly.Parse(text, CultureInfo.InvariantCulture);

    [Given(@"^магазины ""([^""]*)"" и ""([^""]*)"" с часовым поясом ""([^""]*)""$")]
    public async Task МагазиныСЧасовымПоясом(string first, string second, string zone)
    {
        foreach (var name in new[] { first, second })
        {
            var id = ingest.StoreIds.Count + 1;
            ingest.StoreIds[name] = id;
            await Database.ExecAsync($"INSERT INTO analytics.store (store_id, domain, store_hash, ingest_key, mode, time_zone) VALUES ({id}, '{name}.com', '{name}', 'k-{name}', 'full', '{zone}')");
        }
    }

    [Given(@"^для ""([^""]*)"" за ""([^""]*)"" есть события:$")]
    public async Task ДляЗаЕстьСобытия(string store, string day, DataTable table)
    {
        var storeId = ingest.StoreIds[store];
        var zone = TimeZoneInfo.FindSystemTimeZoneById(await Database.ScalarAsync<string>($"SELECT time_zone FROM analytics.store WHERE store_id = {storeId}"));
        var noon = Day(day).ToDateTime(new TimeOnly(12, 0));
        var start = new DateTimeOffset(noon, zone.GetUtcOffset(noon));
        var rows = new List<EventScript.Row>();
        foreach (var (row, i) in table.Rows.Select((r, i) => (r, i)))
        {
            var session = row["сессия"];
            var events = EventScript.Session(storeId, Guid.Parse(IngestWorld.Id(session)), Guid.Parse(IngestWorld.Id("pv-" + session)),
                start.AddMinutes(i * 10), row["события"], jobs.Category);
            jobs.Sessions[session] = events;
            rows.AddRange(events);
        }
        await EventScript.InsertAsync(rows);
    }

    [Given(@"^ночная задача сводок отработала за ""([^""]*)""$")]
    [When(@"^ночная задача сводок отработала за ""([^""]*)""$")]
    public async Task СводкиЗа(string day)
    {
        Assert.Equal(NightlyOutcome.Done, await jobs.NewJob().RecomputeAsync([Day(day)], CancellationToken.None));
        jobs.RollupsBefore = await JobsWorld.RollupsOfAsync(Day(day));
    }

    [When(@"^ночная задача сводок отработала за ""([^""]*)"" ещё раз$")]
    public async Task СводкиЗаЕщёРаз(string day) =>
        Assert.Equal(NightlyOutcome.Done, await jobs.NewJob().RecomputeAsync([Day(day)], CancellationToken.None));

    [Then(@"^сводки за ""([^""]*)"" не изменились$")]
    public async Task СводкиНеИзменились(string day)
    {
        Assert.False(string.IsNullOrEmpty(jobs.RollupsBefore));
        Assert.Equal(jobs.RollupsBefore, await JobsWorld.RollupsOfAsync(Day(day)));
    }

    [Given(@"^событие магазина ""([^""]*)"" получено ""([^""]*) UTC""$")]
    public async Task СобытиеПолучено(string store, string at)
    {
        var received = DateTimeOffset.Parse(at + "Z", CultureInfo.InvariantCulture);
        await EventScript.InsertAsync(EventScript.Session(ingest.StoreIds[store], Guid.NewGuid(), Guid.NewGuid(), received,
            "search \"tz-check\" (5)", jobs.Category));
    }

    [When(@"^ночная задача сводок отработала$")]
    public async Task НочнаяЗадачаОтработала()
    {
        // the night after the latest event's UTC day: it rolls up that day and the one before, so any time zone's day of the event
        var latest = await Database.ScalarAsync<DateTime>("SELECT max(received_at) FROM analytics.event");
        ingest.Clock.SetUtcNow(new DateTimeOffset(DateOnly.FromDateTime(latest).AddDays(1).ToDateTime(new TimeOnly(3, 0)), TimeSpan.Zero));
        Assert.Equal(NightlyOutcome.Done, await jobs.RunNightAsync());
    }

    [Then(@"^событие учтено в дне ""([^""]*)""$")]
    public async Task СобытиеУчтеноВДне(string day) =>
        Assert.Equal([day], await Database.ColumnAsync("SELECT to_char(day, 'YYYY-MM-DD') FROM analytics.daily_search WHERE term = 'tz-check'"));

    [Given(@"^событие \((pv\d+), (\d+)\) сессии (\S+) записано дважды$")]
    public async Task СобытиеЗаписаноДважды(string _, int seq, string session)
    {
        var row = jobs.Sessions[session].Single(r => r.Seq == seq);
        await EventScript.InsertAsync([row with { ReceivedAt = row.ReceivedAt.AddSeconds(3) }]); // the resent batch, received later
    }

    [Then(@"^переходов в товар у ""([^""]*)"" за день (\d+)$")]
    public async Task ПереходовВТоварЗаДень(string store, int clicks) =>
        Assert.Equal(clicks, await Database.ScalarAsync<int>($"SELECT product_clicks FROM analytics.daily_store WHERE store_id = {ingest.StoreIds[store]}"));

    // ---------- screens, read from the rollups until task 5 ----------

    [When(@"^Гас открывает ""Обзор"" магазина ""([^""]*)"" за ""([^""]*)""$")]
    public void ГасОткрываетОбзор(string store, string _) => _store = ingest.StoreIds[store];

    [Then(@"^показы списков (\d+), сессий с фильтром (\d+), тупиков с нулём (\d+), уходов без перехода после фильтра (\d+), переходов в товар (\d+)$")]
    public async Task ОбзорЧисла(int views, int sessions, int zero, int leaves, int clicks) =>
        Assert.Equal([$"{views} {sessions} {zero} {leaves} {clicks}"], await Database.ColumnAsync(
            $"SELECT concat_ws(' ', list_views, sessions_with_filter, zero_result_views, leaves_without_click, product_clicks) FROM analytics.daily_store WHERE store_id = {_store}"));

    [When(@"^Гас открывает ""Фильтры"" магазина ""([^""]*)"" категории ""([^""]*)""$")]
    public void ГасОткрываетФильтры(string store, string category)
    {
        _store = ingest.StoreIds[store];
        _category = jobs.Category(category);
    }

    [Then(@"^у ""([^""]*)=([^""]*)"" выборов (\d+), снятий (\d+), быстрых снятий (\d+), переходов в товар после выбора (\d+)$")]
    public async Task УФильтраВыборов(string facet, string value, int applies, int removes, int quick, int clicks) =>
        Assert.Equal($"{applies} {removes} {quick} {clicks}", await FacetAsync(facet, value, "applies, removes, quick_removes, clicks_after"));

    [Then(@"^у ""([^""]*)=([^""]*)"" выборов (\d+), тупиков (\d+)$")]
    public async Task УФильтраТупиков(string facet, string value, int applies, int zero) =>
        Assert.Equal($"{applies} {zero}", await FacetAsync(facet, value, "applies, zero_results"));

    [When(@"^Гас открывает ""Тупики"" магазина ""([^""]*)""$")]
    public void ГасОткрываетТупики(string store) => _store = ingest.StoreIds[store];

    [Then(@"^первая строка ""([^""]*)"" с числом (\d+)$")]
    public async Task ПерваяСтрока(string sel, int views) =>
        Assert.Equal($"{sel} {views}", (await Database.ColumnAsync(
            $"SELECT sel || ' ' || sum(views) FROM analytics.daily_zero WHERE store_id = {_store} GROUP BY sel ORDER BY sum(views) DESC, sel LIMIT 1")).Single());

    private async Task<string> FacetAsync(string facet, string value, string columns) =>
        (await Database.ColumnAsync($"""
            SELECT concat_ws(' ', {columns}) FROM analytics.daily_facet
            WHERE store_id = {_store} AND category_id = {_category} AND facet = '{facet}' AND value = '{value}'
            """)).Single();
}
