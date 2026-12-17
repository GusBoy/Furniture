using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Shipper.Application.Install;
using Shipper.Application.Options;
using Shipper.Application.Products;
using Shipper.Application.Rates;
using Shipper.Application.Shipments;

namespace Shipper.Application;

public static class DependencyInjection
{
    /// <summary>The use cases and the shipment builder of the configured site (<see cref="ShipperOptions.Shipment"/>).</summary>
    public static IServiceCollection AddShipperApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IValidateOptions<ShipperOptions>, ShipperOptionsValidator>();
        services.AddSingleton<DispatchClock>();
        services.AddSingleton<LocalDeliveryRule>();
        // Scoped: the catalogs behind them can be typed HttpClients, which must not be held by a singleton.
        services.AddScoped<CatalogBoxShipmentBuilder>();
        services.AddScoped<StoreProductShipmentBuilder>();
        services.AddScoped<IShipmentBuilder>(sp => sp.GetRequiredService<IOptions<ShipperOptions>>().Value.Shipment switch
        {
            ShipmentSource.StoreProducts => sp.GetRequiredService<StoreProductShipmentBuilder>(),
            _ => sp.GetRequiredService<CatalogBoxShipmentBuilder>(),
        });
        services.AddScoped<QuoteRates>();
        services.AddScoped<InstallShipper>();
        services.AddScoped<UninstallShipper>();
        services.AddScoped<ImportStoreProducts>();
        return services;
    }
}
