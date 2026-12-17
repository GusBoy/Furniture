using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Shipper.Infrastructure.Options;
using Shipper.Infrastructure.Storage;

namespace Shipper.Infrastructure.Health;

/// <summary>The furniture database answers (installs and the box catalog fallback live there).</summary>
public sealed class DatabaseHealthCheck(SqlConnectionFactory connections) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var connection = await connections.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using (connection.ConfigureAwait(false))
            {
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT 1";
                await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                return HealthCheckResult.Healthy();
            }
        }
#pragma warning disable CA1031 // A health check reports any failure; it must not throw.
        catch (Exception e)
#pragma warning restore CA1031
        {
            return HealthCheckResult.Unhealthy("The database is not reachable.", e);
        }
    }
}

/// <summary>The boats data folder exists and the app can write to it.</summary>
public sealed class DataFolderHealthCheck(IOptions<StorageOptions> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var root = DataPaths.Resolve(options.Value.DataPath);
        if (!Directory.Exists(root))
        {
            return HealthCheckResult.Unhealthy("The data folder does not exist.");
        }

        var probe = Path.Combine(root, ".health-" + Guid.NewGuid().ToString("N"));
        try
        {
            await File.WriteAllTextAsync(probe, "ok", cancellationToken).ConfigureAwait(false);
            return HealthCheckResult.Healthy();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return HealthCheckResult.Unhealthy("The data folder is not writable.", e);
        }
        finally
        {
            File.Delete(probe);
        }
    }
}
