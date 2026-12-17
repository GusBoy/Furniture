using System.Configuration;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Admin.Hosting.Health;

/// <summary>Ready when the database the legacy code uses (appSettings AshleySql of the legacy config) opens.</summary>
internal sealed class LegacyDatabaseHealthCheck : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        string? connectionString;
        try
        {
            connectionString = ConfigurationManager.AppSettings["AshleySql"];
        }
        catch (ConfigurationErrorsException ex)
        {
            return HealthCheckResult.Unhealthy("The legacy config cannot be read.", ex);
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return HealthCheckResult.Unhealthy("The legacy config has no AshleySql.");
        }

        try
        {
            var builder = new SqlConnectionStringBuilder(connectionString) { ConnectTimeout = 5 };
            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return HealthCheckResult.Healthy();
        }
#pragma warning disable CA1031 // Any failure to connect means "not ready"; the reason goes into the report, not the log.
        catch (Exception ex) when (ex is not OperationCanceledException)
#pragma warning restore CA1031
        {
            return HealthCheckResult.Unhealthy("The database does not open.", ex);
        }
    }
}
