using FurnitureDatabase;
using Microsoft.Data.SqlClient;

namespace FilterStoreTransfer;

/// <summary>Reads FilterAppSettingsBigCommerce: one row per store, exactly the row the generator used (FilterAppSettingsSql).</summary>
internal static class SqlServerSource
{
    private const string FeedColumnsPresent =
        "SELECT CASE WHEN COL_LENGTH('FilterAppSettingsBigCommerce', 'SkipCategories') IS NOT NULL " +
        "AND COL_LENGTH('FilterAppSettingsBigCommerce', 'LegacyFiles') IS NOT NULL " +
        "AND COL_LENGTH('FilterAppSettingsBigCommerce', 'LastRunReport') IS NOT NULL THEN 1 ELSE 0 END";

    public static async Task<(IReadOnlyList<StoreRow> Rows, int TotalRows)> ReadAsync(string connectionString, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using (var check = new SqlCommand(FeedColumnsPresent, connection))
        {
            if (Convert.ToInt32(await check.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), System.Globalization.CultureInfo.InvariantCulture) != 1)
            {
                throw new InvalidOperationException(
                    "FilterAppSettingsBigCommerce has no SkipCategories/LegacyFiles/LastRunReport columns. Run FilterAppSettingsFeedColumns.sql first.");
            }
        }

        int total;
        await using (var count = new SqlCommand("SELECT COUNT(*) FROM FilterAppSettingsBigCommerce", connection))
        {
            total = Convert.ToInt32(await count.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), System.Globalization.CultureInfo.InvariantCulture);
        }

        var rows = new List<StoreRow>();
        await using var command = new SqlCommand(FilterAppSettingsSql.SelectAllOnePerStore, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new StoreRow(
                reader.GetGuid(reader.GetOrdinal("SettingsId")), Text(reader, "StoreId"), Text(reader, "Name"), Text(reader, "Domain"),
                Text(reader, "ClientId"), Text(reader, "AccessToken"), Text(reader, "WebDavUser"), Text(reader, "WebDavToken"),
                Text(reader, "WebDavPath"), Flag(reader, "DontLoadProductsFromSubCats"), Flag(reader, "DontAddCatsToFilter"),
                Text(reader, "Logins"), Text(reader, "FilterList"), Text(reader, "UserId"), Text(reader, "UserEmail"),
                Text(reader, "CurrentStatus"),
                reader.IsDBNull(reader.GetOrdinal("LastSync")) ? null : reader.GetDateTime(reader.GetOrdinal("LastSync")),
                Text(reader, "SkipCategories"), Flag(reader, "LegacyFiles"), Text(reader, "LastRunReport")));
        }

        return (rows, total);
    }

    private static string? Text(SqlDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : Convert.ToString(reader.GetValue(ordinal), System.Globalization.CultureInfo.InvariantCulture);
    }

    // The old code read NULL flags as false (RepoDb); LegacyFiles is NOT NULL DEFAULT 1.
    private static bool Flag(SqlDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return !reader.IsDBNull(ordinal) && reader.GetBoolean(ordinal);
    }
}
