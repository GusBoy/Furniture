using BigCommerce.Apps;
using FilterApp.Application.Abstractions;
using FilterApp.Infrastructure.Analytics;
using FilterApp.Infrastructure.BigCommerce;
using FilterApp.Infrastructure.Health;
using FilterApp.Infrastructure.Notifications;
using FilterApp.Infrastructure.Options;
using FilterApp.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace FilterApp.Infrastructure;

public static class DependencyInjection
{
    /// <summary>The adapters, their options (validated at start-up, so a missing key stops the app instead of a request) and health checks.</summary>
    public static IServiceCollection AddFilterAppInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddBigCommerceAppAuth(configuration);
        services.AddOptions<StorageOptions>().Bind(configuration.GetSection(StorageOptions.Section)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<SmtpOptions>().Bind(configuration.GetSection(SmtpOptions.Section)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<FilterScriptOptions>().Bind(configuration.GetSection(FilterScriptOptions.Section));
        services.AddOptions<DatabaseOptions>()
            .Configure(o => o.ConnectionString = configuration.GetConnectionString("FilterApp") ?? string.Empty)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(sp => new SqlConnectionFactory(sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString));
        services.AddSingleton<IStoreRepository, SqlStoreRepository>();
        services.AddSingleton<FileStoreSettingsStore>();
        services.AddSingleton<IStoreSettingsStore>(sp => sp.GetRequiredService<FileStoreSettingsStore>());
        services.AddSingleton<IStorefrontSetup, BigCommerceStorefrontSetup>();
        services.AddSingleton<IAppInstalledNotifier, SmtpAppInstalledNotifier>();
        AddAdminEvents(services, configuration);

        services.AddHealthChecks()
            .AddCheck<StoreRepositoryHealthCheck>("database", tags: ["ready"])
            .AddCheck<SettingsStorageHealthCheck>("settings-storage", tags: ["ready"]);

        return services;
    }

    /// <summary>
    /// The admin events (task 5.4.0): sent in the background when the "Analytics" section has an https …/e address and a
    /// server key; otherwise nothing is sent and the use cases keep the no-op from the Application layer.
    /// </summary>
    private static void AddAdminEvents(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(AnalyticsOptions.Section);
        services.AddOptions<AnalyticsOptions>().Bind(section);
        if (!(section.Get<AnalyticsOptions>()?.IsConfigured ?? false))
        {
            return;
        }

        services.AddSingleton<IStoreDomains, BigCommerceStoreDomains>();
        // One long-lived client; the pooled connections are renewed so DNS changes of the ingest are picked up.
        services.AddSingleton(sp => ActivatorUtilities.CreateInstance<HttpAdminEvents>(
            sp, new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) })));
        services.Replace(ServiceDescriptor.Singleton<IAdminEvents>(sp => sp.GetRequiredService<HttpAdminEvents>()));
        services.AddSingleton<IHostedService>(sp => sp.GetRequiredService<HttpAdminEvents>());
    }
}
