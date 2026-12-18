using BigCommerce.Apps;
using FilterApp.Application.Abstractions;
using FilterApp.Infrastructure.BigCommerce;
using FilterApp.Infrastructure.Health;
using FilterApp.Infrastructure.Notifications;
using FilterApp.Infrastructure.Options;
using FilterApp.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Furniture.FilterStore;
using Npgsql;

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
            .Configure(o =>
            {
                o.PostgresConnectionString = configuration.GetConnectionString("Filters") ?? string.Empty;
                o.ConnectionString = configuration.GetConnectionString("FilterApp") ?? string.Empty;
            })
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // PostgreSQL (schema filters, AD-F6) when ConnectionStrings:Filters is set; SQL Server only until the cutover.
        services.AddSingleton(sp => NpgsqlDataSource.Create(sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.PostgresConnectionString));
        services.AddSingleton(sp => new PostgresFilterStore(sp.GetRequiredService<NpgsqlDataSource>()));
        services.AddSingleton(sp => new SqlConnectionFactory(sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString));
        services.AddSingleton<IStoreRepository>(sp => sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.UsesPostgres
            ? new PostgresStoreRepository(sp.GetRequiredService<PostgresFilterStore>())
            : new SqlStoreRepository(sp.GetRequiredService<SqlConnectionFactory>()));
        services.AddSingleton<FileStoreSettingsStore>();
        services.AddSingleton<IStoreSettingsStore>(sp => sp.GetRequiredService<FileStoreSettingsStore>());
        services.AddSingleton<IStorefrontSetup, BigCommerceStorefrontSetup>();
        services.AddSingleton<IAppInstalledNotifier, SmtpAppInstalledNotifier>();

        services.AddHealthChecks()
            .AddCheck<StoreRepositoryHealthCheck>("database", tags: ["ready"])
            .AddCheck<SettingsStorageHealthCheck>("settings-storage", tags: ["ready"]);

        return services;
    }
}
