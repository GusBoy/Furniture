using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace OrangeFilters.ConsoleApp.Accounts;

/// <summary>The console's connection (ConnectionStrings:AnalyticsConsole), a member of analytics_admin: Identity and the audit log.</summary>
public sealed record ConsoleDataSource(NpgsqlDataSource Source);

/// <summary>
/// analytics.audit_log (design, decision 13): who did what in the console. Sign-in attempts are written here too, the actor being
/// the account they were for; a name that matches no account is written as "?", so a password typed into the name box is not kept.
/// </summary>
public sealed class AuditLog(ConsoleDataSource db)
{
    public const string UnknownActor = "?";

    public async Task WriteAsync(string actor, string action, object? details = null, int? storeId = null, CancellationToken ct = default)
    {
        await using var cmd = db.Source.CreateCommand(
            "INSERT INTO analytics.audit_log (actor, action, store_id, details) VALUES (@actor, @action, @store, @details)");
        cmd.Parameters.AddWithValue("actor", actor);
        cmd.Parameters.AddWithValue("action", action);
        cmd.Parameters.Add(new NpgsqlParameter("store", NpgsqlDbType.Integer) { Value = (object?)storeId ?? DBNull.Value });
        cmd.Parameters.Add(new NpgsqlParameter("details", NpgsqlDbType.Jsonb) { Value = JsonSerializer.Serialize(details ?? new { }) });
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }
}
