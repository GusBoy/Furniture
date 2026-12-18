namespace OrangeFilters.Analytics.Jobs;

/// <summary>
/// SQL of the nightly job (design, decisions 7 and 20). The rollups of a set of days are rebuilt from the raw events in one
/// transaction: the events of those days in each store's time zone, a repeated event (page_view_id, seq) counted once, then
/// DELETE and INSERT of the days' rows. Running it again gives the same rows.
/// </summary>
internal static class NightlySql
{
    /// <summary>Parameters: @from, @to (received_at window), @days (date[]).</summary>
    public const string Rollups = """
        CREATE TEMP TABLE roll_tz ON COMMIT DROP AS
          SELECT s.store_id,
                 CASE WHEN EXISTS (SELECT 1 FROM pg_timezone_names n WHERE n.name = s.time_zone) THEN s.time_zone ELSE 'UTC' END AS tz
          FROM analytics.store s;

        -- one row per event: a batch the client sent twice is counted once, at its first arrival
        CREATE TEMP TABLE roll_ev ON COMMIT DROP AS
          SELECT * FROM (
            SELECT DISTINCT ON (e.store_id, e.page_view_id, e.seq)
                   e.store_id, (e.received_at AT TIME ZONE t.tz)::date AS day, coalesce(e.session_id, e.page_view_id) AS unit,
                   e.page_view_id, e.seq, e.name, coalesce(e.category_id, 0) AS category_id, e.facet, e.value, e.after_count, e.props
            FROM analytics.event e JOIN roll_tz t ON t.store_id = e.store_id
            WHERE e.received_at >= @from AND e.received_at < @to
            ORDER BY e.store_id, e.page_view_id, e.seq, e.received_at
          ) d
          WHERE d.day = ANY (@days);
        CREATE INDEX ON roll_ev (store_id, page_view_id, seq);
        ANALYZE roll_ev;

        DELETE FROM analytics.daily_store  WHERE day = ANY (@days);
        DELETE FROM analytics.daily_facet  WHERE day = ANY (@days);
        DELETE FROM analytics.daily_search WHERE day = ANY (@days);
        DELETE FROM analytics.daily_zero   WHERE day = ANY (@days);

        -- a page view "filtered" when a filter or range was applied in it; a leave counts only after a filter
        WITH pv AS (
          SELECT store_id, page_view_id, bool_or(name IN ('filter_apply', 'range_apply')) AS filtered
          FROM roll_ev GROUP BY store_id, page_view_id
        )
        INSERT INTO analytics.daily_store (store_id, day, list_views, sessions_with_filter, zero_result_views, leaves_without_click,
                                           product_clicks, searches, zero_result_searches, events)
        SELECT r.store_id, r.day,
               count(*) FILTER (WHERE r.name = 'list_view'),
               count(DISTINCT r.unit) FILTER (WHERE r.name IN ('filter_apply', 'range_apply')),
               count(DISTINCT r.page_view_id) FILTER (WHERE r.name = 'zero_results'),
               count(*) FILTER (WHERE r.name = 'list_leave' AND p.filtered AND (r.props ->> 'clicked') IS DISTINCT FROM 'true'),
               count(*) FILTER (WHERE r.name = 'product_click'),
               count(*) FILTER (WHERE r.name = 'search'),
               count(*) FILTER (WHERE r.name = 'search' AND r.props ->> 'results' = '0'),
               count(*)
        FROM roll_ev r JOIN pv p ON p.store_id = r.store_id AND p.page_view_id = r.page_view_id
        GROUP BY r.store_id, r.day;

        -- per facet value; ranges have no value. A quick removal is one under 10 s after the value was chosen.
        INSERT INTO analytics.daily_facet (store_id, day, category_id, facet, value, applies, removes, quick_removes, zero_results,
                                           clicks_after, sessions)
        SELECT a.store_id, a.day, a.category_id, a.facet, coalesce(a.value, ''),
               count(*) FILTER (WHERE a.name IN ('filter_apply', 'range_apply')),
               count(*) FILTER (WHERE a.name IN ('filter_remove', 'range_remove')),
               count(*) FILTER (WHERE a.name = 'filter_remove' AND jsonb_typeof(a.props -> 'held_ms') = 'number'
                                  AND (a.props ->> 'held_ms')::numeric < 10000),
               count(*) FILTER (WHERE a.name IN ('filter_apply', 'range_apply') AND a.after_count = 0),
               count(*) FILTER (WHERE a.name IN ('filter_apply', 'range_apply') AND EXISTS (
                   SELECT 1 FROM roll_ev c
                   WHERE c.store_id = a.store_id AND c.page_view_id = a.page_view_id AND c.seq > a.seq AND c.name = 'product_click')),
               count(DISTINCT a.unit) FILTER (WHERE a.name IN ('filter_apply', 'range_apply'))
        FROM roll_ev a
        WHERE a.name IN ('filter_apply', 'filter_remove', 'range_apply', 'range_remove') AND a.facet IS NOT NULL
        GROUP BY a.store_id, a.day, a.category_id, a.facet, coalesce(a.value, '');

        INSERT INTO analytics.daily_search (store_id, day, term, searches, zero_results, corrected)
        SELECT store_id, day, lower(btrim(value)),
               count(*),
               count(*) FILTER (WHERE props ->> 'results' = '0'),
               count(*) FILTER (WHERE props ? 'corrected')
        FROM roll_ev
        WHERE name = 'search' AND btrim(coalesce(value, '')) <> ''
        GROUP BY store_id, day, lower(btrim(value));

        -- the selections that gave no results: the top 200 per store and day
        INSERT INTO analytics.daily_zero (store_id, day, category_id, sel, views)
        SELECT store_id, day, category_id, sel, views
        FROM (
          SELECT store_id, day, category_id, props ->> 'sel' AS sel, count(DISTINCT page_view_id) AS views,
                 row_number() OVER (PARTITION BY store_id, day ORDER BY count(DISTINCT page_view_id) DESC, props ->> 'sel') AS rank
          FROM roll_ev
          WHERE name = 'zero_results' AND coalesce(props ->> 'sel', '') <> ''
          GROUP BY store_id, day, category_id, props ->> 'sel'
        ) z
        WHERE rank <= 200;
        """;

    public const string Partitions = """
        SELECT c.relname FROM pg_inherits i JOIN pg_class c ON c.oid = i.inhrelid JOIN pg_class p ON p.oid = i.inhparent
        JOIN pg_namespace n ON n.oid = p.relnamespace WHERE n.nspname = 'analytics' AND p.relname = 'event'
        """;

    /// <summary>Parameter: @before (date). Rollups are kept 2 years.</summary>
    public const string OldRollups = """
        WITH a AS (DELETE FROM analytics.daily_store  WHERE day < @before RETURNING 1),
             b AS (DELETE FROM analytics.daily_facet  WHERE day < @before RETURNING 1),
             c AS (DELETE FROM analytics.daily_search WHERE day < @before RETURNING 1),
             d AS (DELETE FROM analytics.daily_zero   WHERE day < @before RETURNING 1)
        SELECT (SELECT count(*) FROM a) + (SELECT count(*) FROM b) + (SELECT count(*) FROM c) + (SELECT count(*) FROM d);
        """;

    /// <summary>Parameter: @before (timestamptz).</summary>
    public const string UninstalledStores = "SELECT store_id FROM analytics.store WHERE uninstalled_at <= @before ORDER BY store_id";

    /// <summary>
    /// Parameter: @store. Everything of one store, in one transaction; the audit log keeps a line of it (design, decision 13). The
    /// store is checked again under a row lock, so a reinstall that came in meanwhile wins.
    /// </summary>
    public const string DeleteStore = """
        WITH s AS (SELECT store_id, uninstalled_at FROM analytics.store WHERE store_id = @store AND uninstalled_at <= @before FOR UPDATE),
             e  AS (DELETE FROM analytics.event            WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
             d1 AS (DELETE FROM analytics.daily_store      WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
             d2 AS (DELETE FROM analytics.daily_facet      WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
             d3 AS (DELETE FROM analytics.daily_search     WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
             d4 AS (DELETE FROM analytics.daily_zero       WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
             ae AS (DELETE FROM analytics.admin_event      WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
             sh AS (DELETE FROM analytics.settings_history WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
             cn AS (DELETE FROM analytics.client_note      WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
             ct AS (DELETE FROM analytics.client_tag       WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
             cp AS (DELETE FROM analytics.client_profile   WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
             cg AS (DELETE FROM analytics.catalog          WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
             mr AS (DELETE FROM analytics.mode_request     WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
             c  AS (DELETE FROM analytics.category         WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
             st AS (DELETE FROM analytics.store            WHERE store_id IN (SELECT store_id FROM s) RETURNING store_id)
        INSERT INTO analytics.audit_log (at, actor, action, store_id, details)
        SELECT now(), 'nightly-job', 'delete_store_data', s.store_id,
               jsonb_build_object('uninstalled_at', s.uninstalled_at, 'events', (SELECT count(*) FROM e),
                 'rollups', (SELECT count(*) FROM d1) + (SELECT count(*) FROM d2) + (SELECT count(*) FROM d3) + (SELECT count(*) FROM d4),
                 'categories', (SELECT count(*) FROM c), 'admin_events', (SELECT count(*) FROM ae),
                 'settings_history', (SELECT count(*) FROM sh))
        FROM s WHERE EXISTS (SELECT 1 FROM st);
        """;
}
