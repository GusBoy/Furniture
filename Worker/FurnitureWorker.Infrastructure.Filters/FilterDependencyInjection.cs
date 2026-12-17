using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Filters;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Infrastructure.Legacy;
using Microsoft.Extensions.DependencyInjection;

namespace FurnitureWorker.Infrastructure;

public static class FilterDependencyInjection
{
    /// <summary>The filter ports (store list, feed run) over the legacy filter code. Both the full and the filter-only worker use them.</summary>
    public static IServiceCollection AddWorkerFilterAdapters(this IServiceCollection services)
    {
        services.AddSingleton<IFilterStoreSource, LegacyFilterStores>();
        services.AddSingleton<IFilterFeed, LegacyFilterFeed>();
        return services;
    }

    /// <summary>The filter-only worker: the filter ports, StartFilter as the only job, no boxes.</summary>
    public static IServiceCollection AddWorkerFilterInfrastructure(this IServiceCollection services)
    {
        services.AddWorkerFilterAdapters();
        services.AddSingleton<IJobBodies, FilterJobBodies>();
        services.AddSingleton<ISkuBoxSource, NoSkuBoxes>();
        return services;
    }
}
