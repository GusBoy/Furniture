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
/// admin ingest, Gus's profile of a client typed in the console, and the owner's e-mail the console reads from filters.store.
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

    /// <summary>
    /// The filter service's schema in the shared instance, as feature/dotnet10-bmad's migration 20261218090000_Initial makes it (its
    /// group roles, filters.store and its grants; the port owns and migrates it, this branch only reads it), and the one grant its
    /// deploy/filter-service/postgres/create-logins.sql gives the console: filters_contacts to analytics_admin.
    /// </summary>
    internal const string FiltersSchema = """
        DO $$ BEGIN
          IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'filters_owner')    THEN CREATE ROLE filters_owner NOLOGIN; END IF;
          IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'filters_worker')   THEN CREATE ROLE filters_worker NOLOGIN; END IF;
          IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'filters_app')      THEN CREATE ROLE filters_app NOLOGIN; END IF;
          IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'filters_contacts') THEN CREATE ROLE filters_contacts NOLOGIN; END IF;
        END $$;
        DROP SCHEMA IF EXISTS filters CASCADE;
        CREATE SCHEMA filters AUTHORIZATION filters_owner;
        CREATE TABLE filters.store (
          settings_id uuid PRIMARY KEY, store_id text UNIQUE, name text, domain text, client_id text, access_token text,
          web_dav_user text, web_dav_token text, web_dav_path text,
          dont_load_products_from_sub_cats boolean NOT NULL DEFAULT false, dont_add_cats_to_filter boolean NOT NULL DEFAULT false,
          logins text, filter_list text, user_id text, user_email text, current_status text, last_sync timestamp,
          skip_categories text, legacy_files boolean NOT NULL DEFAULT true, last_run_report text);
        ALTER TABLE filters.store OWNER TO filters_owner;
        GRANT USAGE ON SCHEMA filters TO filters_worker, filters_app, filters_contacts;
        GRANT SELECT ON filters.store TO filters_worker;
        GRANT SELECT, INSERT, DELETE ON filters.store TO filters_app;
        GRANT SELECT (store_id, name, domain, user_email) ON filters.store TO filters_contacts;
        GRANT filters_contacts TO analytics_admin;
        """;

    [Given(@"^в общей базе схема filters сервиса фильтров, где у ""([^""]*)"" e-mail ""([^""]*)"" и токен ""([^""]*)""$")]
    public async Task СхемаFilters(string store, string email, string token)
    {
        await EnsureStoreAsync(store);
        await Database.ExecAsync(FiltersSchema + $"""
            INSERT INTO filters.store (settings_id, store_id, name, domain, access_token, web_dav_token, user_email) VALUES
              (gen_random_uuid(), '{store}', 'Acme', '{store}.example', '{token}', '{token}-dav', '  {email} '),
              (gen_random_uuid(), 'blank', 'Blank', 'blank.example', 'tok-blank', NULL, '   '),
              (gen_random_uuid(), 'other', 'Other', 'other.example', 'tok-other', NULL, 'x@other.test');
            """);
    }

    [Given(@"^в общей базе ещё нет схемы filters$")]
    public static Task НетСхемыFilters() => Database.ExecAsync("DROP SCHEMA IF EXISTS filters CASCADE;");

    /// <summary>The reader the console builds itself, on its own analytics_admin login (Program.AddServices).</summary>
    private IStoreContacts ConsoleReader => console.OwnContacts;

    // ---------- When ----------

    [When(@"^Гус открывает сводку CRM за вчера$")]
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

    [When(@"^Гус открывает карточку ""([^""]*)"" в консоли со своим читателем базы фильтров$")]
    public async Task ОткрываетКарточкуСоСвоимЧитателем(string store)
    {
        console.Contacts = null; // the console's own reader, as wired in Program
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

    [Then(@"^читатель базы фильтров отдаёт для ""([^""]*)"" ровно ""([^""]*)"", а для ""([^""]*)"" и ""([^""]*)"" ничего$")]
    public async Task ЧитательОтдаёт(string store, string email, string blank, string missing)
    {
        Assert.Equal(new StoreContact(email), await ConsoleReader.ContactAsync(store, CancellationToken.None));
        Assert.Equal(StoreContact.Unknown, await ConsoleReader.ContactAsync(blank, CancellationToken.None));
        Assert.Equal(StoreContact.Unknown, await ConsoleReader.ContactAsync(missing, CancellationToken.None));
    }

    [Then(@"^на странице карточки нет ""([^""]*)""$")]
    public void НаСтраницеНет(string text) =>
        Assert.DoesNotContain(text, console.LastPage.DocumentElement.OuterHtml, StringComparison.Ordinal);

    [Then(@"^роль filters_contacts не может прочитать токены магазинов$")]
    public static async Task РольНеВидитТокены()
    {
        // the console's login, switched to the role the reader uses: e-mail yes, the store's tokens no
        await using var connection = new NpgsqlConnection(Database.As("of_console"));
        await connection.OpenAsync();
        foreach (var column in new[] { "access_token", "web_dav_token", "web_dav_user", "client_id" })
        {
            await using var command = new NpgsqlCommand($"SET ROLE filters_contacts; SELECT {column} FROM filters.store", connection);
            var e = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteScalarAsync());
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, e.SqlState);
        }
    }
}
