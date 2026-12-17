using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Filters;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Infrastructure.Legacy;
using Microsoft.Extensions.DependencyInjection;

namespace FurnitureWorker.Infrastructure;

public static class DependencyInjection
{
    /// <summary>The legacy job code behind the application's ports.</summary>
    public static IServiceCollection AddWorkerInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IJobBodies, LegacyJobBodies>();
        services.AddSingleton<ISkuBoxSource, LegacySkuBoxSource>();
        services.AddSingleton<IFilterStoreSource, LegacyFilterStores>();
        services.AddSingleton<IFilterFeed, LegacyFilterFeed>();
        return services;
    }
}
