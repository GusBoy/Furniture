using System.Globalization;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace OrangeFilters.Analytics.Partitions;

/// <summary>Names and bounds of the monthly partitions of analytics.event (design, decision 5): event_2027_01 holds January 2027, UTC.</summary>
public static class MonthPartition
{
    public static DateOnly MonthOf(DateTimeOffset at) => new(at.UtcDateTime.Year, at.UtcDateTime.Month, 1);
    public static string Name(DateOnly month) => $"event_{month.Year:D4}_{month.Month:D2}";
    public static string Label(DateOnly month) => $"{month.Year:D4}-{month.Month:D2}";

    public static string CreateSql(DateOnly month)
    {
        var from = month.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var to = month.AddMonths(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return $"CREATE TABLE IF NOT EXISTS analytics.{Name(month)} PARTITION OF analytics.event FOR VALUES FROM ('{from} 00:00:00+00') TO ('{to} 00:00:00+00')";
    }
}

/// <summary>The jobs' connection (role analytics_jobs), apart from the ingest's own, which may only insert.</summary>
public sealed class JobsDataSource(NpgsqlDataSource dataSource)
{
    public NpgsqlDataSource DataSource { get; } = dataSource;
}

/// <summary>
/// Keeps the partitions of this month and the next two (design, decision 5), at start and then daily. Runs under analytics_jobs and
/// only when a jobs connection is configured; an advisory lock keeps two copies of the service from doing it at once.
/// </summary>
public sealed partial class PartitionJob(JobsDataSource jobs, TimeProvider clock, ILogger<PartitionJob> logger) : BackgroundService
{
    private const long LockId = 0x4F46_0001; // "OF" + job 1

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await RunOnceAsync(cancellationToken).ConfigureAwait(false);
        await base.StartAsync(cancellationToken).ConfigureAwait(false);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromDays(1), clock);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
                await RunOnceAsync(stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    /// <returns>false when the database could not be reached or another copy holds the lock</returns>
    public async Task<bool> RunOnceAsync(CancellationToken cancellationToken)
    {
        var started = clock.GetUtcNow();
        try
        {
            await using var connection = await jobs.DataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using (var tryLock = new NpgsqlCommand($"SELECT pg_try_advisory_lock({LockId})", connection))
                if (await tryLock.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not true) return false;
            try
            {
                await Exec(connection, "SET ROLE analytics_owner", cancellationToken).ConfigureAwait(false);
                var month = MonthPartition.MonthOf(started);
                for (var i = 0; i < 3; i++) await Exec(connection, MonthPartition.CreateSql(month.AddMonths(i)), cancellationToken).ConfigureAwait(false);
                await Exec(connection, "RESET ROLE", cancellationToken).ConfigureAwait(false);
                await using var stray = new NpgsqlCommand("SELECT EXISTS (SELECT 1 FROM analytics.event_default)", connection);
                if (await stray.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is true) LogDefaultNotEmpty(logger);
                await using var run = new NpgsqlCommand(
                    "INSERT INTO analytics.job_run (job, started_at, finished_at, ok) VALUES ('partitions', @s, @f, true)", connection);
                run.Parameters.AddWithValue("s", started);
                run.Parameters.AddWithValue("f", clock.GetUtcNow());
                await run.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                return true;
            }
            finally
            {
                await Exec(connection, $"SELECT pg_advisory_unlock({LockId})", CancellationToken.None).ConfigureAwait(false);
            }
        }
        catch (Exception e) when (e is NpgsqlException or TimeoutException)
        {
            LogFailed(logger, e);
            return false;
        }
    }

    private static async Task Exec(NpgsqlConnection connection, string sql, CancellationToken ct)
    {
#pragma warning disable CA2100 // the only SQL built here is partition DDL from dates
        await using var cmd = new NpgsqlCommand(sql, connection);
#pragma warning restore CA2100
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The partition job failed")]
    private static partial void LogFailed(ILogger logger, Exception e);

    [LoggerMessage(Level = LogLevel.Error, Message = "analytics.event_default has rows: a month's partition was missing when they came")]
    private static partial void LogDefaultNotEmpty(ILogger logger);
}

/// <summary>
/// /health/ready (design, decision 15): the database answers and the partitions of this month and the next exist. Without the next
/// month's partition events would land in the default partition after the turn of the month.
/// </summary>
public sealed class PartitionHealthCheck(NpgsqlDataSource dataSource, TimeProvider clock) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var month = MonthPartition.MonthOf(clock.GetUtcNow());
        try
        {
            await using var cmd = dataSource.CreateCommand(
                "SELECT c.relname FROM pg_inherits i JOIN pg_class c ON c.oid = i.inhrelid JOIN pg_class p ON p.oid = i.inhparent " +
                "JOIN pg_namespace n ON n.oid = p.relnamespace WHERE n.nspname = 'analytics' AND p.relname = 'event'");
            var names = new HashSet<string>(StringComparer.Ordinal);
            await using (var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) names.Add(reader.GetString(0));
            foreach (var m in new[] { month, month.AddMonths(1) })
                if (!names.Contains(MonthPartition.Name(m))) return HealthCheckResult.Unhealthy($"нет секции {MonthPartition.Label(m)}");
            return HealthCheckResult.Healthy();
        }
        catch (Exception e) when (e is NpgsqlException or TimeoutException)
        {
            return HealthCheckResult.Unhealthy("нет связи с базой");
        }
    }
}
