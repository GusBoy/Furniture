using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using OrangeFilters.Analytics.Partitions;

namespace OrangeFilters.Analytics.Observability;

/// <summary>
/// /health/alerts (design, decision 15): reads the facts with the jobs' login (the ingest's own may not read events) and applies
/// AlertRules. An outside watcher polls it and mails the owner, as for the other services' errors.
/// </summary>
public sealed class AlertsHealthCheck(JobsDataSource jobs, IngestRates rates, TimeProvider clock) : IHealthCheck
{
    private const string Facts = """
        SELECT
          (SELECT max(finished_at) FROM analytics.job_run WHERE job = 'nightly' AND ok),
          (SELECT EXISTS (SELECT 1 FROM analytics.event_default)),
          (SELECT count(*) FROM analytics.store s
            WHERE s.mode IN ('counts', 'full') AND s.uninstalled_at IS NULL AND s.created_at <= @now - interval '24 hours'
              AND NOT EXISTS (SELECT 1 FROM analytics.event e WHERE e.store_id = s.store_id AND e.received_at > @now - interval '24 hours')),
          ARRAY(SELECT c.relname::text FROM pg_inherits i JOIN pg_class c ON c.oid = i.inhrelid JOIN pg_class p ON p.oid = i.inhparent
                JOIN pg_namespace n ON n.oid = p.relnamespace WHERE n.nspname = 'analytics' AND p.relname = 'event')
        """;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow();
        AlertFacts facts;
        try
        {
            await using var cmd = jobs.DataSource.CreateCommand(Facts);
            cmd.Parameters.AddWithValue("now", now);
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
            facts = new AlertFacts
            {
                LastNightlyOk = reader.IsDBNull(0) ? null : reader.GetFieldValue<DateTimeOffset>(0),
                DefaultHasRows = reader.GetBoolean(1),
                SilentStores = (int)reader.GetInt64(2),
                Partitions = reader.GetFieldValue<string[]>(3),
                AcceptedLastHour = rates.Accepted.Total,
                DroppedLastHour = rates.Dropped.Total,
            };
        }
        catch (Exception e) when (e is NpgsqlException or TimeoutException)
        {
            return HealthCheckResult.Unhealthy("нет связи с базой");
        }
        var alerts = AlertRules.Evaluate(facts, now);
        return alerts.Count == 0 ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy(string.Join("; ", alerts));
    }
}
