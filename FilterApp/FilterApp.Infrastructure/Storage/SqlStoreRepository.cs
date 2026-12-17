using System.Data;
using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FurnitureDatabase;
using Microsoft.Data.SqlClient;

namespace FilterApp.Infrastructure.Storage;

/// <summary>
/// The FilterAppSettingsBigCommerce table, with the same SQL text the legacy app and the checks use (FilterAppSettingsSql).
/// Plain ADO.NET and async all the way; replaced by the PostgreSQL version in phase 11.
/// </summary>
public sealed class SqlStoreRepository(SqlConnectionFactory connections) : IStoreRepository
{
    private const string Delete = "DELETE FROM FilterAppSettingsBigCommerce WHERE StoreId = @StoreId";

    public async Task<StoreRecord?> FindAsync(StoreHash store, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        await using var connection = await connections.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new SqlCommand(FilterAppSettingsSql.SelectByStoreId, connection);
        command.Parameters.Add(Text("@StoreId", store.Value));

        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        return new StoreRecord(
            store,
            ReadString(reader, "ClientId") ?? string.Empty,
            ReadString(reader, "AccessToken") ?? string.Empty,
            ReadString(reader, "UserId"),
            ReadString(reader, "UserEmail"));
    }

    public async Task<UpsertOutcome> SaveInstallationAsync(StoreRecord installation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(installation);
        await using var connection = await connections.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new SqlCommand(FilterAppSettingsSql.Upsert, connection);

        // The same values the legacy install wrote: empty name, domain, WebDAV and lists; both flags off.
        command.Parameters.Add(new SqlParameter("@SettingsId", SqlDbType.UniqueIdentifier) { Value = Guid.NewGuid() });
        command.Parameters.Add(Text("@Name", string.Empty));
        command.Parameters.Add(Text("@Domain", string.Empty));
        command.Parameters.Add(Text("@ClientId", installation.ClientId));
        command.Parameters.Add(Text("@StoreId", installation.Store.Value));
        command.Parameters.Add(Text("@AccessToken", installation.AccessToken));
        command.Parameters.Add(Text("@WebDavPath", string.Empty));
        command.Parameters.Add(Text("@WebDavToken", string.Empty));
        command.Parameters.Add(Text("@WebDavUser", string.Empty));
        command.Parameters.Add(Text("@UserId", installation.UserId));
        command.Parameters.Add(Text("@UserEmail", installation.UserEmail));
        command.Parameters.Add(new SqlParameter("@DontLoadProductsFromSubCats", SqlDbType.Bit) { Value = false });
        command.Parameters.Add(new SqlParameter("@DontAddCatsToFilter", SqlDbType.Bit) { Value = false });
        command.Parameters.Add(Text("@Logins", string.Empty));
        command.Parameters.Add(Text("@FilterList", string.Empty));

        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return (UpsertOutcome)Convert.ToInt32(result, System.Globalization.CultureInfo.InvariantCulture);
    }

    public async Task DeleteAsync(StoreHash store, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        await using var connection = await connections.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new SqlCommand(Delete, connection);
        command.Parameters.Add(Text("@StoreId", store.Value));
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> PingAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new SqlCommand("SELECT 1", connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), System.Globalization.CultureInfo.InvariantCulture) == 1;
    }

    private static SqlParameter Text(string name, string? value) =>
        new(name, SqlDbType.NVarChar, -1) { Value = (object?)value ?? DBNull.Value };

    private static string? ReadString(SqlDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : Convert.ToString(reader.GetValue(ordinal), System.Globalization.CultureInfo.InvariantCulture);
    }
}
