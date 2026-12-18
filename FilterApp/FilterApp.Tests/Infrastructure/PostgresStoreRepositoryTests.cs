using FilterApp.Application.Stores;
using FilterApp.Infrastructure.Options;
using FilterApp.Infrastructure.Storage;
using Furniture.FilterStore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace FilterApp.Tests.Infrastructure;

/// <summary>A PostgreSQL 17 with schema filters (real migrations); the app logs in as a member of filters_app, as in production.</summary>
public sealed class FilterStoreDatabase : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder(Environment.GetEnvironmentVariable("FILTERSTORE_TESTS_PG_IMAGE") ?? "postgres:17-alpine").Build();

    public NpgsqlDataSource App { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        var superuser = _container.GetConnectionString();
        await FilterStoreMigrator.MigrateAsync(superuser);
        await using (var connection = new NpgsqlConnection(superuser))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand("CREATE ROLE of_filter_app LOGIN PASSWORD 'test-only' IN ROLE filters_app;", connection);
            await command.ExecuteNonQueryAsync();
        }

        App = NpgsqlDataSource.Create(new NpgsqlConnectionStringBuilder(superuser) { Username = "of_filter_app", Password = "test-only" }.ConnectionString);
    }

    public async ValueTask DisposeAsync()
    {
        if (App is not null) await App.DisposeAsync();
        await _container.DisposeAsync();
    }
}

/// <summary>The install, open and uninstall paths of the app against schema filters, with the app's own role.</summary>
public sealed class PostgresStoreRepositoryTests(FilterStoreDatabase db) : IClassFixture<FilterStoreDatabase>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private PostgresStoreRepository Repository => new(new PostgresFilterStore(db.App));

    private static StoreHash NewStore() => StoreHash.Parse("stores/" + Guid.NewGuid().ToString("N")[..10]);

    [Fact]
    public async Task An_install_is_saved_and_found_again()
    {
        var store = NewStore();

        var outcome = await Repository.SaveInstallationAsync(new StoreRecord(store, "client-1", "token-1", "42", "owner@example.com"), Ct);

        Assert.Equal(UpsertOutcome.Inserted, outcome);
        Assert.Equal(new StoreRecord(store, "client-1", "token-1", "42", "owner@example.com"), await Repository.FindAsync(store, Ct));
    }

    [Fact]
    public async Task A_reinstall_reports_whether_the_token_changed()
    {
        var store = NewStore();
        await Repository.SaveInstallationAsync(new StoreRecord(store, "client-1", "token-1", "42", "a@example.com"), Ct);

        Assert.Equal(UpsertOutcome.Unchanged, await Repository.SaveInstallationAsync(new StoreRecord(store, "client-1", "token-1", "42", "a@example.com"), Ct));
        Assert.Equal(UpsertOutcome.TokenChanged, await Repository.SaveInstallationAsync(new StoreRecord(store, "client-1", "token-2", "42", "a@example.com"), Ct));
    }

    [Fact]
    public async Task An_uninstall_removes_the_store()
    {
        var store = NewStore();
        await Repository.SaveInstallationAsync(new StoreRecord(store, "client-1", "token-1", null, null), Ct);

        await Repository.DeleteAsync(store, Ct);

        Assert.Null(await Repository.FindAsync(store, Ct));
    }

    [Fact]
    public async Task The_health_check_reaches_the_records() => Assert.True(await Repository.PingAsync(Ct));
}

public sealed class DatabaseOptionsTests
{
    private static List<System.ComponentModel.DataAnnotations.ValidationResult> Validate(DatabaseOptions options) =>
        [.. options.Validate(new System.ComponentModel.DataAnnotations.ValidationContext(options))];

    [Fact]
    public void PostgreSQL_alone_is_enough_and_wins() =>
        Assert.True(new DatabaseOptions { PostgresConnectionString = "Host=pg", ConnectionString = "Server=sql" }.UsesPostgres);

    [Fact]
    public void SQL_Server_alone_still_works_until_the_cutover()
    {
        var options = new DatabaseOptions { ConnectionString = "Server=sql" };
        Assert.False(options.UsesPostgres);
        Assert.Empty(Validate(options));
    }

    [Fact]
    public void Without_any_database_the_app_does_not_start() =>
        Assert.Contains("ConnectionStrings:Filters", Assert.Single(Validate(new DatabaseOptions())).ErrorMessage, StringComparison.Ordinal);
}
