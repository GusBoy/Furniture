using System.Net;
using System.Text;
using FurnitureCommon;
using Furniture.FilterStore;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Application.Work;
using FurnitureWorker.Hosting;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FurnitureWorker.Filters.Tests;

/// <summary>
/// The real filter-only host. No job time is set, so no legacy code runs; the store records are in the test PostgreSQL, read with
/// the service's own role.
/// </summary>
public sealed class FilterHostFactory(FilterDatabase db) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Filters", db.Worker);
        builder.UseSetting("Worker:ClientKey", "key-1");
        builder.UseSetting("Worker:ApiUrl", "");
        builder.UseSetting("Worker:RunOnStart", "");
        builder.UseSetting("Worker:RequireLegacyConfig", "false");
    }
}

public sealed class FilterHostTests(FilterHostFactory factory, FilterDatabase db) : IClassFixture<FilterHostFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void The_only_job_is_StartFilter() =>
        Assert.Equal(["StartFilter"], factory.Services.GetRequiredService<IJobBodies>().Names);

    [Fact]
    public void Nothing_but_StartFilter_is_scheduled() =>
        Assert.Equal(["StartFilter"], StartupPlan.Create(null, factory.Services.GetRequiredService<IJobBodies>().Names).Schedule.Select(j => j.Name));

    [Fact]
    public void Asking_for_a_furniture_job_runs_nothing() =>
        Assert.Equal(["FillComplexSku"], StartupPlan.Create("FillComplexSku", factory.Services.GetRequiredService<IJobBodies>().Names).Unknown);

    [Fact]
    public void It_is_its_own_host_with_its_own_settings_file()
    {
        var parts = factory.Services.GetRequiredService<WorkerHostParts>();
        Assert.Equal("FurnitureFilterWorker", parts.DefaultServiceName);
        Assert.Equal("FurnitureWorker.FilterHost.dll.config", parts.ConfigFileName);
        Assert.False(parts.ServesBoxes);
    }

    [Fact]
    public void It_is_a_plain_host_for_Linux_and_Docker_not_a_Windows_service() =>
        Assert.False(factory.Services.GetRequiredService<WorkerHostParts>().WindowsService);

    [Fact]
    public async Task Health_is_up_and_ready_without_a_box_cache()
    {
        using var client = factory.CreateClient();
        using var live = await client.GetAsync(new Uri("/health", UriKind.Relative), Ct);
        using var ready = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
    }

    [Fact]
    public async Task GetBoxes_is_not_served()
    {
        using var client = factory.CreateClient();
        using var body = new StringContent("""["A1"]""", Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(new Uri("/api/Work/GetBoxes", UriKind.Relative), body, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/Work/StatusFilter")]
    [InlineData("/api/Work/GetFilterDomains")]
    [InlineData("/api/Work/RunFilter/store1")]
    public async Task The_filter_routes_are_served_and_need_the_key(string path)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(path, UriKind.Relative));
        request.Headers.Add(WorkEndpoints.ClientIdHeader, "wrong");
        request.Headers.Add(WorkEndpoints.LoginHeader, "owner@example.com");
        using var response = await client.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("\"" + WorkMessages.AccessDenied + "\"", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public void The_store_records_come_from_PostgreSQL_not_SQL_Server() =>
        Assert.IsType<PostgresFilterStore>(factory.Services.GetRequiredService<IFilterSettingsStore>());

    [Fact]
    public void It_needs_no_SQL_Server_connection_in_the_legacy_config_file() =>
        Assert.False(factory.Services.GetRequiredService<WorkerHostParts>().UsesLegacyDatabase);

    [Fact]
    public async Task GetFilterDomains_lists_the_stores_of_the_login_from_PostgreSQL()
    {
        var store = "s" + Guid.NewGuid().ToString("N")[..10];
        await db.ExecAsync($"""
            INSERT INTO filters.store (settings_id, store_id, name, domain, web_dav_path, logins, dont_add_cats_to_filter)
            VALUES (gen_random_uuid(), '{store}', 'Sandbox Store', 'sandbox.example', 'https://sandbox.example/dav', 'pg-owner@example.com', true);
            """);

        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/Work/GetFilterDomains", UriKind.Relative));
        request.Headers.Add(WorkEndpoints.ClientIdHeader, "key-1");
        request.Headers.Add(WorkEndpoints.LoginHeader, "pg-owner@example.com");
        using var response = await client.SendAsync(request, Ct);
        var body = await response.Content.ReadAsStringAsync(Ct);

        Assert.Contains("\"" + store + "\"", body, StringComparison.Ordinal);
        Assert.Contains("Sandbox Store", body, StringComparison.Ordinal);
        Assert.Contains("https://sandbox.example/dav", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_service_can_write_the_run_result_but_not_change_a_stores_token()
    {
        var store = "s" + Guid.NewGuid().ToString("N")[..10];
        await db.ExecAsync($"INSERT INTO filters.store (settings_id, store_id, access_token) VALUES (gen_random_uuid(), '{store}', 'token-1');");
        var records = factory.Services.GetRequiredService<IFilterSettingsStore>();
        var row = (await records.GetAllAsync()).Single(r => r.StoreId == store);

        await records.UpdateFeedRunAsync(row.SettingsId, "", "{}", true, new DateTime(2026, 12, 18, 10, 0, 0));

        Assert.Equal(new DateTime(2026, 12, 18, 10, 0, 0), (await records.GetAllAsync()).Single(r => r.StoreId == store).LastSync);
        var denied = await Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
            db.ExecAsync($"UPDATE filters.store SET access_token = 'x' WHERE store_id = '{store}'", db.Worker));
        Assert.Equal(Npgsql.PostgresErrorCodes.InsufficientPrivilege, denied.SqlState);
    }
}

/// <summary>The migrate command and the start without a connection string (no host is built for these).</summary>
public sealed class FilterStoreCommandTests(FilterDatabase db)
{
    private static Microsoft.Extensions.Configuration.IConfiguration Config(params (string Key, string? Value)[] values) =>
        new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>(v.Key, v.Value))).Build();

    [Fact]
    public async Task Migrate_reports_an_up_to_date_schema_and_changes_nothing()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var code = await FurnitureWorker.FilterHost.FilterStoreHosting.MigrateAsync(
            ["migrate"], Config(("ConnectionStrings:FiltersOwner", db.Superuser)), output, error);

        Assert.Equal(0, code);
        Assert.Equal("Schema filters is up to date.", output.ToString().Trim());
        Assert.DoesNotContain("Password", output.ToString() + error.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Migrate_without_the_owner_login_stops_with_the_setting_name()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var code = await FurnitureWorker.FilterHost.FilterStoreHosting.MigrateAsync(["migrate"], Config(), output, error);

        Assert.Equal(2, code);
        Assert.Contains("ConnectionStrings:FiltersOwner", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Other_command_lines_are_not_the_migrate_command() =>
        Assert.Null(await FurnitureWorker.FilterHost.FilterStoreHosting.MigrateAsync(
            ["StartFilter"], Config(), TextWriter.Null, TextWriter.Null));

    [Fact]
    public void The_service_does_not_start_without_ConnectionStrings_Filters()
    {
        var builder = Microsoft.AspNetCore.Builder.WebApplication.CreateBuilder();
        var ex = Assert.Throws<InvalidOperationException>(() => FurnitureWorker.FilterHost.FilterStoreHosting.AddFilterStore(builder));
        Assert.Contains("ConnectionStrings__Filters", ex.Message, StringComparison.Ordinal);
    }
}
