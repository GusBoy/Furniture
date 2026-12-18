using System.Text;
using FilterAppWeb.Helper;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OrangeFilters.Analytics.Reports;
using OrangeFilters.Analytics.Reports.Components;
using OrangeFilters.Analytics.Specs.Support;
using Reqnroll;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Steps;

/// <summary>
/// Steps of features/client-crm.feature for Gus's CRM over all clients (task 5.5). The store owners' actions come in through the
/// real admin ingest (/a, bodies by FilterAppWeb's AdminEvents) on the ingest's clock; shoppers' events go straight into
/// analytics.event. The screens are read by ClientQueries under of_read and rendered like the console renders them.
/// </summary>
[Binding]
public sealed partial class CrmSteps(IngestWorld ingest, ScreenWorld screens, ConsoleWorld console)
{
    /// <summary>The owner e-mails of the app database (FilterAppSettingsBigCommerce.UserEmail), as the console's contact reader gives them.</summary>
    private readonly Dictionary<string, string> _contacts = new(StringComparer.Ordinal);

    private DateTimeOffset Now => ingest.Clock.GetUtcNow();

    private static string Domain(string store) => $"https://{store}.com";

    /// <summary>The domain as the analytics keeps it (the ingest drops the scheme), the first cell of a client's row.</summary>
    private static string Shown(string store) => $"{store}.com";

    private static JObject Shop(string store, string mode = "counts") => AdminEvents.Shop(Domain(store), mode, $"k-{store}", null);

    private static string Settings(bool on, bool material = true) => new JObject
    {
        ["On"] = on,
        ["AnalyticsMode"] = "counts",
        ["StorefrontToken"] = "eyJ-crm-token",
        ["FiltersViewModels"] = new JArray(
            new JObject { ["Text"] = "Material", ["IsChecked"] = material },
            new JObject { ["Text"] = "Color", ["IsChecked"] = true }),
    }.ToString(Formatting.None);

    private async Task SendAsync(params JObject[] bodies)
    {
        foreach (var body in bodies)
        {
            var response = await ingest.PostAdminAsync(body.ToString(Formatting.None));
            Assert.Equal(System.Net.HttpStatusCode.NoContent, response.StatusCode);
            ingest.Clock.Advance(TimeSpan.FromMinutes(1));
        }
    }

    private static Task<int> StoreIdAsync(string store) => Database.ScalarAsync<int>($"SELECT store_id FROM analytics.store WHERE store_hash = '{store}'");

    private static async Task ShopperEventAsync(string store, DateTimeOffset at)
    {
        var id = await StoreIdAsync(store);
        await EventScript.InsertAsync([new EventScript.Row(id, at, Guid.NewGuid(), Guid.NewGuid(), 1, "list_view", null, null, null, null, null, null, [])]);
    }

    private ClientQueries Clients => new(screens.Source);

    private async Task SignInAsync()
    {
        if (console.AuthenticatorKeys.ContainsKey("gus")) return;
        await console.CreateAdminAsync("gus");
        await console.SignInAsync("gus");
    }

    private async Task EnsureStoreAsync(string store)
    {
        if (await Database.ScalarAsync<long>($"SELECT count(*) FROM analytics.store WHERE store_hash = '{store}'") == 0)
            await SendAsync(AdminEvents.Installed(store, "1", Shop(store)));
    }

    private async Task<string> CardAsync(string store) => $"/clients/{await StoreIdAsync(store)}";

    // ---------- Given ----------

    [Given(@"^магазин ""([^""]*)"" установил приложение и ни разу не сохранял настройки$")]
    public Task УстановилНеСохранял(string store) => SendAsync(AdminEvents.Installed(store, "1", Shop(store)));

    [Given(@"^магазин ""([^""]*)"" сохранил настройки и его покупатели пользовались фильтром вчера$")]
    public async Task СохранилИПользовалисьВчера(string store)
    {
        await SendAsync(AdminEvents.Installed(store, "1", Shop(store)));
        await SendAsync([.. AdminEvents.Saved(store, "1", null, Settings(on: true), Shop(store))]);
        await ShopperEventAsync(store, Now.AddDays(-1));
    }

    [Given(@"^магазин ""([^""]*)"" удалил приложение$")]
    public Task УдалилПриложение(string store) =>
        SendAsync(AdminEvents.Installed(store, "1", Shop(store)), AdminEvents.Uninstalled(store));

    [Given(@"^у магазина ""([^""]*)"" режим ""([^""]*)"" и последнее событие покупателя было (\d+) дн[яей]* назад$")]
    public async Task ПоследнееСобытиеНазад(string store, string mode, int days)
    {
        await SendAsync(AdminEvents.Installed(store, "1", Shop(store, mode)));
        await SendAsync([.. AdminEvents.Saved(store, "1", null, Settings(on: true), Shop(store, mode))]);
        await ShopperEventAsync(store, Now.AddDays(-days));
    }

    [Given(@"^у магазина ""([^""]*)"" вчера записано ""token_problem""$")]
    public async Task ВчераTokenProblem(string store)
    {
        await SendAsync(AdminEvents.Installed(store, "1", Shop(store)), AdminEvents.TokenProblem(store, "missing_scope", Shop(store)));
        await Database.ExecAsync($"UPDATE analytics.admin_event SET at = at - interval '1 day' WHERE name = 'token_problem'");
    }

    [Given(@"^магазин ""([^""]*)"" установил приложение, открыл настройки и сохранил фасет ""([^""]*)""$")]
    public async Task УстановилОткрылСохранил(string store, string facet)
    {
        Assert.Equal("Material", facet);
        await SendAsync(AdminEvents.Installed(store, "1", Shop(store)));
        await SendAsync([.. AdminEvents.Opened(store, "1", true, Shop(store))]);
        await SendAsync([.. AdminEvents.Saved(store, "1", Settings(on: true, material: false), Settings(on: true, material: true), Shop(store))]);
    }

    [Given(@"^в базе приложения у магазина ""([^""]*)"" e-mail владельца ""([^""]*)""$")]
    public async Task EmailВБазеПриложения(string store, string email)
    {
        await SendAsync(AdminEvents.Installed(store, "1", Shop(store)));
        _contacts[store] = email;
    }

    [Given(@"^Гас вошёл в консоль$")]
    public Task ГасВошёл() => SignInAsync();

    [Given(@"^у ""([^""]*)"" метка ""([^""]*)""$")]
    public async Task УМетка(string store, string tag)
    {
        await EnsureStoreAsync(store);
        await console.SubmitAsync(await CardAsync(store), new Dictionary<string, string> { ["tag"] = tag }, form: "form[data-form='tag']");
    }

    [Given(@"^база приложения недоступна$")]
    public void БазаПриложенияНедоступна() => console.Contacts = new FailingContacts();

    // ---------- When ----------

    [When(@"^Гас открывает карточку ""([^""]*)"" в консоли$")]
    public async Task ОткрываетКарточкуВКонсоли(string store)
    {
        if (_contacts.Count > 0) console.Contacts = new FixedContacts(_contacts);
        await SignInAsync();
        await console.GetAsync(await CardAsync(store));
    }

    [When(@"^он добавляет к ""([^""]*)"" заметку ""([^""]*)"" и метку ""([^""]*)""$")]
    public async Task ДобавляетЗаметкуИМетку(string store, string note, string tag)
    {
        await EnsureStoreAsync(store);
        var card = await CardAsync(store);
        await console.SubmitAsync(card, new Dictionary<string, string> { ["text"] = note }, form: "form[data-form='note']");
        Assert.True(ConsoleWorld.IsRedirect(console.LastResponse), $"the note answered {(int)console.LastResponse.StatusCode}");
        await console.SubmitAsync(card, new Dictionary<string, string> { ["tag"] = tag }, form: "form[data-form='tag']");
        Assert.True(ConsoleWorld.IsRedirect(console.LastResponse), $"the tag answered {(int)console.LastResponse.StatusCode}");
    }

    [When(@"^он снимает у ""([^""]*)"" метку ""([^""]*)""$")]
    public async Task СнимаетМетку(string store, string tag)
    {
        await console.GetAsync(await CardAsync(store));
        var form = console.LastPage.QuerySelectorAll("form[data-form='untag']")
            .Single(f => f.QuerySelector("input[name='tag']")?.GetAttribute("value") == tag);
        var fields = form.QuerySelectorAll("input[type='hidden']").ToDictionary(i => i.GetAttribute("name")!, i => i.GetAttribute("value") ?? "");
        await console.PostAsync(form.GetAttribute("action")!, fields);
        Assert.True(ConsoleWorld.IsRedirect(console.LastResponse), $"untag answered {(int)console.LastResponse.StatusCode}");
    }

    [When(@"^Гас открывает «Все клиенты»$")]
    public async Task ОткрываетВсеКлиенты() => await screens.ShowAsync<ClientsScreen>(await Clients.ClientsAsync(Now));

    [When(@"^Гас открывает обзор CRM$")]
    public async Task ОткрываетОбзорCrm() => await screens.ShowAsync<CrmOverviewScreen>(await Clients.OverviewAsync(Now));

    [When(@"^Гас открывает карточку ""([^""]*)""$")]
    public async Task ОткрываетКарточку(string store)
    {
        var card = await Clients.ClientAsync(await StoreIdAsync(store), Now);
        await screens.ShowAsync<ClientCardScreen>(card, new Dictionary<string, object?> { ["Contact"] = new StoreContact(_contacts.GetValueOrDefault(store)) });
    }

    // ---------- Then ----------

    [Then(@"^у ""([^""]*)"" этап ""([^""]*)""$")]
    public void УЭтап(string store, string stage) => Assert.Equal(stage, screens.Row("clients", Shown(store))["Этап"]);

    [Then(@"^у ""([^""]*)"" событий покупателей за 7 дней (\d+), тренд ""([^""]*)""$")]
    public void УСобытийЗа7Дней(string store, string count, string trend)
    {
        var row = screens.Row("clients", Shown(store));
        Assert.Equal(count, row["Событий за 7 дней"]);
        Assert.Equal(trend, row["Тренд"]);
    }

    [Then(@"^у ""([^""]*)"" отметка здоровья ""([^""]*)""$")]
    public void УОтметкаЗдоровья(string store, string flag) => Assert.Contains(flag, screens.Row("clients", Shown(store))["Здоровье"], StringComparison.Ordinal);

    [Then(@"^""([^""]*)"" в списке «Требуют внимания» с причиной ""([^""]*)""$")]
    public void ТребуютВнимания(string store, string reason) =>
        Assert.Contains(reason, screens.Row("crm-attention", Shown(store))["Причины"], StringComparison.Ordinal);

    [Then(@"^в ленте по порядку (.+)$")]
    public void ВЛентеПоПорядку(string list)
    {
        var expected = list.Split(',').Select(s => s.Trim().Trim('"')).ToList();
        var (headers, rows) = screens.Table("client-timeline");
        var actions = rows.Select(r => r[headers.IndexOf("Действие")]).ToList();
        var at = 0;
        foreach (var action in actions)
            if (at < expected.Count && action == expected[at]) at++;
        Assert.True(at == expected.Count, $"timeline: {string.Join(", ", actions)}");
    }

    [Then(@"^у сохранения видно изменённое поле ""([^""]*)""$")]
    public void УСохраненияИзменённоеПоле(string field)
    {
        var (headers, rows) = screens.Table("client-timeline");
        var saved = rows.Single(r => r[headers.IndexOf("Действие")] == "сохранил настройки");
        Assert.Contains(field, saved[headers.IndexOf("Изменено")], StringComparison.Ordinal);
    }

    [Then(@"^в карточке нет токенов$")]
    public void ВКарточкеНетТокенов()
    {
        var html = screens.Page.DocumentElement.OuterHtml;
        Assert.DoesNotContain("eyJ-crm-token", html, StringComparison.Ordinal);
        Assert.DoesNotContain("k-acme", html, StringComparison.Ordinal);
    }

    [Then(@"^в карточке виден ""([^""]*)""$")]
    public void ВКарточкеВиден(string text) => Assert.Contains(text, screens.Page.Body!.TextContent, StringComparison.Ordinal);

    [Then(@"^страница карточки открыта и на ней ""([^""]*)""$")]
    public void СтраницаКарточкиОткрыта(string text)
    {
        Assert.Equal(System.Net.HttpStatusCode.OK, console.LastResponse.StatusCode);
        Assert.NotNull(console.LastPage.QuerySelector("table[data-report='client-timeline']"));
        Assert.Contains(text, console.LastPage.Body!.TextContent, StringComparison.Ordinal);
    }

    [Then(@"^заметка и метка видны в карточке ""([^""]*)""$")]
    public async Task ЗаметкаИМеткаВидны(string store)
    {
        await console.GetAsync(await CardAsync(store));
        var notes = console.LastPage.QuerySelector("table[data-report='client-notes']");
        Assert.NotNull(notes);
        Assert.Contains("Позвонить про каталог", notes.TextContent, StringComparison.Ordinal);
        Assert.Contains("gus", notes.TextContent, StringComparison.Ordinal);
        var summary = console.LastPage.QuerySelector("table[data-report='client-summary']")!;
        Assert.Contains("нужна помощь", summary.TextContent, StringComparison.Ordinal);
    }

    [Then(@"^в журнале действий есть ""([^""]*)"" и ""([^""]*)""$")]
    public static async Task ВЖурналеЕсть(string first, string second)
    {
        foreach (var action in new[] { first, second })
            Assert.Equal(1L, await Database.ScalarAsync<long>($"SELECT count(*) FROM analytics.audit_log WHERE action = '{action}' AND actor = 'gus'"));
        Assert.Equal(0L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.audit_log WHERE details::text LIKE '%Позвонить%'"));
    }

    [Then(@"^в журнале действий есть ""([^""]*)""$")]
    public static async Task ВЖурналеЕстьОдно(string action) =>
        Assert.Equal(1L, await Database.ScalarAsync<long>($"SELECT count(*) FROM analytics.audit_log WHERE action = '{action}' AND actor = 'gus'"));

    [Then(@"^у ""([^""]*)"" в «Все клиенты» метки ""([^""]*)""$")]
    public async Task УМеткиВоВсехКлиентах(string store, string tags)
    {
        await screens.ShowAsync<ClientsScreen>(await Clients.ClientsAsync(Now));
        Assert.Equal(tags, screens.Row("clients", Shown(store))["Метки"]);
    }

    [Then(@"^в аналитической базе нет ""([^""]*)""$")]
    public static async Task ВАналитическойБазеНет(string text)
    {
        var tables = await Database.ColumnAsync("SELECT tablename FROM pg_tables WHERE schemaname = 'analytics'");
        foreach (var table in tables)
            Assert.Equal(0L, await Database.ScalarAsync<long>($"SELECT count(*) FROM analytics.\"{table}\" t WHERE t::text LIKE '%{text}%'"));
    }

    [Then(@"^в выгрузке CSV «Все клиенты» нет ""([^""]*)""$")]
    public async Task ВВыгрузкеНет(string text)
    {
        var table = (await Clients.ClientsAsync(Now)).ClientsTable;
        Assert.DoesNotContain(text, Encoding.UTF8.GetString(ReportCsv.ToUtf8(table)), StringComparison.Ordinal);
    }

    // ---------- Mode change from the console (task 5.3.1) ----------

    [Given(@"^Гас вошёл в консоль заново$")]
    public async Task ГасВошёлЗаново()
    {
        if (!console.AuthenticatorKeys.ContainsKey("gus")) await console.CreateAdminAsync("gus");
        await console.SignInAsync("gus");
    }

    [Given(@"^с его входа прошло (\d+) минут$")]
    public void СВходаПрошло(int minutes) => console.Clock.Advance(TimeSpan.FromMinutes(minutes));

    [Given(@"^у ""([^""]*)"" есть неприменённый запрос режима ""([^""]*)""$")]
    public async Task ЕстьНеприменённыйЗапрос(string store, string mode)
    {
        await ГасВошёлЗаново();
        await ПроситРежим(store, mode, null);
        Assert.True(ConsoleWorld.IsRedirect(console.LastResponse));
    }

    [When(@"^он просит для ""([^""]*)"" режим ""([^""]*)"" с долей выборки ([\d.]+)$")]
    public Task ПроситРежимСДолей(string store, string mode, string sample) => ПроситРежим(store, mode, sample);

    [When(@"^Гас просит для ""([^""]*)"" режим ""([^""]*)""$")]
    [When(@"^он просит для ""([^""]*)"" режим ""([^""]*)""$")]
    public Task ПроситРежимБезДоли(string store, string mode) => ПроситРежим(store, mode, null);

    private async Task ПроситРежим(string store, string mode, string? sample)
    {
        await EnsureStoreAsync(store);
        var fields = new Dictionary<string, string> { ["mode"] = mode };
        if (sample is not null) fields["sample"] = sample;
        await console.SubmitAsync(await CardAsync(store), fields, form: "form[data-form='mode']");
    }

    /// <summary>
    /// What FilterApp.Web's worker does (FilterApp.Tests checks the use case against fakes): it reads the waiting requests under a
    /// login in analytics_modes, applies each to the store's settings and tags, reports analytics_mode_changed by "console" with
    /// the new mode in "shop" through the real admin ingest, and marks the request.
    /// </summary>
    [When(@"^приложение применяет запросы режима$")]
    public async Task ПриложениеПрименяет()
    {
        await using var source = Npgsql.NpgsqlDataSource.Create(Database.As("of_modes"));
        var inbox = new ModeRequestInbox(source);
        foreach (var request in await inbox.PendingAsync(10))
        {
            var from = await Database.ScalarAsync<string>($"SELECT mode FROM analytics.store WHERE store_hash = '{request.StoreHash}'");
            await SendAsync(AdminEvents.ModeChanged(request.StoreHash, from, request.Mode, "console",
                AdminEvents.Shop(Domain(request.StoreHash), request.Mode, $"k-{request.StoreHash}", request.SampleRate)));
            Assert.True(await inbox.MarkAsync(request.Id, ModeRequestResults.Applied, Now));
            Assert.False(await inbox.MarkAsync(request.Id, ModeRequestResults.Failed, Now), "a request is marked once");
        }
    }

    [Then(@"^в карточке ""([^""]*)"" видно «([^»]*)»$")]
    public async Task ВКарточкеВидно(string store, string text)
    {
        await console.GetAsync(await CardAsync(store));
        Assert.Equal(System.Net.HttpStatusCode.OK, console.LastResponse.StatusCode);
        var row = console.LastPage.QuerySelectorAll("table[data-report='client-summary'] tr")
            .Single(tr => tr.QuerySelector("th, td")?.TextContent.Trim() == "Запрос режима");
        Assert.Contains(text, row.TextContent, StringComparison.Ordinal);
    }

    [Then(@"^у ""([^""]*)"" режим ""([^""]*)"" и доля выборки ([\d.]+)$")]
    public static async Task РежимИДоля(string store, string mode, string sample)
    {
        Assert.Equal(mode, await Database.ScalarAsync<string>($"SELECT mode FROM analytics.store WHERE store_hash = '{store}'"));
        Assert.Equal(double.Parse(sample, System.Globalization.CultureInfo.InvariantCulture),
            await Database.ScalarAsync<double>($"SELECT round(sample_rate::numeric, 4)::float8 FROM analytics.store WHERE store_hash = '{store}'"));
        Assert.Equal(0L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.mode_request WHERE applied_at IS NULL"));
        Assert.Equal(1L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.audit_log WHERE action = 'mode_requested' AND actor = 'gus'"));
        Assert.Equal(0L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.admin_event WHERE name = 'analytics_mode_changed' AND user_hash IS NOT NULL"));
    }

    [Then(@"^у ""([^""]*)"" один неприменённый запрос, и это ""([^""]*)""$")]
    public static async Task ОдинНеприменённый(string store, string mode)
    {
        var waiting = await Database.ColumnAsync(
            $"SELECT r.mode FROM analytics.mode_request r JOIN analytics.store s USING (store_id) WHERE s.store_hash = '{store}' AND r.applied_at IS NULL");
        Assert.Equal([mode], waiting);
        Assert.Equal(1L, await Database.ScalarAsync<long>(
            "SELECT count(*) FROM analytics.audit_log WHERE action = 'mode_requested' AND (details->>'replaced')::boolean"));
    }

    [Then(@"^запроса режима нет, и консоль просит войти заново$")]
    public async Task ЗапросаНет()
    {
        Assert.Equal(0L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.mode_request"));
        Assert.True(ConsoleWorld.IsRedirect(console.LastResponse));
        Assert.Contains("reason=fresh", console.LastResponse.Headers.Location!.OriginalString, StringComparison.Ordinal);
    }

    private sealed class FixedContacts(Dictionary<string, string> emails) : OrangeFilters.ConsoleApp.Clients.IStoreContacts
    {
        public Task<StoreContact> ContactAsync(string storeHash, CancellationToken ct) => Task.FromResult(new StoreContact(emails.GetValueOrDefault(storeHash)));
    }

    private sealed class FailingContacts : OrangeFilters.ConsoleApp.Clients.IStoreContacts
    {
        public Task<StoreContact> ContactAsync(string storeHash, CancellationToken ct) => throw new TimeoutException("app database is down");
    }
}
