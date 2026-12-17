using FilterApp.Application.Abstractions;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FilterApp.Infrastructure.Health;

/// <summary>The store database answers.</summary>
public sealed class StoreRepositoryHealthCheck(IStoreRepository stores) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await stores.PingAsync(cancellationToken).ConfigureAwait(false)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("The store database did not answer.");
        }
#pragma warning disable CA1031 // A health check reports any failure; it must not throw.
        catch (Exception e)
#pragma warning restore CA1031
        {
            return HealthCheckResult.Unhealthy("The store database is not reachable.", e);
        }
    }
}
