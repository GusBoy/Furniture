using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shipper.Infrastructure;

public static class DependencyInjection
{
    /// <summary>The adapters of the configured site: FreightClub, the box catalog or the product files, the install store.</summary>
    public static IServiceCollection AddShipperInfrastructure(this IServiceCollection services, IConfiguration configuration) =>
        throw new NotImplementedException();
}
