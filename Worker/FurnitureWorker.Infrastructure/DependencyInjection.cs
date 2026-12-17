using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Infrastructure.Legacy;
using Microsoft.Extensions.DependencyInjection;

namespace FurnitureWorker.Infrastructure;

public static class DependencyInjection
{
    /// <summary>The legacy job code behind the application's ports.</summary>
    public static IServiceCollection AddWorkerInfrastructure(this IServiceCollection services)
    {
        services.AddWorkerFilterAdapters();
        services.AddSingleton<IJobBodies, LegacyJobBodies>();
        services.AddSingleton<ISkuBoxSource, LegacySkuBoxSource>();
        return services;
    }
}
