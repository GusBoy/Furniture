using Furniture.FilterStore;
using Microsoft.Data.SqlClient;
using Npgsql;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

namespace FilterStoreTransfer.Tests;

/// <summary>A SQL Server 2022 with the legacy table (feed columns included) and a PostgreSQL 17 with schema filters migrated.</summary>
public sealed class TwoDatabases : IAsyncLifetime
{
    private readonly MsSqlContainer _sql =
        new MsSqlBuilder(Environment.GetEnvironmentVariable("FILTERSTORE_TESTS_MSSQL_IMAGE") ?? "mcr.microsoft.com/mssql/server:2022-latest").Build();

    private readonly PostgreSqlContainer _pg =
        new PostgreSqlBuilder(Environment.GetEnvironmentVariable("FILTERSTORE_TESTS_PG_IMAGE") ?? "postgres:17-alpine").Build();

    public string SqlServer => _sql.GetConnectionString();

    public string Postgres => _pg.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_sql.StartAsync(), _pg.StartAsync());
        await FilterStoreMigrator.MigrateAsync(Postgres);
        await SqlAsync("""
            CREATE TABLE FilterAppSettingsBigCommerce (
              SettingsId uniqueidentifier NOT NULL PRIMARY KEY,
              Name nvarchar(256) NULL, Domain nvarchar(256) NULL, ClientId nvarchar(256) NULL, StoreId nvarchar(64) NULL,
              AccessToken nvarchar(256) NULL, WebDavUser nvarchar(256) NULL, WebDavToken nvarchar(256) NULL, WebDavPath nvarchar(512) NULL,
              DontLoadProductsFromSubCats bit NOT NULL DEFAULT 0, DontAddCatsToFilter bit NOT NULL DEFAULT 0,
              Logins nvarchar(max) NULL, FilterList nvarchar(max) NULL, UserId nvarchar(64) NULL, UserEmail nvarchar(256) NULL,
              CurrentStatus nvarchar(max) NULL, LastSync datetime NULL);
            """);
    }

    public async ValueTask DisposeAsync()
    {
        await _sql.DisposeAsync();
        await _pg.DisposeAsync();
    }

    public async Task SqlAsync(string sql)
    {
        await using var connection = new SqlConnection(SqlServer);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<T?> PgAsync<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(Postgres);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        var value = await command.ExecuteScalarAsync();
        return value is null or DBNull ? default : (T)value;
    }
}

/// <summary>
/// Whole runs, in order, on one pair of databases: the steps of a real cutover (check, copy, copy again, the old app keeps
/// changing things, the new service runs). Each test builds on the state the previous one left, so they live in one test.
/// </summary>
public sealed class TransferRunTests(TwoDatabases db) : IClassFixture<TwoDatabases>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<(int Code, string Output, string Error)> RunAsync(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var environment = new Dictionary<string, string?>
        {
            [Transfer.SqlServerSetting] = db.SqlServer,
            [Transfer.PostgresSetting] = db.Postgres,
        };
        var code = await Transfer.RunAsync(args, name => environment.GetValueOrDefault(name), output, error, Ct);
        return (code, output.ToString(), error.ToString());
    }

    [Fact]
    public async Task A_cutover_copies_each_store_once_keeps_the_new_runs_and_can_be_repeated()
    {
        // 1. Without the feed columns the tool stops and names the script.
        var (code, _, error) = await RunAsync();
        Assert.Equal(1, code);
        Assert.Contains("FilterAppSettingsFeedColumns.sql", error, StringComparison.Ordinal);

        await db.SqlAsync(FurnitureDatabase.FilterAppSettingsSql.AddFeedColumns);
        await db.SqlAsync("""
            INSERT INTO FilterAppSettingsBigCommerce (SettingsId, StoreId, Name, Domain, ClientId, AccessToken, WebDavUser, WebDavToken, WebDavPath,
              DontAddCatsToFilter, Logins, FilterList, UserId, UserEmail, CurrentStatus, LastSync, SkipCategories, LegacyFiles, LastRunReport) VALUES
            ('11111111-1111-1111-1111-111111111111', 'abc123', 'Shop A', 'a.example', 'client-1', 'token-a', 'dav-a', 'davtok-a', 'https://a.example/dav',
              1, 'owner@a.example', '', '7', 'owner@a.example', '', '2026-12-17T10:00:00', '/sale/', 0, '{"Ok":true}'),
            ('22222222-2222-2222-2222-222222222222', 'abc123', 'Shop A (old duplicate)', 'a.example', 'client-1', 'token-old', '', '', '',
              0, '', '', '', '', '', NULL, NULL, 1, NULL),
            ('33333333-3333-3333-3333-333333333333', 'def456', 'Shop B', 'b.example', 'client-1', 'token-b', 'dav-b', 'davtok-b', 'https://b.example/dav',
              0, 'owner@b.example', '', '8', 'owner@b.example', NULL, NULL, NULL, 1, NULL);
            """);

        // 2. A dry run plans and writes nothing; the duplicate the generator never used is left out.
        (code, var output, _) = await RunAsync();
        Assert.Equal(0, code);
        Assert.Contains("1 older duplicate row(s) left out", output, StringComparison.Ordinal);
        Assert.Contains("To insert: 2", output, StringComparison.Ordinal);
        Assert.Contains("Dry run", output, StringComparison.Ordinal);
        Assert.DoesNotContain("token-a", output, StringComparison.Ordinal);
        Assert.Equal(0L, await db.PgAsync<long>("SELECT count(*) FROM filters.store"));

        // 3. --apply copies the preferred row of each store, every column.
        (code, output, _) = await RunAsync("--apply");
        Assert.Equal(0, code);
        Assert.Contains("Inserted: 2", output, StringComparison.Ordinal);
        Assert.Equal("token-a", await db.PgAsync<string>("SELECT access_token FROM filters.store WHERE store_id = 'abc123'"));
        Assert.Equal("/sale/", await db.PgAsync<string>("SELECT skip_categories FROM filters.store WHERE store_id = 'abc123'"));
        Assert.False(await db.PgAsync<bool>("SELECT legacy_files FROM filters.store WHERE store_id = 'abc123'"));
        Assert.True(await db.PgAsync<bool>("SELECT dont_add_cats_to_filter FROM filters.store WHERE store_id = 'abc123'"));
        Assert.Equal(new DateTime(2026, 12, 17, 10, 0, 0), await db.PgAsync<DateTime>("SELECT last_sync FROM filters.store WHERE store_id = 'abc123'"));

        // 4. Running again changes nothing.
        (code, output, _) = await RunAsync("--apply");
        Assert.Equal(0, code);
        Assert.Contains("Unchanged: 2", output, StringComparison.Ordinal);

        // 5. The new service runs on PostgreSQL; the old app reinstalls store B and uninstalls nothing yet.
        await db.PgAsync<object>("UPDATE filters.store SET last_sync = '2026-12-18 09:00', current_status = '' WHERE store_id = 'def456'");
        await db.SqlAsync("UPDATE FilterAppSettingsBigCommerce SET AccessToken = 'token-b2', CurrentStatus = 'stale' WHERE StoreId = 'def456'");
        (code, output, _) = await RunAsync("--apply");
        Assert.Contains("Updated: 1 (def456)", output, StringComparison.Ordinal);
        Assert.Equal("token-b2", await db.PgAsync<string>("SELECT access_token FROM filters.store WHERE store_id = 'def456'"));
        Assert.Equal(new DateTime(2026, 12, 18, 9, 0, 0), await db.PgAsync<DateTime>("SELECT last_sync FROM filters.store WHERE store_id = 'def456'"));
        Assert.Equal("", await db.PgAsync<string>("SELECT current_status FROM filters.store WHERE store_id = 'def456'"));

        // 6. Store A is uninstalled in the old app: kept by default, removed with --delete-missing.
        await db.SqlAsync("DELETE FROM FilterAppSettingsBigCommerce WHERE StoreId = 'abc123'");
        (_, output, _) = await RunAsync("--apply");
        Assert.DoesNotContain("Deleted", output, StringComparison.Ordinal);
        Assert.Equal(2L, await db.PgAsync<long>("SELECT count(*) FROM filters.store"));
        (_, output, _) = await RunAsync("--apply", "--delete-missing");
        Assert.Contains("Deleted: 1 (abc123)", output, StringComparison.Ordinal);
        Assert.Equal(1L, await db.PgAsync<long>("SELECT count(*) FROM filters.store"));
    }

    [Fact]
    public async Task Without_both_connection_strings_nothing_runs()
    {
        using var error = new StringWriter();
        var code = await Transfer.RunAsync([], _ => null, TextWriter.Null, error, Ct);
        Assert.Equal(2, code);
        Assert.Contains(Transfer.PostgresSetting, error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_unknown_option_runs_nothing()
    {
        var (code, _, error) = await RunAsync("--force");
        Assert.Equal(2, code);
        Assert.Contains("--force", error, StringComparison.Ordinal);
    }
}
