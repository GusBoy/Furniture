using Npgsql;
using OrangeFilters.Analytics.Data;
using Reqnroll;
using Testcontainers.PostgreSql;

namespace OrangeFilters.Analytics.Specs.Support;

/// <summary>
/// One PostgreSQL 17 in a container per run (design, decision 16), migrated once with the real migrations. The service logs in as
/// of_ingest (a member of analytics_app), the partition job as of_jobs (analytics_jobs) and the panel's screens as of_read
/// (analytics_read) and the console as of_console (analytics_admin), as in production; only the steps use the
/// superuser. Between scenarios the tables are emptied and the month partitions dropped.
/// </summary>
[Binding]
public static class Database
{
    private const string Password = "spec-only";
    private static PostgreSqlContainer? _container;

    public static PostgreSqlContainer Container => _container ?? throw new InvalidOperationException("PostgreSQL is not started");

    public static string Superuser => Container.GetConnectionString();

    public static string As(string login) => new NpgsqlConnectionStringBuilder(Superuser)
    {
        Username = login, Password = Password, Timeout = 2, CommandTimeout = 3, Pooling = true,
    }.ConnectionString;

    [BeforeTestRun]
    public static async Task StartAsync()
    {
        _container = new PostgreSqlBuilder(Environment.GetEnvironmentVariable("ANALYTICS_SPECS_PG_IMAGE") ?? "postgres:17-alpine")
            .WithCommand("-c", "max_connections=300") // every world keeps its own pools
            .Build();
        await _container.StartAsync();
        await AnalyticsMigrator.MigrateAsync(Superuser);
        await ExecAsync($"""
            CREATE ROLE of_ingest LOGIN PASSWORD '{Password}' IN ROLE analytics_app;
            CREATE ROLE of_jobs LOGIN PASSWORD '{Password}' IN ROLE analytics_jobs;
            CREATE ROLE of_read LOGIN PASSWORD '{Password}' IN ROLE analytics_read;
            CREATE ROLE of_console LOGIN PASSWORD '{Password}' IN ROLE analytics_admin;
            CREATE ROLE of_modes LOGIN PASSWORD '{Password}' IN ROLE analytics_modes;
            """);
    }

    [AfterTestRun]
    public static async Task StopAsync()
    {
        if (_container is not null) await _container.DisposeAsync();
    }

    public static async Task ResetAsync()
    {
        await ExecAsync("""
            DO $$ DECLARE p text; BEGIN
              FOR p IN SELECT c.relname FROM pg_inherits i JOIN pg_class c ON c.oid = i.inhrelid JOIN pg_class t ON t.oid = i.inhparent
                       JOIN pg_namespace n ON n.oid = t.relnamespace
                       WHERE n.nspname = 'analytics' AND t.relname = 'event' AND c.relname <> 'event_default'
              LOOP EXECUTE format('DROP TABLE analytics.%I', p); END LOOP;
            END $$;
            TRUNCATE analytics.event, analytics.store, analytics.job_run, analytics.daily_store, analytics.daily_facet, analytics.daily_search,
              analytics.daily_zero, analytics.admin_event, analytics.settings_history, analytics.audit_log, analytics.category, analytics.client_note, analytics.client_tag, analytics.mode_request, analytics.catalog, analytics.client_profile,
              analytics.console_users, analytics.console_roles, analytics.console_userroles, analytics.console_userclaims,
              analytics.console_roleclaims, analytics.console_userlogins, analytics.console_usertokens, analytics.console_userpasskeys RESTART IDENTITY CASCADE;
            """);
        NpgsqlConnection.ClearAllPools();
    }

    public static async Task ExecAsync(string sql, string? connectionString = null)
    {
        await using var connection = new NpgsqlConnection(connectionString ?? Superuser);
        await connection.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, connection);
        await cmd.ExecuteNonQueryAsync();
    }

    public static async Task<T> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(Superuser);
        await connection.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters) cmd.Parameters.AddWithValue(name, value);
        return (T)(await cmd.ExecuteScalarAsync())!;
    }

    public static async Task<List<string>> ColumnAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Superuser);
        await connection.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, connection);
        var list = new List<string>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync()) list.Add(reader.IsDBNull(0) ? "" : reader.GetValue(0).ToString()!);
        return list;
    }
}
