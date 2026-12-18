using Furniture.FilterStore;
using FurnitureCommon;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace FurnitureWorker.FilterHost;

/// <summary>
/// The store records of the filter service in PostgreSQL (AD-F6): schema <c>filters</c> on the same server as schema <c>analytics</c>.
/// ConnectionStrings:Filters is a login in role <c>filters_worker</c> (read the records, write the run result);
/// ConnectionStrings:FiltersOwner is used only by the <c>migrate</c> command. Both are secrets: environment or user-secrets.
/// </summary>
public static class FilterStoreHosting
{
    public const string ConnectionName = "Filters";
    public const string OwnerConnectionName = "FiltersOwner";
    public const string MigrateCommand = "migrate";

    /// <summary>Registers the PostgreSQL store and its readiness check. Stops the start when ConnectionStrings:Filters is missing.</summary>
    public static WebApplicationBuilder AddFilterStore(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var connectionString = builder.Configuration.GetConnectionString(ConnectionName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:" + ConnectionName + " is not set: the filter service reads its store records from PostgreSQL " +
                "(schema filters). Set ConnectionStrings__" + ConnectionName + " in the environment.");
        }

        builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
        builder.Services.AddSingleton<PostgresFilterStore>();
        builder.Services.AddSingleton<IFilterSettingsStore>(sp => sp.GetRequiredService<PostgresFilterStore>());
        builder.Services.AddHealthChecks().AddCheck<FilterStoreHealthCheck>("filter-store", tags: ["ready"]);
        return builder;
    }

    /// <summary>
    /// <c>migrate</c>: applies the migrations of schema <c>filters</c> with ConnectionStrings:FiltersOwner and exits. With
    /// <c>--dry-run</c> it only lists what would be applied. Null when the command line is not this command.
    /// </summary>
    public static async Task<int?> MigrateAsync(string[] args, IConfiguration configuration, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        if (args.Length == 0 || !string.Equals(args[0], MigrateCommand, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var owner = configuration.GetConnectionString(OwnerConnectionName);
        if (string.IsNullOrWhiteSpace(owner))
        {
            await error.WriteLineAsync("ConnectionStrings:" + OwnerConnectionName + " is not set (an owner-level login, used only to migrate).").ConfigureAwait(false);
            return 2;
        }

        try
        {
            var pending = await FilterStoreMigrator.PendingAsync(owner).ConfigureAwait(false);
            await output.WriteLineAsync(pending.Count == 0 ? "Schema filters is up to date." : "Pending: " + string.Join(", ", pending)).ConfigureAwait(false);
            if (pending.Count == 0 || args.Contains("--dry-run", StringComparer.OrdinalIgnoreCase))
            {
                return 0;
            }

            await FilterStoreMigrator.MigrateAsync(owner).ConfigureAwait(false);
            await output.WriteLineAsync("Applied " + pending.Count + " migration(s) to schema filters.").ConfigureAwait(false);
            return 0;
        }
        catch (NpgsqlException ex)
        {
            // The message names the server and the failing step, never the connection string.
            await error.WriteLineAsync("Migration of schema filters failed: " + ex.Message).ConfigureAwait(false);
            return 1;
        }
    }
}

/// <summary>Ready once the store records can be read with the service's login.</summary>
internal sealed class FilterStoreHealthCheck(PostgresFilterStore store) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await store.PingAsync(cancellationToken).ConfigureAwait(false);
            return HealthCheckResult.Healthy();
        }
        catch (NpgsqlException ex)
        {
            return HealthCheckResult.Unhealthy("Store records cannot be read: " + ex.Message);
        }
    }
}
