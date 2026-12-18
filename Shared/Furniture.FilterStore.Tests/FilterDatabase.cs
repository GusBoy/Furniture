using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(Furniture.FilterStore.Tests.FilterDatabase))]

namespace Furniture.FilterStore.Tests;

/// <summary>
/// One PostgreSQL 17 per test run, migrated once with the real migrations. Logins as in production: of_filter_worker (member of
/// filters_worker), of_filter_app (filters_app), of_contacts (filters_contacts). Only the arrange steps use the superuser.
/// </summary>
public sealed class FilterDatabase : IAsyncLifetime
{
    private const string Password = "test-only";

    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder(Environment.GetEnvironmentVariable("FILTERSTORE_TESTS_PG_IMAGE") ?? "postgres:17-alpine").Build();

    public string Superuser => _container.GetConnectionString();

    public string As(string login) => new NpgsqlConnectionStringBuilder(Superuser)
    {
        Username = login, Password = Password, Timeout = 5, CommandTimeout = 10,
    }.ConnectionString;

    public NpgsqlDataSource DataSourceAs(string login) => NpgsqlDataSource.Create(As(login));

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        await FilterStoreMigrator.MigrateAsync(Superuser);
        await ExecAsync($"""
            CREATE ROLE of_filter_worker LOGIN PASSWORD '{Password}' IN ROLE filters_worker;
            CREATE ROLE of_filter_app LOGIN PASSWORD '{Password}' IN ROLE filters_app;
            CREATE ROLE of_contacts LOGIN PASSWORD '{Password}' IN ROLE filters_contacts;
            """);
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    public async Task ExecAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Superuser);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<T?> ScalarAsync<T>(string sql, string? connectionString = null)
    {
        await using var connection = new NpgsqlConnection(connectionString ?? Superuser);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        var value = await command.ExecuteScalarAsync();
        return value is null or DBNull ? default : (T)value;
    }

    /// <summary>A record as the transfer tool or an install leaves it; <paramref name="extra"/> is SQL for the other columns.</summary>
    public Task InsertAsync(string storeId, string? lastSync = null, string token = "token-1", string extra = "") =>
        ExecAsync($"""
            INSERT INTO filters.store (settings_id, store_id, name, domain, client_id, access_token, web_dav_user, web_dav_token,
              web_dav_path, logins, filter_list, user_id, user_email, last_sync{(extra.Length > 0 ? ", " + extra.Split('=')[0] : "")})
            VALUES (gen_random_uuid(), '{storeId}', 'Store {storeId}', '{storeId}.example', 'client-1', '{token}', 'dav-user', 'dav-token',
              'https://{storeId}.example/dav', 'a,b', '', 'user-1', 'owner@{storeId}.example',
              {(lastSync is null ? "NULL" : "'" + lastSync + "'")}{(extra.Length > 0 ? ", " + extra.Split('=')[1] : "")});
            """);
}
