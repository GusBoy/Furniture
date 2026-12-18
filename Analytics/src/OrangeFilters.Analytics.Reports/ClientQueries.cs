using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Npgsql;

namespace OrangeFilters.Analytics.Reports;

/// <summary>
/// Gus's CRM over all clients (task 5.5, arch.md "CRM"): every store with its stage and health, the overview with the clients that
/// need attention, and one client's card with its whole history. Everything is computed from the events at read time; nothing is
/// typed in. Read under analytics_read like the other screens. The owner's e-mail is not here: the console reads it live from the
/// app database for the card only (<see cref="StoreContact"/>).
/// </summary>
public sealed class ClientQueries(NpgsqlDataSource dataSource)
{
    /// <summary>How far back the last shopper event is looked for; an older one reads as none (the stage is then "настроил").</summary>
    public static readonly TimeSpan EventLookback = TimeSpan.FromDays(180);

    public const int RecentActions = 30;

    /// <summary>Categories shown on a card, the biggest first; the CSV of the card's catalog has the same rows.</summary>
    public const int CatalogRows = 1000;

    private readonly ReportQueries _db = new(dataSource);

    private static readonly string ClientColumns = $"""
        {ReportQueries.StoreColumns}, {ReportQueries.SetupColumns},
        (SELECT max(e.received_at) FROM analytics.event e
         WHERE e.store_id = s.store_id AND e.received_at > @now - @lookback AND e.received_at <= @now),
        (SELECT max(h.at) FROM analytics.settings_history h WHERE h.store_id = s.store_id),
        (SELECT max(a.at) FROM analytics.admin_event a WHERE a.store_id = s.store_id),
        (SELECT max(a.at) FROM analytics.admin_event a WHERE a.store_id = s.store_id AND a.name = 'token_problem'),
        (SELECT max(a.at) FROM analytics.admin_event a WHERE a.store_id = s.store_id AND a.name = 'settings_save_failed'),
        (SELECT count(*) FROM analytics.event e WHERE e.store_id = s.store_id AND e.received_at > @now - interval '7 days' AND e.received_at <= @now),
        (SELECT count(*) FROM analytics.event e WHERE e.store_id = s.store_id AND e.received_at > @now - interval '14 days'
           AND e.received_at <= @now - interval '7 days'),
        ARRAY(SELECT t.tag FROM analytics.client_tag t WHERE t.store_id = s.store_id ORDER BY t.tag)
        """;

    public async Task<ClientsReport> ClientsAsync(DateTimeOffset now, CancellationToken ct = default) =>
        new(now, await RowsAsync(null, now, ct).ConfigureAwait(false));

    public async Task<CrmOverviewReport> OverviewAsync(DateTimeOffset now, CancellationToken ct = default)
    {
        var clients = await RowsAsync(null, now, ct).ConfigureAwait(false);
        var recent = await _db.ListAsync($"""
            SELECT a.at, s.domain, a.name, {ReportQueries.StoreColumns}
            FROM analytics.admin_event a JOIN analytics.store s ON s.store_id = a.store_id
            WHERE a.at <= @now
            ORDER BY a.at DESC, a.id DESC LIMIT {RecentActions}
            """, [("now", now)], r => new ClientAction(r.GetFieldValue<DateTimeOffset>(0), r.GetString(1), ClientCardReport.ActionName(r.GetString(2)),
                ReadStoreAt(r, 3).Zone), ct).ConfigureAwait(false);
        return new CrmOverviewReport(now, clients, recent);
    }

    /// <summary>The summary over all stores: the funnel of every client now, and the activity of the period by UTC day (<see cref="AllStoresReport"/>).</summary>
    public async Task<AllStoresReport> SummaryAsync(ReportPeriod period, DateTimeOffset now, CancellationToken ct = default)
    {
        var clients = await RowsAsync(null, now, ct).ConfigureAwait(false);
        var extras = (await _db.ListAsync($"""
            SELECT s.store_id,
              least((SELECT min(d.day) FROM analytics.daily_store d
                     WHERE d.store_id = s.store_id AND (d.list_views > 0 OR d.searches > 0 OR d.events > 0)),
                    (SELECT min(e.received_at AT TIME ZONE 'UTC')::date FROM analytics.event e
                     WHERE e.store_id = s.store_id AND e.received_at > @now - @lookback AND e.received_at <= @now)),
              (SELECT max(a.at) FROM analytics.admin_event a WHERE a.store_id = s.store_id AND a.user_hash IS NOT NULL AND a.at <= @now),
              {ProfileColumns}, c.products, c.categories, c.reported_at
            FROM analytics.store s
            LEFT JOIN analytics.client_profile p ON p.store_id = s.store_id
            LEFT JOIN analytics.catalog c ON c.store_id = s.store_id
            """, [("now", now), ("lookback", EventLookback)], r => (Id: r.GetInt32(0), First: r.IsDBNull(1) ? (DateOnly?)null : r.GetFieldValue<DateOnly>(1),
                Visit: ReportQueries.Moment(r, 2), Profile: ReadProfile(r, 3),
                Catalog: r.IsDBNull(8) ? null : new CatalogSize(r.GetInt32(8), r.GetInt32(9), r.GetFieldValue<DateTimeOffset>(10))), ct).ConfigureAwait(false))
            .ToDictionary(x => x.Id);
        var funnel = clients.Select(c => extras.TryGetValue(c.Store.Id, out var x)
            ? new FunnelRow(c, x.First, x.Visit, x.Profile, x.Catalog)
            : new FunnelRow(c, null, null, null, null)).ToList();

        (string, object?)[] window = [("from", period.From), ("to", period.To)];
        var stores = await _db.ListAsync($"""
            SELECT {ReportQueries.StoreColumns}, d.views, d.filtered, d.clicks, d.searches, d.zero_searches, d.zero_views
            FROM (SELECT store_id, sum(list_views)::bigint AS views, sum(sessions_with_filter)::bigint AS filtered,
                         sum(product_clicks)::bigint AS clicks, sum(searches)::bigint AS searches,
                         sum(zero_result_searches)::bigint AS zero_searches, sum(zero_result_views)::bigint AS zero_views
                  FROM analytics.daily_store WHERE day BETWEEN @from AND @to GROUP BY store_id) d
            JOIN analytics.store s ON s.store_id = d.store_id
            WHERE d.views + d.searches + d.clicks > 0
            ORDER BY d.views DESC, d.searches DESC, s.domain, s.store_id
            """, window, r => new AllStoreRow(ReportQueries.ReadStore(r), r.GetInt64(4), r.GetInt64(5), r.GetInt64(6), r.GetInt64(7),
                r.GetInt64(8), r.GetInt64(9)), ct).ConfigureAwait(false);
        var facets = await _db.ListAsync($"""
            SELECT min(btrim(facet)), sum(applies)::bigint, count(DISTINCT store_id)::int, sum(zero_results)::bigint
            FROM analytics.daily_facet WHERE day BETWEEN @from AND @to AND btrim(facet) <> ''
            GROUP BY lower(btrim(facet)) HAVING sum(applies) > 0
            ORDER BY 2 DESC, 3 DESC, 1 LIMIT {AllStoresReport.Top}
            """, window, r => new AllFacetRow(r.GetString(0), r.GetInt64(1), r.GetInt32(2), r.GetInt64(3)), ct).ConfigureAwait(false);
        var terms = await _db.ListAsync($"""
            SELECT min(btrim(term)), sum(zero_results)::bigint, count(DISTINCT store_id)::int
            FROM analytics.daily_search WHERE day BETWEEN @from AND @to AND zero_results > 0 AND btrim(term) <> ''
            GROUP BY lower(btrim(term))
            ORDER BY 2 DESC, 3 DESC, 1 LIMIT {AllStoresReport.Top}
            """, window, r => new AllTermRow(r.GetString(0), r.GetInt64(1), r.GetInt32(2)), ct).ConfigureAwait(false);
        var deadEnds = await _db.ListAsync($"""
            SELECT s.domain, z.sel, z.views FROM
              (SELECT store_id, sel, sum(views)::bigint AS views FROM analytics.daily_zero
               WHERE day BETWEEN @from AND @to GROUP BY store_id, sel HAVING sum(views) > 0) z
            JOIN analytics.store s ON s.store_id = z.store_id
            ORDER BY z.views DESC, s.domain, z.sel LIMIT {AllStoresReport.Top}
            """, window, r => new AllDeadEndRow(r.GetString(0), r.GetString(1), r.GetInt64(2)), ct).ConfigureAwait(false);
        var byDay = await _db.ListAsync("""
            SELECT day, sum(list_views)::bigint, sum(product_clicks)::bigint, sum(searches)::bigint
            FROM analytics.daily_store WHERE day BETWEEN @from AND @to GROUP BY day ORDER BY day
            """, window, r => new DayTotal(r.GetFieldValue<DateOnly>(0), r.GetInt64(1), r.GetInt64(2), r.GetInt64(3)), ct).ConfigureAwait(false);
        return new AllStoresReport(period, now, funnel, stores, facets, terms, deadEnds, byDay);
    }

    private const string ProfileColumns = "p.plan, p.monthly_price, p.uninstall_reason, p.updated_by, p.updated_at";

    private static ClientProfile? ReadProfile(NpgsqlDataReader r, int first) => r.IsDBNull(first + 3) ? null
        : new ClientProfile(ReportQueries.Text(r, first), r.IsDBNull(first + 1) ? null : r.GetDecimal(first + 1), ReportQueries.Text(r, first + 2),
            r.GetString(first + 3), r.GetFieldValue<DateTimeOffset>(first + 4));

    /// <summary>One client's card: its row and its admin actions oldest first (the last <see cref="ReportQueries.TopRows"/>).</summary>

    public async Task<ClientCardReport?> ClientAsync(int storeId, DateTimeOffset now, CancellationToken ct = default)
    {
        if ((await RowsAsync(storeId, now, ct).ConfigureAwait(false)).SingleOrDefault() is not { } client) return null;
        var timeline = await _db.ListAsync($"""
            SELECT a.at, a.name, left(a.user_hash, 8), a.props::text, h.changed
            FROM analytics.admin_event a
            LEFT JOIN LATERAL (SELECT h.changed FROM analytics.settings_history h
                               WHERE a.name = 'settings_saved' AND h.store_id = a.store_id AND h.at = a.at
                                 AND h.user_hash IS NOT DISTINCT FROM a.user_hash
                               ORDER BY h.id LIMIT 1) h ON true
            WHERE a.store_id = @store
            ORDER BY a.at DESC, a.id DESC LIMIT {ReportQueries.TopRows}
            """, [("store", storeId)], r => new ClientTimelineRow(r.GetFieldValue<DateTimeOffset>(0), r.GetString(1), ReportQueries.Text(r, 2),
                JsonNode.Parse(r.GetString(3)) as JsonObject ?? [], r.IsDBNull(4) ? [] : r.GetFieldValue<string[]>(4)), ct).ConfigureAwait(false);
        timeline.Reverse();
        var hash = await _db.ListAsync("SELECT store_hash FROM analytics.store WHERE store_id = @store", [("store", storeId)],
            r => r.GetString(0), ct).ConfigureAwait(false);
        var notes = await _db.ListAsync($"""
            SELECT at, author, text FROM analytics.client_note WHERE store_id = @store ORDER BY at DESC, id DESC LIMIT {ReportQueries.TopRows}
            """, [("store", storeId)], r => new ClientNote(r.GetFieldValue<DateTimeOffset>(0), r.GetString(1), r.GetString(2)), ct)
            .ConfigureAwait(false);
        var request = await _db.ListAsync("""
            SELECT mode, sample_rate, requested_by, requested_at, result FROM analytics.mode_request
            WHERE store_id = @store ORDER BY requested_at DESC, id DESC LIMIT 1
            """, [("store", storeId)], r => new ModeRequestStatus(r.GetString(0), r.IsDBNull(1) ? null : Math.Round(r.GetFloat(1), 4),
                r.GetString(2), r.GetFieldValue<DateTimeOffset>(3), ReportQueries.Text(r, 4)), ct).ConfigureAwait(false);
        var profile = await _db.ListAsync($"""
            SELECT {ProfileColumns} FROM analytics.client_profile p WHERE p.store_id = @store
            """, [("store", storeId)], r => ReadProfile(r, 0), ct).ConfigureAwait(false);
        var size = await _db.ListAsync("SELECT products, categories, reported_at FROM analytics.catalog WHERE store_id = @store", [("store", storeId)],
            r => new CatalogSize(r.GetInt32(0), r.GetInt32(1), r.GetFieldValue<DateTimeOffset>(2)), ct).ConfigureAwait(false);
        var categories = await _db.ListAsync($"""
            SELECT category_id, name, products FROM analytics.category
            WHERE store_id = @store AND products IS NOT NULL
            ORDER BY products DESC, name, category_id LIMIT {CatalogRows}
            """, [("store", storeId)], r => new CategorySize(r.GetInt32(0), r.GetString(1), r.GetInt32(2)), ct).ConfigureAwait(false);
        return new ClientCardReport(client, hash.Single(), timeline, notes, request.SingleOrDefault(),
            new ClientExtras(profile.SingleOrDefault(), size.SingleOrDefault(), categories));
    }

    private async Task<List<ClientRow>> RowsAsync(int? storeId, DateTimeOffset now, CancellationToken ct) =>
        await _db.ListAsync($"""
            SELECT {ClientColumns}
            FROM analytics.store s
            {ReportQueries.InstalledJoin}
            WHERE @store::int IS NULL OR s.store_id = @store
            ORDER BY s.domain, s.store_id
            """, [("now", now), ("lookback", EventLookback), ("store", storeId)], r =>
            {
                var store = ReportQueries.ReadStore(r);
                var facts = new ClientFacts(ReportQueries.ReadSetup(r, 4), store.Mode, ReportQueries.Moment(r, 11), ReportQueries.Moment(r, 12),
                    ReportQueries.Moment(r, 13), ReportQueries.Moment(r, 14), ReportQueries.Moment(r, 15), r.GetInt64(16), r.GetInt64(17));
                return new ClientRow(store, facts, facts.StageAt(now), facts.Health(now), r.GetFieldValue<string[]>(18));
            }, ct).ConfigureAwait(false);

    private static StoreRef ReadStoreAt(NpgsqlDataReader r, int first) =>
        new(r.GetInt32(first), r.GetString(first + 1), r.GetString(first + 2), r.GetString(first + 3));
}

public sealed record ClientRow(StoreRef Store, ClientFacts Facts, ClientStage Stage, IReadOnlyList<string> Health, IReadOnlyList<string> Tags)
{
    public string StageName => ClientFacts.StageName(Stage);

    public string HealthText => Health.Count == 0 ? "ок" : string.Join("; ", Health);
}

public sealed record ClientAction(DateTimeOffset At, string Domain, string Action, TimeZoneInfo Zone);

/// <summary>"Все клиенты": every store with its stage and health. The CSV is this table: no e-mail, no keys, no tokens.</summary>
public sealed class ClientsReport(DateTimeOffset now, IReadOnlyList<ClientRow> clients) : Report
{
    public DateTimeOffset Now { get; } = now;

    public IReadOnlyList<ClientRow> Clients { get; } = clients;

    public ReportTable ClientsTable => new("clients",
        ["Магазин", "Этап", "Здоровье", "Метки", "Событий за 7 дней", "Тренд", "Режим", "Установлен", "Последнее событие покупателя",
            "Последнее действие в админке"],
        [.. Clients.Select(c => (IReadOnlyList<string>)[c.Store.Domain, c.StageName, c.HealthText, string.Join(", ", c.Tags), Cell.Number(c.Facts.Events7), c.Facts.Trend,
            c.Store.Mode,
            Cell.Time(c.Facts.Setup.InstalledAt, c.Store.Zone), Cell.Time(c.Facts.LastShopperEvent, c.Store.Zone),
            Cell.Time(c.Facts.LastAdminAction, c.Store.Zone)])]);

    public override IReadOnlyList<ReportTable> Tables => [ClientsTable];
}

/// <summary>The CRM overview: clients by stage, the ones that need attention, and the latest admin actions over all clients.</summary>
public sealed class CrmOverviewReport(DateTimeOffset now, IReadOnlyList<ClientRow> clients, IReadOnlyList<ClientAction> recent) : Report
{
    public DateTimeOffset Now { get; } = now;

    public IReadOnlyList<ClientRow> Clients { get; } = clients;

    public IReadOnlyList<ClientAction> Recent { get; } = recent;

    public ReportTable Stages => new("crm-stages", ["Этап", "Клиентов"],
        [.. Enum.GetValues<ClientStage>().Select(stage => (IReadOnlyList<string>)[ClientFacts.StageName(stage),
            Cell.Number(Clients.Count(c => c.Stage == stage))])]);

    public ReportTable Attention => new("crm-attention", ["Магазин", "Этап", "Причины"],
        [.. Clients.Where(c => c.Health.Count > 0).Select(c => (IReadOnlyList<string>)[c.Store.Domain, c.StageName, c.HealthText])]);

    public ReportTable RecentTable => new("crm-recent", ["Время", "Магазин", "Действие"],
        [.. Recent.Select(a => (IReadOnlyList<string>)[Cell.Time(a.At, a.Zone), a.Domain, a.Action])]);

    public override IReadOnlyList<ReportTable> Tables => [Stages, Attention, RecentTable];
}

public sealed record ClientNote(DateTimeOffset At, string Author, string Text);

/// <summary>The console's latest mode request for a store (task 5.3.1); a null result means it still waits for the app.</summary>
public sealed record ModeRequestStatus(string Mode, double? SampleRate, string RequestedBy, DateTimeOffset RequestedAt, string? Result)
{
    public string Text => $"{Mode}{(SampleRate is { } s ? ", доля " + s.ToString("0.####", CultureInfo.InvariantCulture) : "")} — {State}";

    public string State => Result switch
    {
        null => "ждёт применения",
        ModeRequestResults.Applied => "применено",
        ModeRequestResults.NotInstalled => "не применено: приложение удалено",
        ModeRequestResults.NotReady => "не применено: магазин ещё не настроен",
        _ => "ошибка: приложение не смогло применить",
    };
}

public sealed record ClientTimelineRow(DateTimeOffset At, string Name, string? User, JsonObject Props, IReadOnlyList<string> Changed);

/// <summary>
/// One client's card: stage, health and its admin actions oldest first, a save with the settings fields it changed. Only the
/// fields' names and a few plain details are shown, never settings values, keys or tokens.
/// </summary>
/// <summary>What the card shows beside the events (task 5.7): Gus's profile of the client and the catalog.</summary>
public sealed record ClientExtras(ClientProfile? Profile, CatalogSize? Catalog, IReadOnlyList<CategorySize> Categories);

public sealed class ClientCardReport(ClientRow client, string storeHash, IReadOnlyList<ClientTimelineRow> timeline,
    IReadOnlyList<ClientNote>? notes = null, ModeRequestStatus? modeRequest = null, ClientExtras? extras = null) : Report
{
    /// <summary>Event props shown on the card; anything else in props stays out of it.</summary>
    private static readonly string[] ShownProps = ["reason", "ready", "mode", "sample_rate", "by"];

    public ClientRow Client { get; } = client;

    public StoreRef Store => Client.Store;

    /// <summary>The BigCommerce store hash: how the host finds the owner's contact in the app database. Not shown.</summary>
    public string StoreHash { get; } = storeHash;

    public IReadOnlyList<ClientTimelineRow> Timeline { get; } = timeline;

    /// <summary>Gus's notes on the client, newest first.</summary>
    public IReadOnlyList<ClientNote> Notes { get; } = notes ?? [];

    /// <summary>The console's latest request to change the mode, if any.</summary>
    public ModeRequestStatus? ModeRequest { get; } = modeRequest;

    public ClientExtras Extras { get; } = extras ?? new ClientExtras(null, null, []);

    public ReportTable CatalogTable => new("client-catalog", ["Категория", "Товаров"],
        [.. Extras.Categories.Select(c => (IReadOnlyList<string>)[c.Name, Cell.Number(c.Products)])]);

    public ReportTable NotesTable => new("client-notes", ["Время", "Автор", "Заметка"],
        [.. Notes.Select(n => (IReadOnlyList<string>)[Cell.Time(n.At, Store.Zone), n.Author, n.Text])]);

    public ReportTable Summary => new("client-summary", ["Показатель", "Значение"],
    [
        ["Этап", Client.StageName],
        ["Метки", Client.Tags.Count == 0 ? "—" : string.Join(", ", Client.Tags)],
        ["Здоровье", Client.HealthText],
        ["Режим", Store.Mode],
        ["Запрос режима", ModeRequest is { } m ? $"{m.Text} ({m.RequestedBy}, {Cell.Time(m.RequestedAt, Store.Zone)})" : "—"],
        ["Установлен", Cell.Time(Client.Facts.Setup.InstalledAt, Store.Zone)],
        ["Удалён", Cell.Time(Client.Facts.Setup.UninstalledAt, Store.Zone)],
        ["Сохранений настроек", Cell.Number(Client.Facts.Setup.Saves)],
        ["Событий за 7 дней", Cell.Number(Client.Facts.Events7)],
        ["Тренд к прошлой неделе", Client.Facts.Trend],
        ["Последнее событие покупателя", Cell.Time(Client.Facts.LastShopperEvent, Store.Zone)],
        ["Тариф", Extras.Profile?.Plan ?? "—"],
        ["В месяц", Extras.Profile?.PriceText ?? "—"],
        ["Причина удаления", Extras.Profile?.UninstallReason ?? "—"],
        ["Каталог", Extras.Catalog is { } c
            ? $"{c.Products} товаров в {c.Categories} категориях (на {Cell.Time(c.ReportedAt, Store.Zone)})"
            : "—"],
    ]);

    public ReportTable TimelineTable => new("client-timeline", ["Время", "Действие", "Пользователь", "Изменено", "Подробности"],
        [.. Timeline.Select(t => (IReadOnlyList<string>)[Cell.Time(t.At, Store.Zone), ActionName(t.Name), t.User ?? "—",
            string.Join(", ", t.Changed), Details(t.Props)])]);

    public override IReadOnlyList<ReportTable> Tables => [Summary, CatalogTable, NotesTable, TimelineTable];

    public static string ActionName(string name) => name switch
    {
        "app_installed" => "установка",
        "app_uninstalled" => "удаление",
        "app_opened" => "открыл приложение",
        "settings_viewed" => "открыл настройки",
        "settings_saved" => "сохранил настройки",
        "settings_save_failed" => "ошибка сохранения",
        "settings_left_unsaved" => "ушёл, не сохранив",
        "token_problem" => "проблема с токеном",
        "analytics_mode_changed" => "сменился режим аналитики",
        _ => name,
    };

    private static string Details(JsonObject props) => string.Join(", ", ShownProps
        .Where(props.ContainsKey)
        .Select(key => props[key] is JsonValue v && v.GetValueKind() is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True
            or JsonValueKind.False ? $"{key}: {v.ToJsonString().Trim('"')}" : null)
        .OfType<string>());
}
