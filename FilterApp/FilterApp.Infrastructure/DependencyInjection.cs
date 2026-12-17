using FilterApp.Application.Abstractions;
using FilterApp.Infrastructure.BigCommerce;
using FilterApp.Infrastructure.Health;
using FilterApp.Infrastructure.Notifications;
using FilterApp.Infrastructure.Options;
using FilterApp.Infrastructure.Security;
using FilterApp.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FilterApp.Infrastructure;

public static class DependencyInjection
{
    /// <summary>The adapters, their options (validated at start-up, so a missing key stops the app instead of a request) and health checks.</summary>
    public static IServiceCollection AddFilterAppInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BigCommerceOptions>().Bind(configuration.GetSection(BigCommerceOptions.Section)).ValidateDataAnnotations().ValidateOnStart();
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
        services.AddSingleton<ISignedPayloadVerifier, SignedPayloadVerifier>();
        services.AddSingleton<IAppInstalledNotifier, SmtpAppInstalledNotifier>();
        services.AddHttpClient<IBigCommerceOAuthClient, BigCommerceOAuthClient>((sp, http) =>
            http.Timeout = TimeSpan.FromSeconds(sp.GetRequiredService<IOptions<BigCommerceOptions>>().Value.ApiTimeoutSeconds));

        services.AddHealthChecks()
            .AddCheck<StoreRepositoryHealthCheck>("database", tags: ["ready"])
            .AddCheck<SettingsStorageHealthCheck>("settings-storage", tags: ["ready"]);

        return services;
    }
}
