using System.Data.Common;
using FurnitureCommon;
using Npgsql;
using NpgsqlTypes;

namespace Furniture.FilterStore;

/// <summary>
/// The store records in PostgreSQL (<c>filters.store</c>). The filter service uses <see cref="IFilterSettingsStore"/> (login in
/// <c>filters_worker</c>); the BigCommerce app uses the install, find and delete methods (login in <c>filters_app</c>).
/// </summary>
public sealed class PostgresFilterStore(NpgsqlDataSource dataSource) : IFilterSettingsStore
{
    public async Task<List<BigcommerceSetting>> GetAllAsync() => await GetAllAsync(CancellationToken.None).ConfigureAwait(false);

    public async Task<List<BigcommerceSetting>> GetAllAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(FilterStoreSql.SelectAll);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var rows = new List<BigcommerceSetting>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(Read(reader));
        }

        return rows;
    }

    public async Task<BigcommerceSetting?> FindAsync(string storeId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(storeId);
        await using var command = dataSource.CreateCommand(FilterStoreSql.SelectByStoreId);
        command.Parameters.Add(Text("store_id", storeId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? Read(reader) : null;
    }

    public Task UpdateFeedRunAsync(Guid settingsId, string currentStatus, string lastRunReport, bool setLastSync, DateTime lastSync) =>
        UpdateFeedRunAsync(settingsId, currentStatus, lastRunReport, setLastSync, lastSync, CancellationToken.None);

    public async Task UpdateFeedRunAsync(
        Guid settingsId, string currentStatus, string lastRunReport, bool setLastSync, DateTime lastSync, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(FilterStoreSql.UpdateFeedRun);
        command.Parameters.Add(new NpgsqlParameter<Guid>("settings_id", settingsId));
        command.Parameters.Add(Text("current_status", currentStatus));
        command.Parameters.Add(Text("last_run_report", lastRunReport));
        command.Parameters.Add(new NpgsqlParameter<bool>("set_last_sync", setLastSync));
        command.Parameters.Add(new NpgsqlParameter<DateTime>("last_sync", NpgsqlDbType.Timestamp) { TypedValue = AsServerTime(lastSync) });
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Insert the record of a new install, or refresh token and installer of an existing one (name, domain and WebDAV only by non-empty
    /// values; the merchant's and the generator's columns are never touched). Installs of one store run one after the other.
    /// </summary>
    public async Task<FilterStoreInstallResult> SaveInstallAsync(FilterStoreInstall install, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(install);
        ArgumentException.ThrowIfNullOrEmpty(install.StoreId);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        await ExecuteAsync(connection, transaction, FilterStoreSql.LockStore, cancellationToken, Text("store_id", install.StoreId)).ConfigureAwait(false);

        Guid? existing = null;
        var sameToken = false;
        await using (var find = new NpgsqlCommand(FilterStoreSql.FindForInstall, connection, transaction))
        {
            find.Parameters.Add(Text("store_id", install.StoreId));
            await using var reader = await find.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                existing = reader.GetGuid(0);
                sameToken = !reader.IsDBNull(1) && string.Equals(reader.GetString(1), install.AccessToken, StringComparison.Ordinal);
            }
        }

        FilterStoreInstallResult result;
        if (existing is null)
        {
            await ExecuteAsync(connection, transaction, FilterStoreSql.Insert, cancellationToken,
                [new NpgsqlParameter<Guid>("settings_id", Guid.NewGuid()), .. InstallValues(install),
                 new NpgsqlParameter<bool>("dont_load_products_from_sub_cats", false), new NpgsqlParameter<bool>("dont_add_cats_to_filter", false),
                 Text("logins", string.Empty), Text("filter_list", string.Empty)]).ConfigureAwait(false);
            result = FilterStoreInstallResult.Inserted;
        }
        else
        {
            await ExecuteAsync(connection, transaction, FilterStoreSql.RefreshInstall, cancellationToken,
                [new NpgsqlParameter<Guid>("settings_id", existing.Value), .. InstallValues(install)]).ConfigureAwait(false);
            result = sameToken ? FilterStoreInstallResult.Unchanged : FilterStoreInstallResult.TokenChanged;
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return result;
    }

    public async Task DeleteAsync(string storeId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(storeId);
        await using var command = dataSource.CreateCommand(FilterStoreSql.DeleteByStoreId);
        command.Parameters.Add(Text("store_id", storeId));
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>For health checks: the table can be read with this login.</summary>
    public async Task<bool> PingAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("SELECT 1 FROM filters.store LIMIT 0");
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>The generator passes DateTime.Now (local); the column is server time without zone, as in SQL Server.</summary>
    private static DateTime AsServerTime(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? DateTime.SpecifyKind(value.ToLocalTime(), DateTimeKind.Unspecified) : DateTime.SpecifyKind(value, DateTimeKind.Unspecified);

    private static NpgsqlParameter[] InstallValues(FilterStoreInstall install) =>
    [
        Text("store_id", install.StoreId), Text("client_id", install.ClientId), Text("access_token", install.AccessToken),
        Text("user_id", install.UserId), Text("user_email", install.UserEmail), Text("name", install.Name), Text("domain", install.Domain),
        Text("web_dav_path", install.WebDavPath), Text("web_dav_token", install.WebDavToken), Text("web_dav_user", install.WebDavUser),
    ];

    private static async Task ExecuteAsync(
        NpgsqlConnection connection, NpgsqlTransaction transaction, string sql, CancellationToken cancellationToken, params NpgsqlParameter[] parameters)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddRange(parameters);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static NpgsqlParameter Text(string name, string? value) =>
        new(name, NpgsqlDbType.Text) { Value = (object?)value ?? DBNull.Value };

    private static BigcommerceSetting Read(DbDataReader reader) => new()
    {
        SettingsId = reader.GetGuid(0),
        Name = String(reader, 1),
        Domain = String(reader, 2),
        ClientId = String(reader, 3),
        StoreId = String(reader, 4),
        AccessToken = String(reader, 5),
        WebDavUser = String(reader, 6),
        WebDavToken = String(reader, 7),
        WebDavPath = String(reader, 8),
        DontLoadProductsFromSubCats = reader.GetBoolean(9),
        DontAddCatsToFilter = reader.GetBoolean(10),
        Logins = String(reader, 11),
        FilterList = String(reader, 12),
        UserId = String(reader, 13),
        UserEmail = String(reader, 14),
        CurrentStatus = String(reader, 15),
        LastSync = reader.IsDBNull(16) ? null : reader.GetDateTime(16),
        SkipCategories = String(reader, 17),
        LegacyFiles = reader.GetBoolean(18),
        LastRunReport = String(reader, 19),
    };

    // BigcommerceSetting is legacy code without nullable annotations: a missing value stays null, as RepoDb gave it.
    private static string String(DbDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null! : reader.GetString(ordinal);
}
