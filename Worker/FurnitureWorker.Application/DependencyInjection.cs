using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Application.Options;
using FurnitureWorker.Application.Work;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace FurnitureWorker.Application;

public static class DependencyInjection
{
    /// <summary>The scheduling, the box cache and the Work API. The host adds the bodies and the database adapters.</summary>
    public static IServiceCollection AddWorkerApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IValidateOptions<WorkerOptions>, WorkerOptionsValidator>();
        services.AddSingleton<JobRunner>();
        services.AddSingleton<JobScheduler>();
        services.AddSingleton<SkuBoxCache>();
        services.AddSingleton<WorkerOrchestrator>();
        services.AddSingleton<WorkApi>();
        return services;
    }
}
