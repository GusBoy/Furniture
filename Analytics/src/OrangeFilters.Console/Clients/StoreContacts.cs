using System.Data.Common;
using Microsoft.Data.SqlClient;
using OrangeFilters.Analytics.Reports;

namespace OrangeFilters.ConsoleApp.Clients;

/// <summary>
/// The owner's contact for a client card, read live from the app database (FilterAppSettingsBigCommerce.UserEmail by StoreId, the
/// store hash). Never copied into the analytics database or a CSV (Gus's decision, 2026-12-17). An implementation answers
/// <see cref="StoreContact.Unknown"/> when it does not know the store.
/// </summary>
public interface IStoreContacts
{
    Task<StoreContact> ContactAsync(string storeHash, CancellationToken ct);
}

/// <summary>
/// The default when ConnectionStrings:AppDatabase is not set: every card says "контакт недоступен".
/// </summary>
public sealed class NoStoreContacts : IStoreContacts
{
    public Task<StoreContact> ContactAsync(string storeHash, CancellationToken ct) => Task.FromResult(StoreContact.Unknown);
}

/// <summary>
/// Reads the owner's e-mail from the filter app's database with one SELECT and nothing else (design, decision 34). The SQL is
/// portable on purpose: unquoted names and an @ parameter, so the specs run this very class against a Postgres table of the same
/// shape, and production opens a read-only SQL Server connection (<see cref="ForSqlServer"/>). Several rows for one store are
/// legacy duplicates; the first non-blank e-mail in the app's order wins.
/// </summary>
public sealed class SqlStoreContacts(Func<DbConnection> open) : IStoreContacts
{
    /// <summary>
    /// The rows in the app's own order of preference (FilterAppSettingsSql.PreferredRowOrder: last synchronised first, never synchronised
    /// last, then SettingsId), with the NULLs placed explicitly because SQL Server and Postgres sort them differently.
    /// </summary>
    internal const string Sql = """
        SELECT UserEmail FROM FilterAppSettingsBigCommerce WHERE StoreId = @store
        ORDER BY CASE WHEN LastSync IS NULL THEN 1 ELSE 0 END, LastSync DESC, SettingsId
        """;

    /// <summary>The card waits at most this long for the app database; a slow database leaves the contact out, not the card.</summary>
    internal const int TimeoutSeconds = 3;

    internal const int MaxStoreHash = 64;

    public async Task<StoreContact> ContactAsync(string storeHash, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(storeHash) || storeHash.Length > MaxStoreHash)
            return StoreContact.Unknown;
        await using var connection = open();
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = Sql;
        command.CommandTimeout = TimeoutSeconds;
        var store = command.CreateParameter();
        store.ParameterName = "store";
        store.Value = storeHash;
        command.Parameters.Add(store);
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            if (reader.IsDBNull(0))
                continue;
            var email = reader.GetString(0).Trim();
            if (email.Length > 0)
                return new StoreContact(email);
        }
        return StoreContact.Unknown;
    }

    /// <summary>
    /// The production reader: the connection string from the server's configuration, forced to read-only intent and a short connect
    /// timeout. The login itself should have SELECT on that one table only; this is the second fence, not the first.
    /// </summary>
    public static SqlStoreContacts ForSqlServer(string connectionString, Func<string, DbConnection>? connect = null)
    {
        connect ??= cs => new SqlConnection(cs);
        var builder = new SqlConnectionStringBuilder(connectionString)
        {
            ApplicationIntent = ApplicationIntent.ReadOnly,
            ConnectTimeout = TimeoutSeconds,
            ApplicationName = "OrangeFilters.Console",
        };
        var readOnly = builder.ConnectionString;
        return new SqlStoreContacts(() => connect(readOnly));
    }

    /// <summary>Which reader the console uses: the SQL Server one when ConnectionStrings:AppDatabase is set, otherwise none.</summary>
    public static IStoreContacts From(string? connectionString) =>
        string.IsNullOrWhiteSpace(connectionString) ? new NoStoreContacts() : ForSqlServer(connectionString);
}
