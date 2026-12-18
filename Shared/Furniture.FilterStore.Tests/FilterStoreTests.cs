using Npgsql;

namespace Furniture.FilterStore.Tests;

/// <summary>
/// The store records in schema <c>filters</c>: the same behaviour the filter service and the app had on SQL Server
/// (FilterAppSettingsSql), with the logins they get in production. Every test uses its own store ids.
/// </summary>
public sealed class FilterStoreTests(FilterDatabase db)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewStore() => "s" + Guid.NewGuid().ToString("N")[..10];

    [Fact]
    public async Task Migrations_make_schema_filters_owned_by_filters_owner_with_its_own_history()
    {
        Assert.Equal("filters_owner", await db.ScalarAsync<string>(
            "SELECT pg_get_userbyid(nspowner)::text FROM pg_namespace WHERE nspname = 'filters'"));
        Assert.Equal("20261218090000_Initial", await db.ScalarAsync<string>(
            "SELECT \"MigrationId\" FROM filters.__ef_migrations ORDER BY 1 LIMIT 1"));
        Assert.Empty(await FilterStoreMigrator.PendingAsync(db.Superuser, Ct));
    }

    [Fact]
    public async Task Migrating_again_changes_nothing()
    {
        await FilterStoreMigrator.MigrateAsync(db.Superuser, Ct);
        Assert.Equal(1L, await db.ScalarAsync<long>("SELECT count(*) FROM filters.__ef_migrations"));
    }

    [Fact]
    public async Task Schema_filters_lives_beside_schema_analytics_in_the_same_database()
    {
        // The analytics branch keeps its own history table in its own schema (analytics.__ef_migrations); neither sees the other's.
        await db.ExecAsync("""
            CREATE SCHEMA IF NOT EXISTS analytics;
            CREATE TABLE IF NOT EXISTS analytics.__ef_migrations ("MigrationId" varchar(150) PRIMARY KEY, "ProductVersion" varchar(32) NOT NULL);
            INSERT INTO analytics.__ef_migrations VALUES ('20261217000000_Initial', '10.0.4') ON CONFLICT DO NOTHING;
            """);

        Assert.Empty(await FilterStoreMigrator.PendingAsync(db.Superuser, Ct));
        Assert.Equal(0L, await db.ScalarAsync<long>(
            "SELECT count(*) FROM filters.__ef_migrations WHERE \"MigrationId\" LIKE '20261217%'"));
    }

    [Fact]
    public async Task The_worker_reads_each_store_once_last_synchronised_first_and_never_synchronised_last()
    {
        var never = NewStore();
        var older = NewStore();
        var newer = NewStore();
        await db.InsertAsync(never);
        await db.InsertAsync(older, "2026-12-01 10:00");
        await db.InsertAsync(newer, "2026-12-17 10:00");

        await using var source = db.DataSourceAs("of_filter_worker");
        var mine = (await new PostgresFilterStore(source).GetAllAsync(Ct)).Where(r => r.StoreId is { } s && (s == never || s == older || s == newer)).ToList();

        Assert.Equal([newer, older, never], mine.Select(r => r.StoreId));
        var first = mine[0];
        Assert.Equal("Store " + newer, first.Name);
        Assert.Equal("https://" + newer + ".example/dav", first.WebDavPath);
        Assert.Equal("a,b", first.Logins);
        Assert.True(first.LegacyFiles);
        Assert.False(first.DontAddCatsToFilter);
        Assert.Equal(new DateTime(2026, 12, 17, 10, 0, 0), first.LastSync);
        Assert.Null(mine[2].LastSync);
    }

    [Fact]
    public async Task A_failed_run_writes_status_and_report_and_keeps_the_last_successful_build()
    {
        var store = NewStore();
        await db.InsertAsync(store, "2026-12-01 10:00");
        await using var source = db.DataSourceAs("of_filter_worker");
        var records = new PostgresFilterStore(source);
        var id = (await records.FindAsync(store, Ct))!.SettingsId;

        await records.UpdateFeedRunAsync(id, "Filter data: 2 categories were not collected", """{"Ok":false}""", false, new DateTime(2026, 12, 18, 9, 0, 0), Ct);

        var row = (await records.FindAsync(store, Ct))!;
        Assert.Equal("Filter data: 2 categories were not collected", row.CurrentStatus);
        Assert.Equal("""{"Ok":false}""", row.LastRunReport);
        Assert.Equal(new DateTime(2026, 12, 1, 10, 0, 0), row.LastSync);
    }

    [Fact]
    public async Task A_successful_run_also_moves_the_last_successful_build()
    {
        var store = NewStore();
        await db.InsertAsync(store);
        await using var source = db.DataSourceAs("of_filter_worker");
        var records = new PostgresFilterStore(source);
        var id = (await records.FindAsync(store, Ct))!.SettingsId;

        await records.UpdateFeedRunAsync(id, "", """{"Ok":true}""", true, new DateTime(2026, 12, 18, 9, 30, 0, DateTimeKind.Local), Ct);

        var row = (await records.FindAsync(store, Ct))!;
        Assert.Equal("", row.CurrentStatus);
        Assert.Equal(new DateTime(2026, 12, 18, 9, 30, 0), row.LastSync);
    }

    [Fact]
    public async Task The_worker_login_cannot_change_tokens_add_or_remove_stores()
    {
        var store = NewStore();
        await db.InsertAsync(store);
        var worker = db.As("of_filter_worker");

        foreach (var sql in new[]
        {
            $"UPDATE filters.store SET access_token = 'stolen' WHERE store_id = '{store}'",
            $"INSERT INTO filters.store (settings_id, store_id) VALUES (gen_random_uuid(), '{NewStore()}')",
            $"DELETE FROM filters.store WHERE store_id = '{store}'",
        })
        {
            var ex = await Assert.ThrowsAsync<PostgresException>(() => db.ScalarAsync<object>(sql, worker));
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, ex.SqlState);
        }
    }

    [Fact]
    public async Task A_first_install_inserts_a_record_with_the_legacy_defaults()
    {
        var store = NewStore();
        await using var source = db.DataSourceAs("of_filter_app");
        var records = new PostgresFilterStore(source);

        var result = await records.SaveInstallAsync(new FilterStoreInstall(store, "client-1", "token-1", "42", "owner@example.com"), Ct);

        Assert.Equal(FilterStoreInstallResult.Inserted, result);
        var row = (await records.FindAsync(store, Ct))!;
        Assert.Equal("token-1", row.AccessToken);
        Assert.Equal("owner@example.com", row.UserEmail);
        Assert.Equal("", row.Name);
        Assert.Equal("", row.Logins);
        Assert.False(row.DontLoadProductsFromSubCats);
        Assert.True(row.LegacyFiles);
        Assert.Null(row.LastSync);
    }

    [Fact]
    public async Task A_repeated_install_with_the_same_token_is_unchanged_and_a_new_token_is_reported()
    {
        var store = NewStore();
        await using var source = db.DataSourceAs("of_filter_app");
        var records = new PostgresFilterStore(source);
        await records.SaveInstallAsync(new FilterStoreInstall(store, "client-1", "token-1", "42", "a@example.com"), Ct);

        Assert.Equal(FilterStoreInstallResult.Unchanged,
            await records.SaveInstallAsync(new FilterStoreInstall(store, "client-1", "token-1", "42", "a@example.com"), Ct));
        Assert.Equal(FilterStoreInstallResult.TokenChanged,
            await records.SaveInstallAsync(new FilterStoreInstall(store, "client-1", "token-2", "43", "b@example.com"), Ct));

        var row = (await records.FindAsync(store, Ct))!;
        Assert.Equal("token-2", row.AccessToken);
        Assert.Equal("43", row.UserId);
        Assert.Equal("b@example.com", row.UserEmail);
    }

    [Fact]
    public async Task A_reinstall_keeps_the_merchants_and_the_generators_columns_and_empty_values_replace_nothing()
    {
        var store = NewStore();
        await db.InsertAsync(store, "2026-12-01 10:00", extra: "current_status='Filter data: x'");
        await using var source = db.DataSourceAs("of_filter_app");
        var records = new PostgresFilterStore(source);

        await records.SaveInstallAsync(new FilterStoreInstall(store, "client-2", "token-9", "7", "new@example.com") { Domain = "new.example" }, Ct);

        var row = (await records.FindAsync(store, Ct))!;
        Assert.Equal("Store " + store, row.Name);
        Assert.Equal("new.example", row.Domain);
        Assert.Equal("https://" + store + ".example/dav", row.WebDavPath);
        Assert.Equal("dav-token", row.WebDavToken);
        Assert.Equal("a,b", row.Logins);
        Assert.Equal("Filter data: x", row.CurrentStatus);
        Assert.Equal(new DateTime(2026, 12, 1, 10, 0, 0), row.LastSync);
        Assert.Equal("client-2", row.ClientId);
    }

    [Fact]
    public async Task Install_callbacks_of_one_store_at_the_same_time_make_one_record()
    {
        var store = NewStore();
        await using var source = db.DataSourceAs("of_filter_app");
        var records = new PostgresFilterStore(source);

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            records.SaveInstallAsync(new FilterStoreInstall(store, "client-1", "token-1", "42", "a@example.com"), Ct)));

        Assert.Single(results, r => r == FilterStoreInstallResult.Inserted);
        Assert.All(results.Where(r => r != FilterStoreInstallResult.Inserted), r => Assert.Equal(FilterStoreInstallResult.Unchanged, r));
        Assert.Equal(1L, await db.ScalarAsync<long>($"SELECT count(*) FROM filters.store WHERE store_id = '{store}'"));
    }

    [Fact]
    public async Task An_uninstall_deletes_the_record()
    {
        var store = NewStore();
        await db.InsertAsync(store);
        await using var source = db.DataSourceAs("of_filter_app");
        var records = new PostgresFilterStore(source);

        await records.DeleteAsync(store, Ct);

        Assert.Null(await records.FindAsync(store, Ct));
    }

    [Fact]
    public async Task Other_schemas_read_only_the_store_contacts_and_never_a_token()
    {
        var store = NewStore();
        await db.InsertAsync(store);
        var contacts = db.As("of_contacts");

        Assert.Equal("owner@" + store + ".example",
            await db.ScalarAsync<string>($"SELECT user_email FROM filters.store WHERE store_id = '{store}'", contacts));
        var ex = await Assert.ThrowsAsync<PostgresException>(() =>
            db.ScalarAsync<string>($"SELECT access_token FROM filters.store WHERE store_id = '{store}'", contacts));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, ex.SqlState);
    }

    [Fact]
    public async Task Each_login_passes_the_health_check()
    {
        foreach (var login in new[] { "of_filter_worker", "of_filter_app" })
        {
            await using var source = db.DataSourceAs(login);
            Assert.True(await new PostgresFilterStore(source).PingAsync(Ct));
        }
    }
}
