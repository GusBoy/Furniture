using System.Text.Json;
using System.Text.Json.Nodes;
using Npgsql;
using NpgsqlTypes;

namespace OrangeFilters.Analytics.Reports;

/// <summary>
/// The panel's reads (design, decisions 9 and 25). Screens over a period read the nightly rollups; "Тупики" (leaves), "Посетители"
/// and a session read the raw events, a repeated event (page_view_id, seq) counted once (decision 11). The host gives a data source
/// whose login is a member of analytics_read, so these queries cannot change anything. A method answers null for an unknown store.
/// Which stores a user may see is the host's business (the console: all; the store's tab: its own, task 5.4).
/// </summary>
public sealed class ReportQueries(NpgsqlDataSource dataSource)
{
    public const int TopRows = 200;

    // a store's time zone as PostgreSQL knows it; an unknown one reads as UTC, as in the nightly job
    internal const string StoreColumns = """
        s.store_id, s.domain, s.mode,
        CASE WHEN EXISTS (SELECT 1 FROM pg_timezone_names n WHERE n.name = s.time_zone) THEN s.time_zone ELSE 'UTC' END
        """;

    private readonly NpgsqlDataSource _db = dataSource ?? throw new ArgumentNullException(nameof(dataSource));

    public async Task<IReadOnlyList<StoreRef>> StoresAsync(CancellationToken ct = default) =>
        await ListAsync($"SELECT {StoreColumns} FROM analytics.store s ORDER BY s.domain, s.store_id", [], ReadStore, ct).ConfigureAwait(false);

    public async Task<StoreRef?> StoreAsync(int storeId, CancellationToken ct = default) =>
        (await ListAsync($"SELECT {StoreColumns} FROM analytics.store s WHERE s.store_id = @store", [("store", storeId)], ReadStore, ct)
            .ConfigureAwait(false)).SingleOrDefault();

    /// <summary>
    /// The store of a BigCommerce store hash, for the owner's tab (task 5.4): the app knows its store only by the hash of its
    /// session. Null when the analytics has no such store.
    /// </summary>
    public async Task<int?> StoreIdByHashAsync(string storeHash, CancellationToken ct = default) =>
        string.IsNullOrEmpty(storeHash)
            ? null
            : (await ListAsync("SELECT store_id FROM analytics.store WHERE store_hash = @hash", [("hash", storeHash)], r => (int?)r.GetInt32(0), ct)
                .ConfigureAwait(false)).SingleOrDefault();

    public async Task<OverviewReport?> OverviewAsync(int storeId, ReportPeriod period, CancellationToken ct = default)
    {
        if (await StoreAsync(storeId, ct).ConfigureAwait(false) is not { } store) return null;
        var days = await ListAsync("""
            SELECT day, list_views, sessions_with_filter, zero_result_views, leaves_without_click, product_clicks, searches, zero_result_searches
            FROM analytics.daily_store WHERE store_id = @store AND day BETWEEN @from AND @to ORDER BY day
            """, Window(storeId, period), r => new OverviewDay(r.GetFieldValue<DateOnly>(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3),
                r.GetInt32(4), r.GetInt32(5), r.GetInt32(6), r.GetInt32(7)), ct).ConfigureAwait(false);
        return new OverviewReport(store, period, days);
    }

    /// <param name="categoryId">One category, or null for all.</param>
    public async Task<FiltersReport?> FiltersAsync(int storeId, ReportPeriod period, int? categoryId, CancellationToken ct = default)
    {
        if (await StoreAsync(storeId, ct).ConfigureAwait(false) is not { } store) return null;
        var names = await CategoryNamesAsync(storeId, ct).ConfigureAwait(false);
        var p = Window(storeId, period);
        p.Add(("category", new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Integer, Value = (object?)categoryId ?? DBNull.Value }));
        var rows = await ListAsync("""
            SELECT facet, value, sum(applies)::int, sum(removes)::int, sum(quick_removes)::int, sum(zero_results)::int, sum(clicks_after)::int
            FROM analytics.daily_facet
            WHERE store_id = @store AND day BETWEEN @from AND @to AND (@category IS NULL OR category_id = @category)
            GROUP BY facet, value ORDER BY sum(applies) DESC, facet, value
            """, p, r => new FacetRow(r.GetString(0), r.GetString(1), r.GetInt32(2), r.GetInt32(3), r.GetInt32(4), r.GetInt32(5), r.GetInt32(6)),
            ct).ConfigureAwait(false);
        var categories = await ListAsync("""
            SELECT DISTINCT category_id FROM analytics.daily_facet
            WHERE store_id = @store AND day BETWEEN @from AND @to AND category_id <> 0 ORDER BY category_id
            """, Window(storeId, period), r => r.GetInt32(0), ct).ConfigureAwait(false);
        var settings = await ScalarAsync<string>("""
            SELECT after::text FROM analytics.settings_history WHERE store_id = @store ORDER BY at DESC, id DESC LIMIT 1
            """, [("store", storeId)], ct).ConfigureAwait(false);
        var unused = UnusedFacets.Of(settings is null ? null : JsonNode.Parse(settings) as JsonObject,
            rows.Where(r => r.Applies > 0).Select(r => r.Facet));
        return new FiltersReport(store, period, categoryId is { } c ? Category(c, names) : null, [.. categories.Select(c => Category(c, names))],
            rows, unused);
    }

    public async Task<DeadEndsReport?> DeadEndsAsync(int storeId, ReportPeriod period, CancellationToken ct = default)
    {
        if (await StoreAsync(storeId, ct).ConfigureAwait(false) is not { } store) return null;
        var zero = await ListAsync($"""
            SELECT sel, sum(views)::int FROM analytics.daily_zero WHERE store_id = @store AND day BETWEEN @from AND @to
            GROUP BY sel ORDER BY sum(views) DESC, sel LIMIT {TopRows}
            """, Window(storeId, period), r => new SelectionCount(r.GetString(0), r.GetInt32(1)), ct).ConfigureAwait(false);
        var leaves = await ListAsync($"""
            WITH ev AS ({Events(store, "name = 'list_leave'")})
            SELECT props ->> 'sel', count(*)::int FROM ev
            WHERE coalesce(props ->> 'sel', '') <> '' AND (props ->> 'clicked') IS DISTINCT FROM 'true'
            GROUP BY 1 ORDER BY 2 DESC, 1 LIMIT {TopRows}
            """, Window(storeId, period, store), r => new SelectionCount(r.GetString(0), r.GetInt32(1)), ct).ConfigureAwait(false);
        return new DeadEndsReport(store, period, zero, leaves);
    }

    public async Task<SearchReport?> SearchAsync(int storeId, ReportPeriod period, CancellationToken ct = default)
    {
        if (await StoreAsync(storeId, ct).ConfigureAwait(false) is not { } store) return null;
        var rows = await ListAsync($"""
            SELECT term, sum(searches)::int, sum(zero_results)::int, sum(corrected)::int
            FROM analytics.daily_search WHERE store_id = @store AND day BETWEEN @from AND @to
            GROUP BY term ORDER BY sum(searches) DESC, term LIMIT {TopRows}
            """, Window(storeId, period), r => new SearchRow(r.GetString(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3)), ct).ConfigureAwait(false);
        return new SearchReport(store, period, rows);
    }

    public async Task<VisitorsReport?> VisitorsAsync(int storeId, ReportPeriod period, VisitorFilter filter, CancellationToken ct = default)
    {
        if (await StoreAsync(storeId, ct).ConfigureAwait(false) is not { } store) return null;
        var having = filter switch
        {
            VisitorFilter.DeadEnd => "HAVING bool_or(name = 'zero_results') AND NOT bool_or(name IN ('product_click', 'suggest_pick'))",
            VisitorFilter.NoProduct => "HAVING NOT bool_or(name IN ('product_click', 'suggest_pick'))",
            _ => "",
        };
        var sessions = await ListAsync($"""
            WITH ev AS ({Events(store, "visitor_id IS NOT NULL AND session_id IS NOT NULL")})
            SELECT session_id, min(received_at), min(device), count(*)::int,
                   bool_or(name IN ('product_click', 'suggest_pick')),
                   bool_or(name = 'zero_results') AND NOT bool_or(name IN ('product_click', 'suggest_pick'))
            FROM ev GROUP BY session_id {having} ORDER BY min(received_at) DESC LIMIT {TopRows}
            """, Window(storeId, period, store), r => new SessionRow(r.GetGuid(0), r.GetFieldValue<DateTimeOffset>(1), r.GetInt16(2), r.GetInt32(3),
                r.GetBoolean(4), r.GetBoolean(5)), ct).ConfigureAwait(false);
        return new VisitorsReport(store, period, filter, sessions);
    }

    /// <summary>A session with a visitor ID, step by step; null if the store has no such session.</summary>
    public async Task<SessionReport?> SessionAsync(int storeId, Guid sessionId, CancellationToken ct = default)
    {
        if (await StoreAsync(storeId, ct).ConfigureAwait(false) is not { } store) return null;
        var events = await ListAsync("""
            SELECT DISTINCT ON (page_view_id, seq) received_at, page_view_id, seq, name, category_id, facet, value, after_count, product_id,
                   props::text
            FROM analytics.event
            WHERE store_id = @store AND session_id = @session AND visitor_id IS NOT NULL
            ORDER BY page_view_id, seq, received_at
            """, [("store", storeId), ("session", sessionId)], r => (At: r.GetFieldValue<DateTimeOffset>(0), PageView: r.GetGuid(1), Seq: r.GetInt32(2),
                Event: new PathEvent(r.GetString(3), Int(r, 4), Text(r, 5), Text(r, 6), Int(r, 7), Int(r, 8),
                    JsonNode.Parse(r.GetString(9)) as JsonObject ?? [])), ct).ConfigureAwait(false);
        if (events.Count == 0) return null;
        var names = await CategoryNamesAsync(storeId, ct).ConfigureAwait(false);
        var pageStart = events.GroupBy(e => e.PageView).ToDictionary(g => g.Key, g => g.Min(e => e.At));
        var steps = events.OrderBy(e => pageStart[e.PageView]).ThenBy(e => e.PageView).ThenBy(e => e.Seq)
            .Select(e => (e.At, Text: SessionPath.Step(e.Event, id => names.GetValueOrDefault(id))))
            .Where(s => s.Text is not null).Select(s => new SessionStep(s.At, s.Text!)).ToList();
        return new SessionReport(store, sessionId, steps);
    }

    public async Task<SetupReport> SetupAsync(DateTimeOffset now, CancellationToken ct = default)
    {
        var rows = await ListAsync($"""
            SELECT {StoreColumns}, {SetupColumns}
            FROM analytics.store s
            {InstalledJoin}
            ORDER BY s.domain, s.store_id
            """, [], r =>
            {
                var facts = ReadSetup(r, 4);
                return new StoreSetupRow(ReadStore(r), facts, StuckReasons.Of(facts, now));
            }, ct).ConfigureAwait(false);
        return new SetupReport(now, rows);
    }

    /// <summary>One store's admin actions and its settings changes field by field ("before/after"), newest first.</summary>
    public async Task<StoreSetupReport?> StoreSetupAsync(int storeId, CancellationToken ct = default)
    {
        if (await StoreAsync(storeId, ct).ConfigureAwait(false) is not { } store) return null;
        var events = await ListAsync($"""
            SELECT at, name, left(user_hash, 8), props::text FROM analytics.admin_event WHERE store_id = @store
            ORDER BY at DESC, id DESC LIMIT {TopRows}
            """, [("store", storeId)], r => new AdminEventRow(r.GetFieldValue<DateTimeOffset>(0), r.GetString(1), Text(r, 2),
                JsonNode.Parse(r.GetString(3)) as JsonObject ?? []), ct).ConfigureAwait(false);
        var history = await ListAsync($"""
            SELECT at, before::text, after::text, changed FROM analytics.settings_history WHERE store_id = @store
            ORDER BY at DESC, id DESC LIMIT {TopRows}
            """, [("store", storeId)], r => (At: r.GetFieldValue<DateTimeOffset>(0), Before: Text(r, 1), After: r.GetString(2),
                Changed: r.GetFieldValue<string[]>(3)), ct).ConfigureAwait(false);
        var changes = history.SelectMany(h =>
        {
            var before = h.Before is null ? null : JsonNode.Parse(h.Before) as JsonObject;
            var after = JsonNode.Parse(h.After) as JsonObject;
            return h.Changed.Select(f => new SettingsChange(h.At, f, Short(before?[f]), Short(after?[f])));
        }).ToList();
        return new StoreSetupReport(store, events, changes);
    }

    public async Task<StoresReport> StoresStatusAsync(DateTimeOffset now, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var rows = await ListAsync($"""
            SELECT {StoreColumns},
                   (SELECT count(*)::int FROM analytics.event e WHERE e.store_id = s.store_id AND e.received_at > @now - interval '1 day'
                      AND e.received_at <= @now),
                   last.received_at, last.client_version,
                   coalesce(d.views, 0), coalesce(d.zero, 0)
            FROM analytics.store s
            LEFT JOIN LATERAL (SELECT e.received_at, e.client_version FROM analytics.event e
                               WHERE e.store_id = s.store_id AND e.received_at > @now - interval '90 days' AND e.received_at <= @now
                               ORDER BY e.received_at DESC LIMIT 1) last ON true
            LEFT JOIN LATERAL (SELECT sum(list_views)::int AS views, sum(zero_result_views)::int AS zero FROM analytics.daily_store ds
                               WHERE ds.store_id = s.store_id AND ds.day > @today - 30) d ON true
            ORDER BY s.domain, s.store_id
            """, [("now", now), ("today", today)], r =>
            {
                var store = ReadStore(r);
                DateTimeOffset? last = r.IsDBNull(5) ? null : r.GetFieldValue<DateTimeOffset>(5);
                var silent = store.Mode != "off" && (last is null || now - last > TimeSpan.FromDays(1));
                return new StoreStatusRow(store, r.GetInt32(4), last, Text(r, 6), r.GetInt32(7), r.GetInt32(8), silent);
            }, ct).ConfigureAwait(false);
        return new StoresReport(now, rows);
    }

    public async Task<HealthReport> HealthAsync(DateTimeOffset now, CancellationToken ct = default)
    {
        var runs = await ListAsync("""
            SELECT job, started_at, finished_at, ok, details FROM analytics.job_run ORDER BY started_at DESC, id DESC LIMIT 20
            """, [], r => new JobRunRow(r.GetString(0), r.GetFieldValue<DateTimeOffset>(1), r.IsDBNull(2) ? null : r.GetFieldValue<DateTimeOffset>(2),
                r.IsDBNull(3) ? null : r.GetBoolean(3), Text(r, 4)), ct).ConfigureAwait(false);
        var partitions = await ScalarAsync<long>("""
            SELECT count(*) FROM pg_inherits i JOIN pg_class c ON c.oid = i.inhrelid JOIN pg_class t ON t.oid = i.inhparent
            JOIN pg_namespace n ON n.oid = t.relnamespace
            WHERE n.nspname = 'analytics' AND t.relname = 'event' AND c.relname <> 'event_default'
            """, [], ct).ConfigureAwait(false);
        var outside = await ScalarAsync<long>("SELECT count(*) FROM analytics.event_default", [], ct).ConfigureAwait(false);
        var lastHour = await ScalarAsync<long>("""
            SELECT count(*) FROM analytics.event WHERE received_at > @now - interval '1 hour' AND received_at <= @now
            """, [("now", now)], ct).ConfigureAwait(false);
        var stores = await ScalarAsync<long>("SELECT count(*) FROM analytics.store", [], ct).ConfigureAwait(false);
        return new HealthReport(now, runs, (int)partitions, outside, lastHour, (int)stores);
    }

    // ---------- helpers ----------

    /// <summary>The seven columns of a store's <see cref="StoreSetupFacts"/> (read by <see cref="ReadSetup"/>); needs <see cref="InstalledJoin"/>.</summary>
    internal const string SetupColumns = """
        coalesce(ins.at, s.created_at), s.uninstalled_at,
        EXISTS (SELECT 1 FROM analytics.admin_event a WHERE a.store_id = s.store_id AND a.name = 'app_opened'),
        (SELECT count(*)::int FROM analytics.settings_history h WHERE h.store_id = s.store_id),
        (SELECT h.after -> 'On' = 'true'::jsonb FROM analytics.settings_history h WHERE h.store_id = s.store_id
         ORDER BY h.at DESC, h.id DESC LIMIT 1),
        coalesce((SELECT a.name = 'settings_save_failed' FROM analytics.admin_event a
                  WHERE a.store_id = s.store_id AND a.name IN ('settings_saved', 'settings_save_failed')
                  ORDER BY a.at DESC, a.id DESC LIMIT 1), false),
        (SELECT min(v.at) FROM analytics.admin_event v
         WHERE v.store_id = s.store_id AND v.name = 'settings_viewed' AND v.props ->> 'ready' = 'false'
           AND NOT EXISTS (SELECT 1 FROM analytics.admin_event w WHERE w.store_id = v.store_id AND w.at > v.at
                           AND (w.name = 'settings_saved' OR (w.name = 'settings_viewed' AND w.props ->> 'ready' = 'true'))))
        """;

    internal const string InstalledJoin = """
        LEFT JOIN LATERAL (SELECT max(a.at) AS at FROM analytics.admin_event a WHERE a.store_id = s.store_id AND a.name = 'app_installed') ins ON true
        """;

    internal static StoreSetupFacts ReadSetup(NpgsqlDataReader r, int first) =>
        new(r.GetFieldValue<DateTimeOffset>(first), Moment(r, first + 1), r.GetBoolean(first + 2), r.GetInt32(first + 3),
            r.IsDBNull(first + 4) ? null : r.GetBoolean(first + 4), r.GetBoolean(first + 5), Moment(r, first + 6));

    internal static DateTimeOffset? Moment(NpgsqlDataReader r, int i) => r.IsDBNull(i) ? null : r.GetFieldValue<DateTimeOffset>(i);

    /// <summary>
    /// The store's raw events of the period, a repeated (page_view_id, seq) once at its first arrival. The day is the store's; the
    /// received_at bounds (a day wider on each side) let PostgreSQL skip the other month partitions.
    /// </summary>
    private static string Events(StoreRef store, string where) => $"""
        SELECT * FROM (
          SELECT DISTINCT ON (page_view_id, seq) session_id, received_at, device, name, props
          FROM analytics.event
          WHERE store_id = @store AND received_at >= @lo AND received_at < @hi AND {where}
          ORDER BY page_view_id, seq, received_at) d
        WHERE (received_at AT TIME ZONE @tz)::date BETWEEN @from AND @to
        """;

    private static List<(string, object?)> Window(int storeId, ReportPeriod period, StoreRef? store = null)
    {
        var p = new List<(string, object?)> { ("store", storeId), ("from", period.From), ("to", period.To) };
        if (store is not null)
        {
            p.Add(("tz", store.TimeZone));
            p.Add(("lo", new DateTimeOffset(period.From.AddDays(-1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)));
            p.Add(("hi", new DateTimeOffset(period.To.AddDays(2).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)));
        }
        return p;
    }

    private async Task<Dictionary<int, string>> CategoryNamesAsync(int storeId, CancellationToken ct) =>
        (await ListAsync("SELECT category_id, name FROM analytics.category WHERE store_id = @store", [("store", storeId)],
            r => (Id: r.GetInt32(0), Name: r.GetString(1)), ct).ConfigureAwait(false)).ToDictionary(c => c.Id, c => c.Name);

    private static CategoryRef Category(int id, Dictionary<int, string> names) => new(id, names.GetValueOrDefault(id) ?? $"Категория #{id}");

    internal static StoreRef ReadStore(NpgsqlDataReader r) => new(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3));

    private static int? Int(NpgsqlDataReader r, int i) => r.IsDBNull(i) ? null : r.GetInt32(i);

    internal static string? Text(NpgsqlDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);

    /// <summary>A settings value for the history table: text as it is, anything else as JSON, cut to 120 characters.</summary>
    private static string Short(JsonNode? node)
    {
        var text = node switch
        {
            null => "—",
            JsonValue v when v.GetValueKind() == JsonValueKind.String => (string)v!,
            _ => node.ToJsonString(),
        };
        return text.Length <= 120 ? text : string.Concat(text.AsSpan(0, 119), "…");
    }

    internal async Task<List<T>> ListAsync<T>(string sql, IEnumerable<(string Name, object? Value)> parameters, Func<NpgsqlDataReader, T> read,
        CancellationToken ct)
    {
        await using var cmd = Command(sql, parameters);
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        var list = new List<T>();
        while (await reader.ReadAsync(ct).ConfigureAwait(false)) list.Add(read(reader));
        return list;
    }

    private async Task<T?> ScalarAsync<T>(string sql, IEnumerable<(string Name, object? Value)> parameters, CancellationToken ct)
    {
        await using var cmd = Command(sql, parameters);
        var value = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return value is null or DBNull ? default : (T)value;
    }

    private NpgsqlCommand Command(string sql, IEnumerable<(string Name, object? Value)> parameters)
    {
        var cmd = _db.CreateCommand(sql);
        foreach (var (name, value) in parameters)
        {
            if (value is NpgsqlParameter p)
            {
                p.ParameterName = name;
                cmd.Parameters.Add(p);
            }
            else cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
        return cmd;
    }
}
