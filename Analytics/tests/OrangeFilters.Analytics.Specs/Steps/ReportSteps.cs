using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using FilterAppWeb.Helper;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OrangeFilters.Analytics.Reports;
using OrangeFilters.Analytics.Reports.Components;
using OrangeFilters.Analytics.Jobs;
using OrangeFilters.Analytics.Specs.Support;
using Reqnroll;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Steps;

/// <summary>
/// Steps of features/console-reports.feature: the nightly rollups (task 3.4) and the panel's screens (task 5.1). "Гас открывает"
/// reads the data as the console will (ReportQueries, login of_read) and renders the screen; the Then steps read the rendered page.
/// Sign-in and the store's tab (tasks 5.2, 5.4) are not here yet, so their scenarios show as skipped.
/// </summary>
[Binding]
public sealed partial class ReportSteps(IngestWorld ingest, JobsWorld jobs, ScreenWorld screens)
{
    private DateOnly _day = new(2027, 1, 10);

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
        _day = Day(day);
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
        // the names the screens show; in production the admin is to report them (design, decision 25)
        foreach (var (name, id) in jobs.Categories)
            await Database.ExecAsync($"INSERT INTO analytics.category (store_id, category_id, name) VALUES ({storeId}, {id}, '{name}') ON CONFLICT DO NOTHING");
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

    // ---------- the screens (task 5.1) ----------

    private ReportPeriod Last30 => ReportPeriod.Last(30, _day);

    private int StoreId(string store) => ingest.StoreIds[store];

    [When(@"^Гас открывает ""Обзор"" магазина ""([^""]*)"" за ""([^""]*)""$")]
    public async Task ГасОткрываетОбзор(string store, string day) =>
        await screens.ShowAsync<OverviewScreen>(await screens.Queries.OverviewAsync(StoreId(store), ReportPeriod.Create(Day(day), Day(day))));

    [Then(@"^показы списков (\d+), сессий с фильтром (\d+), тупиков с нулём (\d+), уходов без перехода после фильтра (\d+), переходов в товар (\d+)$")]
    public void ОбзорЧисла(string views, string sessions, string zero, string leaves, string clicks)
    {
        var (headers, rows) = screens.Table("overview-totals");
        var total = headers.Zip(rows.Single()).ToDictionary(p => p.First, p => p.Second, StringComparer.Ordinal);
        Assert.Equal([views, sessions, zero, leaves, clicks], [total["Показы списков"], total["Сессии с фильтром"], total["Тупики (ноль товаров)"],
            total["Уходы без перехода после фильтра"], total["Переходы в товар"]]);
    }

    [When(@"^Гас открывает ""Фильтры"" магазина ""([^""]*)"" категории ""([^""]*)""$")]
    public async Task ГасОткрываетФильтры(string store, string category) =>
        await screens.ShowAsync<FiltersScreen>(await screens.Queries.FiltersAsync(StoreId(store), Last30, jobs.Category(category)));

    [When(@"^Гас открывает ""Фильтры"" магазина ""([^""]*)"" категории ""([^""]*)"" за (\d+) дней$")]
    public async Task ГасОткрываетФильтрыЗа(string store, string category, int days) =>
        await screens.ShowAsync<FiltersScreen>(await screens.Queries.FiltersAsync(StoreId(store), ReportPeriod.Last(days, _day), jobs.Category(category)));

    [Then(@"^у ""([^""]*)=([^""]*)"" выборов (\d+), снятий (\d+), быстрых снятий (\d+), переходов в товар после выбора (\d+)$")]
    public void УФильтраВыборов(string facet, string value, string applies, string removes, string quick, string clicks)
    {
        var row = screens.Row("filters", facet, value);
        Assert.Equal([applies, removes, quick, clicks], [row["Выборов"], row["Снятий"], row["Быстрых снятий"], row["Переходов в товар после выбора"]]);
    }

    [Then(@"^у ""([^""]*)=([^""]*)"" выборов (\d+), тупиков (\d+)$")]
    public void УФильтраТупиков(string facet, string value, string applies, string zero)
    {
        var row = screens.Row("filters", facet, value);
        Assert.Equal([applies, zero], [row["Выборов"], row["Тупиков"]]);
    }

    [Given(@"^в ([^""]+) есть фасет ""([^""]*)"", который никто не выбирал за (\d+) дней$")]
    public async Task ЕстьФасетКоторыйНиктоНеВыбирал(string category, string facet, int days)
    {
        Assert.True(days <= 30 && jobs.Categories.ContainsKey(category));
        // the store's saved settings show the facet next to the two the background chose
        var after = new JObject
        {
            ["On"] = true,
            ["FiltersViewModels"] = new JArray(
                new JObject { ["Text"] = "Color", ["IsChecked"] = true },
                new JObject { ["Text"] = "Material", ["IsChecked"] = true },
                new JObject { ["Text"] = facet, ["IsChecked"] = true }),
        }.ToString(Formatting.None);
        foreach (var body in AdminEvents.Saved("orange5", "101", null, after, null))
            Assert.Equal(HttpStatusCode.NoContent, (await ingest.PostAdminAsync(body.ToString(Formatting.None))).StatusCode);
    }

    [Then(@"^""([^""]*)"" в списке ""не используются""$")]
    public void ВСпискеНеИспользуются(string facet) =>
        Assert.Equal([facet], screens.Page.QuerySelectorAll("ul[data-list='unused'] li").Select(li => li.TextContent));

    [When(@"^Гас открывает ""Тупики"" магазина ""([^""]*)""$")]
    public async Task ГасОткрываетТупики(string store) =>
        await screens.ShowAsync<DeadEndsScreen>(await screens.Queries.DeadEndsAsync(StoreId(store), Last30));

    [Then(@"^первая строка ""([^""]*)"" с числом (\d+)$")]
    public void ПерваяСтрока(string sel, string views) =>
        Assert.Equal([sel, views], screens.Table("dead-ends").Rows.First());

    [Given(@"^магазин ""([^""]*)"" в режиме ""full"" и у сессии (\S+) есть visitor_id$")]
    public async Task УСессииЕстьVisitorId(string store, string session)
    {
        await Database.ExecAsync($"UPDATE analytics.store SET mode = 'full' WHERE store_id = {StoreId(store)}");
        await Database.ExecAsync($"UPDATE analytics.event SET visitor_id = '{IngestWorld.Id("visitor-" + session)}' WHERE session_id = '{IngestWorld.Id(session)}'");
    }

    [When(@"^Гас открывает сессию (\S+) на экране ""Посетители""$")]
    public async Task ГасОткрываетСессию(string session) =>
        await screens.ShowAsync<SessionScreen>(await screens.Queries.SessionAsync(StoreId("orange5"), Guid.Parse(IngestWorld.Id(session))));

    [Then(@"^шаги по порядку: (.+)$")]
    public void ШагиПоПорядку(string list) =>
        Assert.Equal(Quoted().Matches(list).Select(m => m.Groups[1].Value),
            screens.Page.QuerySelectorAll("ol[data-list='steps'] li span").Select(li => li.TextContent));

    [When(@"^Гас открывает ""Посетители"" магазина ""([^""]*)""$")]
    public async Task ГасОткрываетПосетителей(string store) =>
        await screens.ShowAsync<VisitorsScreen>(await screens.Queries.VisitorsAsync(StoreId(store), Last30, VisitorFilter.All));

    [Then(@"^экран сообщает, что пути не собираются, и предлагает режим ""([^""]*)""$")]
    public void ПутиНеСобираются(string mode)
    {
        var notice = screens.Page.QuerySelector("[data-notice='paths-not-collected']");
        Assert.NotNull(notice);
        Assert.Contains($"«{mode}»", notice.TextContent, StringComparison.Ordinal);
    }

    [When(@"^Гас выгружает ""Фильтры"" магазина ""([^""]*)"" в CSV$")]
    public async Task ГасВыгружаетФильтры(string store)
    {
        await screens.ShowAsync<FiltersScreen>(await screens.Queries.FiltersAsync(StoreId(store), Last30, null));
        _csv = ReportCsv.ToUtf8(screens.Shown!.Table("filters")!);
    }

    private byte[] _csv = [];

    [Then(@"^в CSV те же строки и колонки, что на экране$")]
    public void ВCsvТеЖеСтроки()
    {
        Assert.Equal(Encoding.UTF8.GetPreamble(), _csv[..3]);
        var lines = Csv(Encoding.UTF8.GetString(_csv, 3, _csv.Length - 3));
        var (headers, rows) = screens.Table("filters");
        Assert.True(rows.Count >= 2, "the screen should have rows to compare");
        Assert.Equal([headers, .. rows], lines);
    }

    [Given(@"^магазин ""([^""]*)"" установил приложение (\d+) дня назад и ни разу не сохранил настройки$")]
    public async Task УстановилИНеСохранил(string store, int days)
    {
        // installed at the scenario's clock, which then moves on: the fake clock does not go back
        var installed = AdminEvents.Installed(store, "101", AdminEvents.Shop($"https://{store}.com", "counts", $"k-{store}", null));
        Assert.Equal(HttpStatusCode.NoContent, (await ingest.PostAdminAsync(installed.ToString(Formatting.None))).StatusCode);
        ingest.Clock.Advance(TimeSpan.FromDays(days));
    }

    [When(@"^Гас открывает ""Настройка магазинов""$")]
    public async Task ГасОткрываетНастройкуМагазинов() =>
        await screens.ShowAsync<SetupScreen>(await screens.Queries.SetupAsync(ingest.Clock.GetUtcNow()));

    [Then(@"^""([^""]*)"" в списке ""застряли"" с причиной ""([^""]*)""$")]
    public void ВСпискеЗастряли(string store, string reason) =>
        Assert.Contains(reason, screens.Row("setup-stuck", $"{store}.com")["Причины"].Split("; "));

    [Given(@"^для ""([^""]*)"" за ""([^""]*)"" покупатели (\d+) раза искали ""([^""]*)"" без результатов$")]
    public async Task ИскалиБезРезультатов(string store, string day, int times, string term)
    {
        var start = new DateTimeOffset(Day(day).ToDateTime(new TimeOnly(18, 0)), TimeSpan.Zero); // 13:00 in New York, the same day
        for (var i = 0; i < times; i++)
            await EventScript.InsertAsync(EventScript.Session(StoreId(store), Guid.NewGuid(), Guid.NewGuid(), start.AddMinutes(i),
                $"search \"{term}\" (0)", jobs.Category));
        await СводкиЗа(day);
    }

    [When(@"^Гас открывает ""Поиск"" магазина ""([^""]*)""$")]
    public async Task ГасОткрываетПоиск(string store) =>
        await screens.ShowAsync<SearchScreen>(await screens.Queries.SearchAsync(StoreId(store), Last30));

    [Then(@"^""([^""]*)"" в списке ""без результатов"" с числом (\d+)$")]
    public void ВСпискеБезРезультатов(string term, string count) =>
        Assert.Equal(count, screens.Row("search-zero", term)["Без результатов"]);

    [Given(@"^магазин ""([^""]*)"" в режиме ""full"" и у сессий (.+) есть visitor_id$")]
    public async Task УСессийЕстьVisitorId(string store, string sessions)
    {
        foreach (var session in sessions.Split(", ")) await УСессииЕстьVisitorId(store, session);
    }

    [When(@"^Гас открывает ""Посетители"" магазина ""([^""]*)"" с отбором ""([^""]*)""$")]
    public async Task ГасОткрываетПосетителейСОтбором(string store, string filter) =>
        await screens.ShowAsync<VisitorsScreen>(await screens.Queries.VisitorsAsync(StoreId(store), Last30, filter switch
        {
            "закончились тупиком" => VisitorFilter.DeadEnd,
            "без перехода в товар" => VisitorFilter.NoProduct,
            _ => throw new ArgumentOutOfRangeException(nameof(filter), filter, "no such filter on the screen"),
        }));

    [Then(@"^в списке (\d+) сесси[яи], и это (\S+)$")]
    public void ВСпискеСессия(int count, string session)
    {
        var (headers, rows) = screens.Table("visitors");
        Assert.Equal(count, rows.Count);
        Assert.Equal(IngestWorld.Id(session), rows[0][headers.IndexOf("Сессия")]);
    }

    [Given(@"^наступило утро после событий ""([^""]*)""$")]
    public async Task НаступилоУтро(string store)
    {
        var latest = await Database.ScalarAsync<DateTime>($"SELECT max(received_at) FROM analytics.event WHERE store_id = {StoreId(store)}");
        ingest.Clock.SetUtcNow(new DateTimeOffset(DateOnly.FromDateTime(latest).AddDays(1).ToDateTime(new TimeOnly(6, 0)), TimeSpan.Zero));
    }

    [When(@"^Гас открывает список магазинов$")]
    public async Task ГасОткрываетСписокМагазинов() =>
        await screens.ShowAsync<StoresScreen>(await screens.Queries.StoresStatusAsync(ingest.Clock.GetUtcNow()));

    [Then(@"^""([^""]*)"" отмечен как ""([^""]*)""$")]
    public void ОтмеченКак(string store, string state) => Assert.Equal(state, screens.Row("stores", $"{store}.com")["Состояние"]);

    [When(@"^Гас открывает ""Состояние""$")]
    public async Task ГасОткрываетСостояние() =>
        await screens.ShowAsync<HealthScreen>(await screens.Queries.HealthAsync(ingest.Clock.GetUtcNow()));

    [Then(@"^""([^""]*)"" равно (\d+)$")]
    public void ПоказательРавен(string name, string value) => Assert.Equal(value, screens.Row("health-storage", name)["Значение"]);

    [Given(@"^""([^""]*)"" отметил фасет ""([^""]*)"" и сохранил, потом снял отметку и сохранил$")]
    public async Task ОтметилИСнял(string store, string facet)
    {
        string Settings(bool ticked) => new JObject
        {
            ["On"] = true,
            ["FiltersViewModels"] = new JArray(new JObject { ["Text"] = facet, ["IsChecked"] = ticked }),
        }.ToString(Formatting.None);
        foreach (var body in AdminEvents.Saved(store, "101", null, Settings(true), null)
                     .Concat(AdminEvents.Saved(store, "101", Settings(true), Settings(false), null)))
            Assert.Equal(HttpStatusCode.NoContent, (await ingest.PostAdminAsync(body.ToString(Formatting.None))).StatusCode);
    }

    [When(@"^Гас открывает ""Действия в админке"" магазина ""([^""]*)""$")]
    public async Task ГасОткрываетДействия(string store) =>
        await screens.ShowAsync<StoreSetupScreen>(await screens.Queries.StoreSetupAsync(StoreId(store)));

    [Then(@"^в истории настроек (\d+) изменени[еяй] поля ""([^""]*)""$")]
    public void ВИсторииИзменения(int count, string field)
    {
        var (headers, rows) = screens.Table("setup-history");
        Assert.Equal(count, rows.Count(r => r[headers.IndexOf("Поле")] == field));
    }

    [Then(@"^в ленте действий (\d+) раза ""([^""]*)""$")]
    public void ВЛентеДействий(int count, string name)
    {
        var (headers, rows) = screens.Table("setup-events");
        Assert.Equal(count, rows.Count(r => r[headers.IndexOf("Действие")] == name));
    }

    /// <summary>RFC 4180 as a spreadsheet reads it: quoted cells may hold commas, quotes and line breaks.</summary>
    internal static List<List<string>> Csv(string text)
    {
        var lines = new List<List<string>>();
        var line = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else cell.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { line.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
            {
                line.Add(cell.ToString());
                cell.Clear();
                lines.Add(line);
                line = [];
                i++;
            }
            else cell.Append(c);
        }
        Assert.True(line.Count == 0 && cell.Length == 0, "the CSV ends with CRLF");
        return lines;
    }

    [GeneratedRegex(@"""([^""]*)""")]
    private static partial Regex Quoted();
}
