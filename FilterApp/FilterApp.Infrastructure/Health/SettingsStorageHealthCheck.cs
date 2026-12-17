using FilterApp.Infrastructure.Options;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace FilterApp.Infrastructure.Health;

/// <summary>The settings folder exists and the app can write to it.</summary>
public sealed class SettingsStorageHealthCheck(IOptions<StorageOptions> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var root = options.Value.SettingsRoot;
        if (!Directory.Exists(root))
        {
            return HealthCheckResult.Unhealthy("The settings folder does not exist.");
        }

        var probe = Path.Combine(root, ".health-" + Guid.NewGuid().ToString("N"));
        try
        {
            await File.WriteAllTextAsync(probe, "ok", cancellationToken).ConfigureAwait(false);
            return HealthCheckResult.Healthy();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return HealthCheckResult.Unhealthy("The settings folder is not writable.", e);
        }
        finally
        {
            File.Delete(probe);
        }
    }
}
