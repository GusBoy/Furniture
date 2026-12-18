using System.Net;
using System.Text;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Application.Work;
using FurnitureWorker.Hosting;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FurnitureWorker.Filters.Tests;

/// <summary>The real filter-only host. No job time is set, so no legacy code runs; the store list is never read.</summary>
public sealed class FilterHostFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Worker:ClientKey", "key-1");
        builder.UseSetting("Worker:ApiUrl", "");
        builder.UseSetting("Worker:RunOnStart", "");
        builder.UseSetting("Worker:RequireLegacyConfig", "false");
    }
}

public sealed class FilterHostTests(FilterHostFactory factory) : IClassFixture<FilterHostFactory>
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
}
