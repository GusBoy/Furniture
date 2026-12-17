using Npgsql;

namespace OrangeFilters.Analytics.Reports;

/// <summary>A mode the console asked for, waiting for FilterApp.Web. A null sample rate keeps the store's.</summary>
public sealed record PendingModeRequest(long Id, string StoreHash, string Mode, double? SampleRate);

/// <summary>How FilterApp.Web ended a request (the values of analytics.mode_request.result).</summary>
public static class ModeRequestResults
{
    public const string Applied = "applied";
    public const string NotInstalled = "not_installed";
    public const string NotReady = "not_ready";
    public const string Failed = "failed";
}

/// <summary>
/// FilterApp.Web's side of analytics.mode_request (task 5.3.1), under a login in analytics_modes: it reads what waits and marks
/// each request once. It lives here, beside the screens FilterApp.Web already uses, so the analytics specs check the same SQL
/// against PostgreSQL.
/// </summary>
public sealed class ModeRequestInbox(NpgsqlDataSource dataSource)
{
    private readonly NpgsqlDataSource _db = dataSource ?? throw new ArgumentNullException(nameof(dataSource));

    /// <summary>The waiting requests, oldest first.</summary>
    public async Task<IReadOnlyList<PendingModeRequest>> PendingAsync(int max, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("""
            SELECT r.id, s.store_hash, r.mode, r.sample_rate
            FROM analytics.mode_request r JOIN analytics.store s ON s.store_id = r.store_id
            WHERE r.applied_at IS NULL
            ORDER BY r.requested_at, r.id LIMIT @max
            """);
        cmd.Parameters.AddWithValue("max", max);
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        var list = new List<PendingModeRequest>();
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
            list.Add(new PendingModeRequest(reader.GetInt64(0), reader.GetString(1), reader.GetString(2),
                reader.IsDBNull(3) ? null : Math.Round(reader.GetFloat(3), 4)));
        return list;
    }

    /// <summary>
    /// Marks a request done with its result. False when it was not waiting any more: the console replaced it meanwhile (then the
    /// new request is applied on the next round) or another copy of the app marked it.
    /// </summary>
    public async Task<bool> MarkAsync(long id, string result, DateTimeOffset at, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            "UPDATE analytics.mode_request SET applied_at = @at, result = @result WHERE id = @id AND applied_at IS NULL");
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("result", result);
        cmd.Parameters.AddWithValue("at", at);
        return await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false) == 1;
    }
}
