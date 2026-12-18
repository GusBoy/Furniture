using Npgsql;
using NpgsqlTypes;

namespace FilterStoreTransfer;

/// <summary>Reads and writes filters.store with an owner-level login (the transfer writes every column).</summary>
internal static class PostgresTarget
{
    private const string Columns =
        "settings_id, store_id, name, domain, client_id, access_token, web_dav_user, web_dav_token, web_dav_path, " +
        "dont_load_products_from_sub_cats, dont_add_cats_to_filter, logins, filter_list, user_id, user_email, current_status, last_sync, " +
        "skip_categories, legacy_files, last_run_report";

    private const string Insert =
        "INSERT INTO filters.store (" + Columns + ") VALUES (@settings_id, @store_id, @name, @domain, @client_id, @access_token, " +
        "@web_dav_user, @web_dav_token, @web_dav_path, @dont_load_products_from_sub_cats, @dont_add_cats_to_filter, @logins, @filter_list, " +
        "@user_id, @user_email, @current_status, @last_sync, @skip_categories, @legacy_files, @last_run_report)";

    // Run columns (current_status, last_sync, last_run_report) are not copied onto an existing record: PostgreSQL has the newer run.
    private const string Update =
        "UPDATE filters.store SET name = @name, domain = @domain, client_id = @client_id, access_token = @access_token, " +
        "web_dav_user = @web_dav_user, web_dav_token = @web_dav_token, web_dav_path = @web_dav_path, " +
        "dont_load_products_from_sub_cats = @dont_load_products_from_sub_cats, dont_add_cats_to_filter = @dont_add_cats_to_filter, " +
        "logins = @logins, filter_list = @filter_list, user_id = @user_id, user_email = @user_email, " +
        "skip_categories = @skip_categories, legacy_files = @legacy_files WHERE settings_id = @settings_id";

    private const string Delete = "DELETE FROM filters.store WHERE settings_id = @settings_id";

    public static async Task<IReadOnlyList<StoreRow>> ReadAsync(NpgsqlDataSource dataSource, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dataSource);
        await using var command = dataSource.CreateCommand("SELECT " + Columns + " FROM filters.store");
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var rows = new List<StoreRow>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new StoreRow(
                reader.GetGuid(0), Text(reader, 1), Text(reader, 2), Text(reader, 3), Text(reader, 4), Text(reader, 5), Text(reader, 6),
                Text(reader, 7), Text(reader, 8), reader.GetBoolean(9), reader.GetBoolean(10), Text(reader, 11), Text(reader, 12),
                Text(reader, 13), Text(reader, 14), Text(reader, 15), reader.IsDBNull(16) ? null : reader.GetDateTime(16),
                Text(reader, 17), reader.GetBoolean(18), Text(reader, 19)));
        }

        return rows;
    }

    /// <summary>All of the plan in one transaction: either every change lands or none does.</summary>
    public static async Task ApplyAsync(NpgsqlDataSource dataSource, TransferPlan plan, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dataSource);
        ArgumentNullException.ThrowIfNull(plan);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var row in plan.Delete)
        {
            await using var command = new NpgsqlCommand(Delete, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter<Guid>("settings_id", row.SettingsId));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        foreach (var (sql, rows) in new[] { (Update, plan.Update), (Insert, plan.Insert) })
        {
            foreach (var row in rows)
            {
                await using var command = new NpgsqlCommand(sql, connection, transaction);
                command.Parameters.AddRange(Parameters(row));
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static NpgsqlParameter[] Parameters(StoreRow r) =>
    [
        new NpgsqlParameter<Guid>("settings_id", r.SettingsId), Text("store_id", r.StoreId), Text("name", r.Name), Text("domain", r.Domain),
        Text("client_id", r.ClientId), Text("access_token", r.AccessToken), Text("web_dav_user", r.WebDavUser),
        Text("web_dav_token", r.WebDavToken), Text("web_dav_path", r.WebDavPath),
        new NpgsqlParameter<bool>("dont_load_products_from_sub_cats", r.DontLoadProductsFromSubCats),
        new NpgsqlParameter<bool>("dont_add_cats_to_filter", r.DontAddCatsToFilter), Text("logins", r.Logins),
        Text("filter_list", r.FilterList), Text("user_id", r.UserId), Text("user_email", r.UserEmail), Text("current_status", r.CurrentStatus),
        new NpgsqlParameter("last_sync", NpgsqlDbType.Timestamp)
        {
            Value = r.LastSync is { } at ? DateTime.SpecifyKind(at, DateTimeKind.Unspecified) : DBNull.Value,
        },
        Text("skip_categories", r.SkipCategories), new NpgsqlParameter<bool>("legacy_files", r.LegacyFiles), Text("last_run_report", r.LastRunReport),
    ];

    private static NpgsqlParameter Text(string name, string? value) => new(name, NpgsqlDbType.Text) { Value = (object?)value ?? DBNull.Value };

    private static string? Text(NpgsqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
}
