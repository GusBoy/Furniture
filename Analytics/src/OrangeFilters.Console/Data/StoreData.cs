using Npgsql;
using OrangeFilters.ConsoleApp.Accounts;

namespace OrangeFilters.ConsoleApp.Data;

/// <summary>What a deletion of a store's data took away; the same counts go into the audit log.</summary>
public sealed record StoreDeletion(int Events, int Rollups, int Categories, int AdminEvents, int SettingsHistory);

/// <summary>
/// Deleting data on request (design, decision 27), as the console's login (a member of analytics_admin). Each deletion and its line
/// in analytics.audit_log are one statement, so there is never one without the other. The log keeps who, when, which store and how
/// many rows went, never the visitor's ID. A store's data goes, the store row stays: the app is still installed and keeps sending in
/// its current mode, and the row is what the nightly job deletes 30 days after an uninstall.
/// </summary>
public sealed class StoreData(ConsoleDataSource db)
{
    /// <summary>Deletes every event of the visitor in the store; answers how many, or null when there is no such store.</summary>
    public async Task<int?> DeleteVisitorAsync(int storeId, Guid visitorId, string actor, CancellationToken ct = default)
    {
        await using var cmd = db.Source.CreateCommand("""
            WITH s AS (SELECT store_id FROM analytics.store WHERE store_id = @store),
                 e AS (DELETE FROM analytics.event WHERE store_id IN (SELECT store_id FROM s) AND visitor_id = @visitor RETURNING 1)
            INSERT INTO analytics.audit_log (actor, action, store_id, details)
            SELECT @actor, 'delete_visitor', s.store_id, jsonb_build_object('events', (SELECT count(*) FROM e))
            FROM s
            RETURNING (details ->> 'events')::int
            """);
        cmd.Parameters.AddWithValue("store", storeId);
        cmd.Parameters.AddWithValue("visitor", visitorId);
        cmd.Parameters.AddWithValue("actor", actor);
        return await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false) is int events ? events : null;
    }

    /// <summary>Deletes the store's events, rollups, category names, admin events and settings history; null when there is no such store.</summary>
    public async Task<StoreDeletion?> DeleteStoreAsync(int storeId, string actor, CancellationToken ct = default)
    {
        // the store row is locked, so the nightly job deleting the same store waits for this one, or this one for it
        await using var cmd = db.Source.CreateCommand("""
            WITH s AS (SELECT store_id FROM analytics.store WHERE store_id = @store FOR UPDATE),
                 e  AS (DELETE FROM analytics.event            WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
                 d1 AS (DELETE FROM analytics.daily_store      WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
                 d2 AS (DELETE FROM analytics.daily_facet      WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
                 d3 AS (DELETE FROM analytics.daily_search     WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
                 d4 AS (DELETE FROM analytics.daily_zero       WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
                 c  AS (DELETE FROM analytics.category         WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
                 ae AS (DELETE FROM analytics.admin_event      WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
                 sh AS (DELETE FROM analytics.settings_history WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
                 cn AS (DELETE FROM analytics.client_note      WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
                 ct AS (DELETE FROM analytics.client_tag       WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
                 cp AS (DELETE FROM analytics.client_profile   WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
                 cg AS (DELETE FROM analytics.catalog          WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
                 mr AS (DELETE FROM analytics.mode_request     WHERE store_id IN (SELECT store_id FROM s) RETURNING 1),
                 n AS (SELECT (SELECT count(*) FROM e)::int AS events,
                              ((SELECT count(*) FROM d1) + (SELECT count(*) FROM d2) + (SELECT count(*) FROM d3) + (SELECT count(*) FROM d4))::int AS rollups,
                              (SELECT count(*) FROM c)::int AS categories, (SELECT count(*) FROM ae)::int AS admin_events,
                              (SELECT count(*) FROM sh)::int AS settings_history),
                 a AS (INSERT INTO analytics.audit_log (actor, action, store_id, details)
                       SELECT @actor, 'delete_store_data', s.store_id, jsonb_build_object('events', n.events, 'rollups', n.rollups,
                         'categories', n.categories, 'admin_events', n.admin_events, 'settings_history', n.settings_history)
                       FROM s, n
                       RETURNING 1)
            SELECT n.events, n.rollups, n.categories, n.admin_events, n.settings_history FROM n WHERE EXISTS (SELECT 1 FROM a)
            """);
        cmd.Parameters.AddWithValue("store", storeId);
        cmd.Parameters.AddWithValue("actor", actor);
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        if (!await reader.ReadAsync(ct).ConfigureAwait(false)) return null;
        return new StoreDeletion(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3), reader.GetInt32(4));
    }
}
