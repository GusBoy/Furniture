using System.Globalization;
using OrangeFilters.ConsoleApp.Accounts;

namespace OrangeFilters.ConsoleApp.Clients;

/// <summary>
/// The console asks for a store's analytics mode (task 5.3.1): FilterApp.Web applies it, since only the app changes a store's
/// settings file and tags (arch.md, INV-3). A request that still waits is replaced, so a store has at most one. The request and
/// its line in analytics.audit_log are one statement.
/// </summary>
public sealed class ModeRequests(ConsoleDataSource db, TimeProvider time)
{
    public static readonly IReadOnlyList<string> Modes = ["off", "counts", "full"];

    /// <summary>The sample rate as kept, or null to keep the store's: a share above 0 and up to 1, "0.5" or "0,5".</summary>
    public static bool TryParseSample(string? text, out double? sample)
    {
        sample = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        if (!double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            || value is not (> 0 and <= 1)) return false;
        sample = value;
        return true;
    }

    /// <summary>False when the mode is not one of <see cref="Modes"/> or the store is unknown.</summary>
    public async Task<bool> RequestAsync(int storeId, string actor, string? mode, double? sample, CancellationToken ct)
    {
        if (mode is null || !Modes.Contains(mode)) return false;
        await using var cmd = db.Source.CreateCommand("""
            WITH s AS (SELECT store_id FROM analytics.store WHERE store_id = @store),
                 r AS (INSERT INTO analytics.mode_request (store_id, mode, sample_rate, requested_by, requested_at)
                       SELECT store_id, @mode, @sample, @actor, @at FROM s
                       ON CONFLICT (store_id) WHERE applied_at IS NULL
                       DO UPDATE SET mode = EXCLUDED.mode, sample_rate = EXCLUDED.sample_rate, requested_by = EXCLUDED.requested_by,
                                     requested_at = EXCLUDED.requested_at
                       RETURNING id, store_id, (xmax <> 0) AS replaced)
            INSERT INTO analytics.audit_log (actor, action, store_id, details)
            SELECT @actor, 'mode_requested', r.store_id,
                   jsonb_build_object('request', r.id, 'mode', @mode, 'sample_rate', @sample, 'replaced', r.replaced) FROM r
            """);
        cmd.Parameters.AddWithValue("store", storeId);
        cmd.Parameters.AddWithValue("mode", mode);
        cmd.Parameters.Add(new Npgsql.NpgsqlParameter("sample", NpgsqlTypes.NpgsqlDbType.Real) { Value = sample is { } v ? (float)v : DBNull.Value });
        cmd.Parameters.AddWithValue("actor", actor);
        cmd.Parameters.AddWithValue("at", time.GetUtcNow());
        return await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false) == 1;
    }
}
