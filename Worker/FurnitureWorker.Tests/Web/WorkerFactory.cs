using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Filters;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FurnitureWorker.Tests.Web;

/// <summary>The real worker host (settings, options validation, hosted services, routes, health) over in-memory doubles.</summary>
public sealed class WorkerFactory : WebApplicationFactory<Program>
{
    public const string Key = "key-1";
    public const string Login = "owner@example.com";

    public RecordingBodies Bodies { get; } = new();

    public InMemorySkuBoxSource Boxes { get; } = new();

    public InMemoryFilterStores Stores { get; } = new();

    public GatedFilterFeed Feed { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Worker:ClientKey", Key);
        builder.UseSetting("Worker:ApiUrl", "");
        builder.UseSetting("Worker:RunOnStart", "");
        builder.UseSetting("Worker:RequireLegacyConfig", "false");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IJobBodies>();
            services.RemoveAll<ISkuBoxSource>();
            services.RemoveAll<IFilterStoreSource>();
            services.RemoveAll<IFilterFeed>();
            services.AddSingleton<IJobBodies>(Bodies);
            services.AddSingleton<ISkuBoxSource>(Boxes);
            services.AddSingleton<IFilterStoreSource>(Stores);
            services.AddSingleton<IFilterFeed>(Feed);
        });
    }

    public override async ValueTask DisposeAsync()
    {
        Feed.FinishAll();
        await base.DisposeAsync();
    }

    protected override void Dispose(bool disposing)
    {
        Feed.FinishAll();
        base.Dispose(disposing);
    }
}
