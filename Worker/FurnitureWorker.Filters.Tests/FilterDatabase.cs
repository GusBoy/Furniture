using Furniture.FilterStore;
using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(FurnitureWorker.Filters.Tests.FilterDatabase))]

namespace FurnitureWorker.Filters.Tests;

/// <summary>
/// One PostgreSQL 17 per test run with schema <c>filters</c> migrated by the real migrations. The service logs in as of_filter_worker
/// (member of filters_worker), as in production; the arrange steps use the superuser.
/// </summary>
public sealed class FilterDatabase : IAsyncLifetime
{
    private const string Password = "test-only";

    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder(Environment.GetEnvironmentVariable("FILTERSTORE_TESTS_PG_IMAGE") ?? "postgres:17-alpine").Build();

    public string Superuser => _container.GetConnectionString();

    public string Worker => new NpgsqlConnectionStringBuilder(Superuser) { Username = "of_filter_worker", Password = Password }.ConnectionString;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        await FilterStoreMigrator.MigrateAsync(Superuser);
        await ExecAsync($"CREATE ROLE of_filter_worker LOGIN PASSWORD '{Password}' IN ROLE filters_worker;");
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    public async Task ExecAsync(string sql, string? connectionString = null)
    {
        await using var connection = new NpgsqlConnection(connectionString ?? Superuser);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
