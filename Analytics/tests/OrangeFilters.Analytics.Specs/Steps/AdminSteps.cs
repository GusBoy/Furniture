using System.Net;
using System.Text.Json.Nodes;
using FilterAppWeb.Helper;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OrangeFilters.Analytics.Specs.Support;
using Reqnroll;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Steps;

/// <summary>
/// Steps of features/admin-setup.feature and of the ingest scenarios of features/consent-modes.feature. The bodies are built by
/// FilterAppWeb's own AdminEvents (linked into this project), so these scenarios check what the app really sends.
/// </summary>
[Binding]
public sealed class AdminSteps(IngestWorld world)
{
    private string _store = "orange5";
    private string _mode = "counts";
    private JObject? _settings;

    private JObject ShopOf(string store, string? domain = null, string? mode = null) =>
        AdminEvents.Shop(domain ?? $"https://{store}.com", mode ?? _mode, $"k-{store}", null);

    private async Task SendAsync(JObject body, HttpStatusCode expected = HttpStatusCode.NoContent)
    {
        var response = await world.PostAdminAsync(body.ToString(Formatting.None));
        Assert.Equal(expected, response.StatusCode);
    }

    private Task SendAsync(IEnumerable<JObject> bodies) =>
        bodies.Aggregate(Task.CompletedTask, async (previous, body) => { await previous; await SendAsync(body); });

    private static string Settings(bool materialTicked, string mode = "counts") => new JObject
    {
        ["On"] = true,
        ["AnalyticsMode"] = mode,
        ["StorefrontToken"] = "eyJ-specs-token",
        ["TokenExpires"] = 1767225600,
        ["FiltersViewModels"] = new JArray(
            new JObject { ["Text"] = "Material", ["IsChecked"] = materialTicked },
            new JObject { ["Text"] = "Color", ["IsChecked"] = true }),
        ["SortingValue"] = "featured",
    }.ToString(Formatting.None);

    // ---------- admin-setup.feature ----------

    [Given(@"^у магазина ""([^""]*)"" ещё нет settings\.json$")]
    public void ЕщёНетSettings(string store) { _store = store; _settings = null; }

    [When(@"^пользователь магазина открывает приложение$")]
    public Task ОткрываетПриложение() => SendAsync(AdminEvents.Opened(_store, "101", _settings is not null, ShopOf(_store)));

    [Given(@"^у магазина ""([^""]*)"" фасет ""Material"" отмечен$")]
    public void ФасетОтмечен(string store) { _store = store; _settings = JObject.Parse(Settings(materialTicked: true)); }

    [When(@"^пользователь снимает отметку с ""Material"" и сохраняет$")]
    public Task СнимаетОтметку() =>
        SendAsync(AdminEvents.Saved(_store, "101", _settings!.ToString(Formatting.None), Settings(materialTicked: false), ShopOf(_store)));

    [When(@"^пользователь сохраняет (\d+) групп[уы]? синонимов$")]
    public Task СохраняетСинонимы(int groups)
    {
        // the app refuses more than 200 groups (FilterSettings) and reports why; nothing is saved, so no history
        Assert.True(groups > 200);
        return SendAsync(AdminEvents.SaveFailed(_store, "101", "synonyms", ShopOf(_store)));
    }

    [When(@"^два разных пользователя магазина ""([^""]*)"" открывают приложение$")]
    public async Task ДваПользователя(string store)
    {
        _store = store;
        // BigCommerce's load callback gives the app the user's ID and e-mail; only the ID may go on
        await SendAsync(AdminEvents.Opened(store, "101", true, ShopOf(store)));
        await SendAsync(AdminEvents.Opened(store, "102", true, ShopOf(store)));
    }

    [Given(@"^пользователь изменил сортировку в форме$")]
    public void ИзменилСортировку() => _store = "orange5";

    [When(@"^он закрывает вкладку$")]
    public Task ЗакрываетВкладку() =>
        // the form's beacon goes to the app, which knows the store (the Origin of /e would be the admin, not the store)
        SendAsync(AdminEvents.LeftUnsaved(_store, "101", ShopOf(_store)));

    [When(@"^магазин ""([^""]*)"" с доменом ""([^""]*)"" устанавливает приложение$")]
    [Given(@"^магазин ""([^""]*)"" с доменом ""([^""]*)"" установил приложение$")]
    public Task УстанавливаетПриложение(string store, string domain) =>
        SendAsync(AdminEvents.Installed(store, "1", ShopOf(store, domain, "counts")));

    [When(@"^магазин ""([^""]*)"" удаляет приложение$")]
    public Task УдаляетПриложение(string store) => SendAsync(AdminEvents.Uninstalled(store));

    [When(@"^в /a приходит событие ""([^""]*)"" магазина ""([^""]*)"" без серверного ключа$")]
    public async Task БезСерверногоКлюча(string name, string store)
    {
        var body = AdminEvents.Installed(store, "101", ShopOf(store));
        body["name"] = name;
        await world.PostAdminAsync(body.ToString(Formatting.None), key: null);
    }

    [Then(@"^записано ""([^""]*)""$")]
    public async Task Записано(string name) =>
        Assert.Equal(1L, await Database.ScalarAsync<long>($"SELECT count(*) FROM analytics.admin_event WHERE name = '{name}'"));

    [Then(@"^записано ""([^""]*)"" с (\w+) = (.+)$")]
    public async Task ЗаписаноС(string name, string prop, string value)
    {
        await Записано(name);
        var props = JsonNode.Parse(await Database.ScalarAsync<string>($"SELECT props::text FROM analytics.admin_event WHERE name = '{name}'"))!;
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(value), props[prop]), $"{prop} = {props[prop]?.ToJsonString()}");
    }

    [Then(@"^в истории настроек снимок ""после"" без отметки ""([^""]*)""$")]
    public async Task СнимокПосле(string facet)
    {
        var after = JsonNode.Parse(await Database.ScalarAsync<string>("SELECT after::text FROM analytics.settings_history"))!;
        var item = after["FiltersViewModels"]!.AsArray().Single(f => (string?)f!["Text"] == facet)!;
        Assert.False((bool)item["IsChecked"]!);
    }

    [Then(@"^в снимках нет StorefrontToken и TokenExpires$")]
    public async Task ВСнимкахНетТокена()
    {
        var text = await Database.ScalarAsync<string>("SELECT string_agg(coalesce(before::text, '') || after::text, '') FROM analytics.settings_history");
        Assert.DoesNotContain("StorefrontToken", text, StringComparison.Ordinal);
        Assert.DoesNotContain("TokenExpires", text, StringComparison.Ordinal);
        Assert.DoesNotContain("eyJ-specs-token", text, StringComparison.Ordinal);
    }

    [Then(@"^истории настроек за это сохранение нет$")]
    public async Task ИсторииНет() =>
        Assert.Equal(0L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.settings_history"));

    [Then(@"^у их событий разные user_hash$")]
    public async Task РазныеUserHash()
    {
        Assert.Equal(2L, await Database.ScalarAsync<long>("SELECT count(DISTINCT user_hash) FROM analytics.admin_event WHERE name = 'app_opened'"));
        Assert.Equal(0L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.admin_event WHERE user_hash IN ('101', '102')"));
    }

    [Then(@"^ни в одной таблице analytics нет их e-mail$")]
    public async Task НетEmail()
    {
        // every row of every table of the schema, as text: no address and no "@" at all
        var found = await Database.ScalarAsync<long>("""
            SELECT count(*) FROM (
              SELECT row_to_json(t)::text AS r FROM analytics.admin_event t UNION ALL
              SELECT row_to_json(t)::text FROM analytics.settings_history t UNION ALL
              SELECT row_to_json(t)::text FROM analytics.store t UNION ALL
              SELECT row_to_json(t)::text FROM analytics.event t UNION ALL
              SELECT row_to_json(t)::text FROM analytics.audit_log t) x
            WHERE r LIKE '%@%'
            """);
        Assert.Equal(0L, found);
    }

    [Then(@"^пачка с ключом магазина ""([^""]*)"" с ""([^""]*)"" (записывается|не записывается)$")]
    public async Task ПачкаМагазина(string store, string origin, string outcome)
    {
        var response = await world.PostAsync(origin, world.Batch($"k-{store}", 1).ToJsonString());
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await world.WaitWrittenAsync();
        var written = await Database.ScalarAsync<long>(
            $"SELECT count(*) FROM analytics.event e JOIN analytics.store s USING (store_id) WHERE s.store_hash = '{store}'");
        Assert.Equal(outcome == "записывается" ? 1L : 0L, written);
    }

    [Then(@"^в analytics\.store у магазина ""([^""]*)"" отмечено удаление$")]
    public async Task ОтмеченоУдаление(string store) =>
        Assert.Equal(1L, await Database.ScalarAsync<long>(
            $"SELECT count(*) FROM analytics.store WHERE store_hash = '{store}' AND uninstalled_at IS NOT NULL"));

    [Then(@"^приём отвечает (\d+)$")]
    public void ПриёмОтвечает(int status) => Assert.Equal(status, (int)world.LastResponse.StatusCode);

    [Then(@"^событий админки нет$")]
    public async Task СобытийНет() => Assert.Equal(0L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.admin_event"));

    // ---------- consent-modes.feature (the ingest side) ----------

    [Given(@"^магазин ""([^""]*)"" в режиме ""([^""]*)""$")]
    public Task МагазинВРежиме(string store, string mode)
    {
        _store = store;
        _mode = mode;
        _settings = JObject.Parse(Settings(materialTicked: true, mode));
        return SendAsync(AdminEvents.Installed(store, "1", ShopOf(store)));
    }

    [When(@"^владелец переключает режим на ""([^""]*)""$")]
    public Task ПереключаетРежим(string mode)
    {
        _mode = mode;
        return SendAsync(AdminEvents.Saved(_store, "101", _settings!.ToString(Formatting.None), Settings(materialTicked: true, mode), ShopOf(_store)));
    }

    [Then(@"^записано событие админки ""([^""]*)"" с from ""([^""]*)"" и to ""([^""]*)""$")]
    public async Task ЗаписаноСобытиеАдминки(string name, string from, string to)
    {
        await ЗаписаноС(name, "from", $"\"{from}\"");
        await ЗаписаноС(name, "to", $"\"{to}\"");
        Assert.Equal(to, await Database.ScalarAsync<string>($"SELECT mode FROM analytics.store WHERE store_hash = '{_store}'"));
    }

    [When(@"^приходит пачка без vid и sid$")]
    public Task ПачкаБезVid() => world.PostAsync($"https://{_store}.com", world.Batch($"k-{_store}", 1).ToJsonString());

    [When(@"^приходит пачка с vid ""([^""]*)"" и sid ""([^""]*)""$")]
    public Task ПачкаСVid(string vid, string sid)
    {
        var batch = world.Batch($"k-{_store}", 1);
        batch["vid"] = IngestWorld.Id(vid);
        batch["sid"] = IngestWorld.Id(sid);
        return world.PostAsync($"https://{_store}.com", batch.ToJsonString());
    }

    [Then(@"^события записаны с пустыми visitor_id и session_id$")]
    public async Task СобытияБезId()
    {
        await world.WaitWrittenAsync();
        Assert.Equal(1L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.event"));
        Assert.Equal(1L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.event WHERE visitor_id IS NULL AND session_id IS NULL"));
    }

    [Then(@"^события записаны с visitor_id ""([^""]*)"" и session_id ""([^""]*)""$")]
    public async Task СобытияСId(string vid, string sid)
    {
        await world.WaitWrittenAsync();
        Assert.Equal(1L, await Database.ScalarAsync<long>($"""
            SELECT count(*) FROM analytics.event WHERE visitor_id = '{IngestWorld.Id(vid)}' AND session_id = '{IngestWorld.Id(sid)}'
            """));
    }
}
