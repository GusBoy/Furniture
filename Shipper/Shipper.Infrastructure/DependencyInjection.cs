using BigCommerce.Apps;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shipper.Application.Freight;
using Shipper.Application.Install;
using Shipper.Application.Options;
using Shipper.Application.Products;
using Shipper.Application.Rates;
using Shipper.Application.Shipments;
using Shipper.Infrastructure.BigCommerce;
using Shipper.Infrastructure.Catalog;
using Shipper.Infrastructure.FreightClub;
using Shipper.Infrastructure.Health;
using Shipper.Infrastructure.Options;
using Shipper.Infrastructure.Storage;

namespace Shipper.Infrastructure;

public static class DependencyInjection
{
    /// <summary>The adapters of the configured site: FreightClub, the box catalog or the product files, the install store.</summary>
    public static IServiceCollection AddShipperInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddBigCommerceAppAuth(configuration);

        // Validated at start-up, so a missing key stops the app instead of failing a shopper's checkout.
        services.AddOptions<ShipperOptions>().Bind(configuration.GetSection(ShipperOptions.Section)).ValidateOnStart();
        services.AddOptions<FreightClubOptions>().Bind(configuration.GetSection(FreightClubOptions.Section)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<CatalogServiceOptions>().Bind(configuration.GetSection(CatalogServiceOptions.Section)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<StorageOptions>().Bind(configuration.GetSection(StorageOptions.Section));
        services.AddOptions<BigCommerceApiOptions>().Bind(configuration.GetSection(BigCommerceApiOptions.Section)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<DatabaseOptions>().Configure(o => o.ConnectionString = configuration.GetConnectionString("Shipper") ?? string.Empty);

        services.AddSingleton(sp => new SqlConnectionFactory(sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString));

        // FreightClub gets its own maxTime plus a margin; no retries, because a rate request already waits on the shopper.
        services.AddHttpClient<IFreightRateService, FreightClubRateService>((sp, http) =>
            http.Timeout = TimeSpan.FromSeconds(sp.GetRequiredService<IOptions<FreightClubOptions>>().Value.MaxTimeSeconds + 10));

        services.AddHttpClient<FurnitureServiceBoxCatalog>((sp, http) =>
            http.Timeout = TimeSpan.FromSeconds(sp.GetRequiredService<IOptions<CatalogServiceOptions>>().Value.TimeoutSeconds));
        services.AddSingleton<SqlBoxCatalog>();
        services.AddScoped<IBoxCatalog>(sp => new FallbackBoxCatalog(
            sp.GetRequiredService<FurnitureServiceBoxCatalog>(),
            sp.GetRequiredService<SqlBoxCatalog>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<FallbackBoxCatalog>>()));

        services.AddHttpClient<BigCommerceStoreApi>((sp, http) =>
        {
            var api = sp.GetRequiredService<IOptions<BigCommerceApiOptions>>().Value;
            http.BaseAddress = new Uri(api.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute);
            http.Timeout = TimeSpan.FromSeconds(api.TimeoutSeconds);
        });
        services.AddScoped<ICarrierConnector>(sp => sp.GetRequiredService<BigCommerceStoreApi>());
        services.AddScoped<IBigCommerceCatalog>(sp => sp.GetRequiredService<BigCommerceStoreApi>());

        services.AddSingleton<IStoreProductCatalog, FileStoreProductCatalog>();
        services.AddSingleton<ILocalDeliveryZones, ZipListFile>();
        services.AddSingleton<SqlInstallationStore>();
        services.AddSingleton<FileInstallationStore>();
        services.AddSingleton<IInstallationStore>(sp => sp.GetRequiredService<IOptions<ShipperOptions>>().Value.Installations switch
        {
            InstallationStorage.Files => sp.GetRequiredService<FileInstallationStore>(),
            _ => sp.GetRequiredService<SqlInstallationStore>(),
        });

        // Liveness (/health) runs no check; readiness (/health/ready) checks where this site keeps its data.
        var site = configuration.GetSection(ShipperOptions.Section).Get<ShipperOptions>() ?? new ShipperOptions();
        var health = services.AddHealthChecks();
        if (site.Installations == InstallationStorage.Database || site.Shipment == ShipmentSource.CatalogBoxes)
        {
            health.AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);
        }

        if (site.Installations == InstallationStorage.Files || site.Shipment == ShipmentSource.StoreProducts)
        {
            health.AddCheck<DataFolderHealthCheck>("data-folder", tags: ["ready"]);
        }

        return services;
    }
}
