using System.Data.Common;
using FilterAppWeb.Helper;
using Npgsql;
using OrangeFilters.Analytics.Reports;
using OrangeFilters.Analytics.Reports.Components;
using OrangeFilters.Analytics.Specs.Support;
using OrangeFilters.ConsoleApp.Clients;
using Reqnroll;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Steps;

/// <summary>
/// Steps of features/client-crm.feature for the cross-client summary (task 5.7): the funnel with days to the first shopper and the
/// risk of leaving, the period tables from the nightly daily_* tables, the catalog the feed generator reports through the real
/// admin ingest, Gus's profile of a client typed in the console, and the owner's e-mail read by the console's SQL reader.
/// </summary>
public sealed partial class CrmSteps
{
    private ReportPeriod Yesterday => ReportPeriod.Last(1, DateOnly.FromDateTime(Now.UtcDateTime).AddDays(-1));

    private static async Task ShiftBackAsync(string store, int days)
    {
        var id = await StoreIdAsync(store);
        await Database.ExecAsync($"""
            UPDATE analytics.admin_event SET at = at - interval '{days} days' WHERE store_id = {id};
            UPDATE analytics.settings_history SET at = at - interval '{days} days' WHERE store_id = {id};
            """);
    }

    private async Task DailyAsync(string store, string sql) =>
        await Database.ExecAsync(sql.Replace(":store:", (await StoreIdAsync(store)).ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace(":day:", Yesterday.From.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal));

    // ---------- Given ----------

    [Given(@"^магазин ""([^""]*)"" установлен (\d+) дней назад, и покупатели впервые пользовались фильтром через (\d+) дня$")]
    public async Task УстановленИПервыйКлик(string store, int ago, int after)
    {
        await SendAsync(AdminEvents.Installed(store, "1", Shop(store)));
        await SendAsync([.. AdminEvents.Saved(store, "1", null, Settings(on: true), Shop(store))]);
        await ShiftBackAsync(store, ago);
        await ShopperEventAsync(store, Now.AddDays(after - ago));
        await ShopperEventAsync(store, Now.AddDays(-1));
    }

    [Given(@"^магазин ""([^""]*)"" установлен и настроен (\d+) дней назад, и владелец с тех пор не заходил$")]
    public async Task УстановленИНастроенДавно(string store, int ago)
    {
        await SendAsync(AdminEvents.Installed(store, "1", Shop(store)));
        await SendAsync([.. AdminEvents.Saved(store, "1", null, Settings(on: true), Shop(store))]);
        await ShiftBackAsync(store, ago);
    }

    [Given(@"^вчера у ""([^""]*)"" (\d+) показов списка, (\d+) сессий с фильтром, (\d+) поисков, из них (\d+) без результата$")]
    public Task ВчераАктивность(string store, int views, int sessions, int searches, int zero) => DailyAsync(store, $"""
        INSERT INTO analytics.daily_store (store_id, day, list_views, sessions_with_filter, searches, zero_result_searches, events)
        VALUES (:store:, ':day:', {views}, {sessions}, {searches}, {zero}, {views + searches})
        """);

    [Given(@"^вчера у ""([^""]*)"" (\d+) показов списка$")]
    public Task ВчераПоказов(string store, int views) => DailyAsync(store, $"""
        INSERT INTO analytics.daily_store (store_id, day, list_views, events) VALUES (:store:, ':day:', {views}, {views})
        """);

    [Given(@"^вчера фильтр ""([^""]*)"" применили в ""([^""]*)"" (\d+) раз, а в ""([^""]*)"" как ""([^""]*)"" (\d+) раза$")]
    public async Task ВчераФильтр(string facet, string first, int firstApplies, string second, string written, int secondApplies)
    {
        await DailyAsync(first, $"INSERT INTO analytics.daily_facet (store_id, day, facet, value, applies) VALUES (:store:, ':day:', '{facet}', 'Red', {firstApplies})");
        await DailyAsync(second, $"INSERT INTO analytics.daily_facet (store_id, day, facet, value, applies) VALUES (:store:, ':day:', '{written}', 'red', {secondApplies})");
    }

    [Given(@"^вчера в ""([^""]*)"" запрос ""([^""]*)"" (\d+) раза ничего не нашёл$")]
    public Task ВчераПустойПоиск(string store, string term, int times) => DailyAsync(store,
        $"INSERT INTO analytics.daily_search (store_id, day, term, searches, zero_results) VALUES (:store:, ':day:', '{term}', {times}, {times})");

    [Given(@"^вчера в ""([^""]*)"" выбор ""([^""]*)"" (\d+) раза показал пустой список$")]
    public Task ВчераТупик(string store, string selection, int views) => DailyAsync(store,
        $"INSERT INTO analytics.daily_zero (store_id, day, sel, views) VALUES (:store:, ':day:', '{selection}', {views})");

    [Given(@"^в базе приложения таблица FilterAppSettingsBigCommerce, где у ""([^""]*)"" три строки: без e-mail, с пробелами и с ""([^""]*)""$")]
    public async Task ТаблицаБазыПриложения(string store, string email)
    {
        await EnsureStoreAsync(store);
        // the app database's table, in a schema of its own in the test container: unquoted names fold to lower case, like the
        // reader's portable SQL, and the reader logs in as a role that can read this one table and nothing else
        await Database.ExecAsync($"""
            DROP SCHEMA IF EXISTS app CASCADE;
            CREATE SCHEMA app;
            CREATE TABLE app.FilterAppSettingsBigCommerce (SettingsId int PRIMARY KEY, StoreId text, UserEmail text, LastSync timestamp);
            INSERT INTO app.FilterAppSettingsBigCommerce VALUES (1, '{store}', NULL, '2027-01-09'), (4, '{store}', '  ', '2027-01-08'),
              (2, '{store}', '{email}', NULL), (5, '{store}', 'stale@acme.test', NULL), (3, 'other', 'x@other.test', '2027-01-10');
            DO $$ BEGIN IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'of_app_reader') THEN
              CREATE ROLE of_app_reader LOGIN PASSWORD 'reader'; END IF; END $$;
            GRANT USAGE ON SCHEMA app TO of_app_reader;
            GRANT SELECT ON app.FilterAppSettingsBigCommerce TO of_app_reader;
            ALTER ROLE of_app_reader SET search_path = app;
            """);
        var reader = new NpgsqlConnectionStringBuilder(Database.Superuser) { Username = "of_app_reader", Password = "reader" }.ConnectionString;
        _appReader = new SqlStoreContacts(() => new NpgsqlConnection(reader));
    }

    private SqlStoreContacts? _appReader;

    // ---------- When ----------

    [When(@"^Гас открывает сводку CRM за вчера$")]
    public async Task ОткрываетСводку() => await screens.ShowAsync<AllStoresScreen>(await Clients.SummaryAsync(Yesterday, Now));

    [When(@"^генератор фида присылает каталог ""([^""]*)"": (\d+) товаров, (.+)$")]
    public Task ПрисылаетКаталог(string store, int products, string list)
    {
        var categories = list.Split(',').Select((part, i) =>
        {
            var pieces = part.Trim().Split('"', StringSplitOptions.RemoveEmptyEntries);
            return new CategoryCount { Id = CategoryId(pieces[0]), Name = pieces[0], Products = int.Parse(pieces[1].Trim(), System.Globalization.CultureInfo.InvariantCulture) };
        });
        return SendAsync(AdminEvents.CatalogReported(store, products, categories));
    }

    private static int CategoryId(string name) => name switch { "Sofas" => 21, "Chairs" => 22, "Lamps" => 23, _ => 99 };

    [When(@"^он вписывает для ""([^""]*)"" тариф ""([^""]*)"", цену ""([^""]*)"" и причину удаления ""([^""]*)""$")]
    public async Task ВписываетПрофиль(string store, string plan, string price, string reason)
    {
        await console.SubmitAsync(await CardAsync(store), new Dictionary<string, string> { ["plan"] = plan, ["price"] = price, ["reason"] = reason },
            form: "form[data-form='profile']");
        Assert.True(ConsoleWorld.IsRedirect(console.LastResponse), $"the profile answered {(int)console.LastResponse.StatusCode}");
    }

    [When(@"^Гас открывает карточку ""([^""]*)"" в консоли с читателем базы приложения$")]
    public async Task ОткрываетКарточкуСЧитателем(string store)
    {
        console.Contacts = _appReader ?? throw new InvalidOperationException("the app table is not set up");
        await SignInAsync();
        await console.GetAsync(await CardAsync(store));
    }

    // ---------- Then ----------

    [Then(@"^в воронке клиентов ""Установили"" (\d+), ""Дошли до первого клика"" (\d+), ""Работают сейчас"" (\d+), ""Удалили"" (\d+), ""Под риском ухода"" (\d+)$")]
    public void ВВоронке(string installed, string first, string live, string gone, string risk)
    {
        string Count(string stage) => screens.Row("all-funnel", stage)["Магазинов"];
        Assert.Equal([installed, first, live, gone, risk],
            [Count("Установили"), Count("Дошли до первого клика"), Count("Работают сейчас"), Count("Удалили"), Count("Под риском ухода")]);
    }

    [Then(@"^у ""([^""]*)"" в сводке дней до первого клика ""([^""]*)"" и риск ухода ""([^""]*)""$")]
    public void ДнейДоПервогоКлика(string store, string days, string risk)
    {
        var row = screens.Row("all-clients", Shown(store));
        Assert.Equal(days, row["Дней до первого клика"]);
        Assert.Equal(risk, row["Риск ухода"]);
    }

    [Then(@"^у ""([^""]*)"" в сводке риск ухода ""([^""]*)""$")]
    public void РискУхода(string store, string risk) => Assert.Equal(risk, screens.Row("all-clients", Shown(store))["Риск ухода"]);

    [Then(@"^в сводке активности первым ""([^""]*)"" с (\d+) показами списка и ""([^""]*)"" поисков без результата$")]
    public void ПервымВАктивности(string store, string views, string zero)
    {
        var (headers, rows) = screens.Table("all-stores");
        Assert.Equal(Shown(store), rows[0][0]);
        Assert.Equal(views, rows[0][headers.IndexOf("Показов списка")]);
        Assert.Equal(zero, rows[0][headers.IndexOf("Без результата")]);
    }

    [Then(@"^на графике сводки за день (\d+) показов списка$")]
    public void НаГрафике(string views) =>
        Assert.Equal(views, screens.Page.QuerySelector("figure[data-chart='views-by-day'] figcaption strong")?.TextContent);

    [Then(@"^фильтр ""([^""]*)"" в сводке: (\d+) применений в (\d+) магазинах$")]
    public void ФильтрВСводке(string facet, string applies, string stores)
    {
        var row = screens.Row("all-facets", facet);
        Assert.Equal(applies, row["Применений"]);
        Assert.Equal(stores, row["Магазинов"]);
    }

    [Then(@"^запрос ""([^""]*)"" в сводке ничего не нашёл (\d+) раза$")]
    public void ЗапросВСводке(string term, string times) => Assert.Equal(times, screens.Row("all-zero-search", term)["Поисков без результата"]);

    [Then(@"^тупик ""([^""]*)"" у ""([^""]*)"" в сводке показан (\d+) раза$")]
    public void ТупикВСводке(string selection, string store, string views) =>
        Assert.Equal(views, screens.Row("all-dead-ends", Shown(store), selection)["Показов без товаров"]);

    [Then(@"^в каталоге карточки по порядку ""([^""]*)"" (\d+), ""([^""]*)"" (\d+)$")]
    public void КаталогПоПорядку(string first, string firstCount, string second, string secondCount)
    {
        var (_, rows) = screens.Table("client-catalog");
        Assert.Equal([[first, firstCount], [second, secondCount]], rows);
    }

    [Then(@"^в ленте карточки нет отчётов о каталоге$")]
    public static async Task НетОтчётовОКаталоге() =>
        Assert.Equal(0L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.admin_event WHERE name = 'catalog_reported'"));

    [Then(@"^у ""([^""]*)"" в сводке товаров ""([^""]*)"" и категорий ""([^""]*)""$")]
    public void ТоваровИКатегорий(string store, string products, string categories)
    {
        var row = screens.Row("all-clients", Shown(store));
        Assert.Equal(products, row["Товаров"]);
        Assert.Equal(categories, row["Категорий"]);
    }

    [Then(@"^у ""([^""]*)"" в сводке тариф ""([^""]*)"", в месяц ""([^""]*)"", причина удаления ""([^""]*)""$")]
    public async Task ПрофильВСводке(string store, string plan, string price, string reason)
    {
        await ОткрываетСводку();
        var row = screens.Row("all-clients", Shown(store));
        Assert.Equal([plan, price, reason], [row["Тариф"], row["В месяц"], row["Причина удаления"]]);
    }

    [Then(@"^в журнале действий нет текста ""([^""]*)""$")]
    public static async Task ВЖурналеНетТекста(string text) =>
        Assert.Equal(0L, await Database.ScalarAsync<long>($"SELECT count(*) FROM analytics.audit_log WHERE details::text LIKE '%{text}%'"));

    [Then(@"^у ""([^""]*)"" нет тарифа и причины удаления$")]
    public static async Task НетПрофиля(string store) =>
        Assert.Equal(0L, await Database.ScalarAsync<long>(
            $"SELECT count(*) FROM analytics.client_profile p JOIN analytics.store s USING (store_id) WHERE s.store_hash = '{store}'"));

    [Then(@"^читатель базы приложения не нашёл e-mail для ""([^""]*)""$")]
    public async Task НеНашёлEmail(string store) =>
        Assert.Equal(StoreContact.Unknown, await (_appReader ?? throw new InvalidOperationException("no reader")).ContactAsync(store, CancellationToken.None));
}
