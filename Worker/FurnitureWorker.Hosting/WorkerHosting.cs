using FurnitureWorker.Application;
using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Options;
using FurnitureWorker.Infrastructure.Legacy;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NLog.Web;

namespace FurnitureWorker.Hosting;

/// <summary>The wiring of the worker host: settings, logging, Windows service, Kestrel address, jobs, Work API, health.</summary>
public static class WorkerHosting
{
    public static WebApplicationBuilder AddFurnitureWorker(this WebApplicationBuilder builder, WorkerHostParts parts)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(parts);
        builder.Services.AddSingleton(parts);

        // The old app.config keys (ServiceApiUrl, SecretKeyToRunFurnitureService, RunActionOnStart, the job times) count
        // as settings, above appsettings*.json and below environment variables and the command line.
        LegacySettingsSource.Insert(builder.Configuration, LegacyConfigFile.DefaultPath);

        builder.Logging.ClearProviders();
        builder.Host.UseNLog();

        var workerSection = builder.Configuration.GetSection(WorkerOptions.Section);
        if (parts.WindowsService)
        {
            builder.Services.AddWindowsService(o => o.ServiceName = workerSection["ServiceName"] is { Length: > 0 } name ? name : parts.DefaultServiceName);
        }

        // Kestrel listens where the legacy self-host did (see ApiAddress).
        if (ApiAddress.ListenUrl(workerSection["ApiUrl"]) is { } listen)
        {
            builder.WebHost.UseUrls(listen);
        }

        builder.Services.AddOptions<WorkerOptions>().Bind(workerSection).ValidateOnStart();
        builder.Services.AddWorkerApplication();
        parts.AddJobs(builder.Services);

        // Order matters: the config check runs (and can stop the start) before any job.
        builder.Services.AddHostedService<LegacyConfigGate>();
        builder.Services.AddHostedService<WorkerService>();

        var health = builder.Services.AddHealthChecks()
            .AddCheck<LegacyConfigHealthCheck>("legacy-config", tags: ["ready"]);
        if (parts.ServesBoxes)
        {
            health.AddCheck<BoxCacheHealthCheck>("box-cache", tags: ["ready"]);
        }

        return builder;
    }

    public static WebApplication UseFurnitureWorker(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        LegacyLogBridge.Connect(app.Services.GetRequiredService<ILoggerFactory>());

        var options = app.Services.GetRequiredService<IOptions<WorkerOptions>>().Value;
        if (ApiAddress.PathBase(options.ApiUrl) is { } pathBase)
        {
            app.UsePathBase(pathBase);
        }

        app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });
        app.MapWorkApi(app.Services.GetRequiredService<WorkerHostParts>().ServesBoxes);
        return app;
    }
}

/// <summary>Ready once the legacy config file can be read by the job code.</summary>
internal sealed class LegacyConfigHealthCheck(IOptions<WorkerOptions> options, WorkerHostParts parts) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (!options.Value.RequireLegacyConfig)
        {
            return Task.FromResult(HealthCheckResult.Healthy("Legacy config not required"));
        }

        var problems = LegacyConfigFile.Problems(LegacyConfigFile.DefaultPath, parts.UsesLegacyDatabase);
        return Task.FromResult(problems.Count == 0
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy(string.Join("; ", problems)));
    }
}

/// <summary>Ready once the box cache is loaded (GetBoxes answers "Can not find domain" until then).</summary>
internal sealed class BoxCacheHealthCheck(SkuBoxCache boxes) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(boxes.IsLoaded
            ? HealthCheckResult.Healthy(boxes.Count + " SKUs")
            : HealthCheckResult.Unhealthy("Box cache not loaded yet"));
}
