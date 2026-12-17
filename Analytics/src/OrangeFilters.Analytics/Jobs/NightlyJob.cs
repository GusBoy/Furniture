using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;
using OrangeFilters.Analytics.Partitions;
using OrangeFilters.Analytics.Writing;

namespace OrangeFilters.Analytics.Jobs;

public enum NightlyOutcome
{
    /// <summary>The work was done and recorded in analytics.job_run.</summary>
    Done,
    /// <summary>Another copy of the service already did this night's run.</summary>
    AlreadyDone,
    /// <summary>Another copy holds the lock right now.</summary>
    Busy,
    /// <summary>The database failed; the run is recorded as failed when the database lets it.</summary>
    Failed,
}

/// <summary>
/// The nightly job (design, decisions 7 and 20): at 03:00 server time it rebuilds the rollups of the two days before, drops event
/// partitions older than the current month and 3 before it, deletes rollups older than 2 years and the data of stores that
/// uninstalled the app 30 days ago or more. One advisory lock and the night's row in analytics.job_run keep two copies of the
/// service from running it twice.
/// </summary>
public sealed partial class NightlyJob(JobsDataSource jobs, TimeProvider clock, IOptions<AnalyticsOptions> options, AnalyticsMetrics metrics,
    ILogger<NightlyJob> logger)
    : BackgroundService
{
    private const long LockId = 0x4F46_0002; // "OF" + job 2; the partition job is 1
    private const string Job = "nightly";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var zone = clock.LocalTimeZone;
                var next = NightlyPlan.NextRun(clock.GetUtcNow(), zone, options.Value.NightlyAt);
                await Task.Delay(next - clock.GetUtcNow(), clock, stoppingToken).ConfigureAwait(false);
                await RunAsync(NightlyPlan.RunDay(next, zone), stoppingToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    /// <summary>The run of one night, named by the server's date.</summary>
    public Task<NightlyOutcome> RunAsync(DateOnly runDay, CancellationToken cancellationToken) =>
        UnderLockAsync(Job, runDay, async (connection, ct) =>
        {
            var rolled = await RollupsAsync(connection, NightlyPlan.DaysToRoll(runDay), ct).ConfigureAwait(false);
            var retention = await RetentionAsync(connection, clock.GetUtcNow(), ct).ConfigureAwait(false);
            return $"rollups of {runDay.AddDays(-2):yyyy-MM-dd}..{runDay.AddDays(-1):yyyy-MM-dd}: {rolled} rows; {retention}";
        }, cancellationToken);

    /// <summary>Rebuilds the rollups of the given days only, as the console's "recompute" will (recorded as job "rollups").</summary>
    public Task<NightlyOutcome> RecomputeAsync(IReadOnlyList<DateOnly> days, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(days);
        return UnderLockAsync("rollups", null, async (connection, ct) =>
            $"rollups of {string.Join(", ", days.Select(d => d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)))}: " +
            $"{await RollupsAsync(connection, days, ct).ConfigureAwait(false)} rows", cancellationToken);
    }

    private async Task<NightlyOutcome> UnderLockAsync(string job, DateOnly? runFor, Func<NpgsqlConnection, CancellationToken, Task<string>> work,
        CancellationToken cancellationToken)
    {
        var timer = System.Diagnostics.Stopwatch.GetTimestamp();
        var outcome = await UnderLockCoreAsync(job, runFor, work, cancellationToken).ConfigureAwait(false);
        var tags = new TagList { { "job", job }, { "outcome", outcome.ToString() } };
        metrics.JobRuns.Add(1, tags);
        if (outcome is NightlyOutcome.Done or NightlyOutcome.Failed)
            metrics.JobDuration.Record(System.Diagnostics.Stopwatch.GetElapsedTime(timer).TotalSeconds, tags);
        return outcome;
    }

    private async Task<NightlyOutcome> UnderLockCoreAsync(string job, DateOnly? runFor, Func<NpgsqlConnection, CancellationToken, Task<string>> work,
        CancellationToken cancellationToken)
    {
        var started = clock.GetUtcNow();
        NpgsqlConnection? connection = null;
        try
        {
            connection = await jobs.DataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using (var tryLock = new NpgsqlCommand($"SELECT pg_try_advisory_lock({LockId})", connection))
                if (await tryLock.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not true) return NightlyOutcome.Busy;
            try
            {
                if (runFor is { } day)
                {
                    await using var done = new NpgsqlCommand("SELECT EXISTS (SELECT 1 FROM analytics.job_run WHERE job = @job AND run_for = @day AND ok)", connection);
                    done.Parameters.AddWithValue("job", job);
                    done.Parameters.AddWithValue("day", day);
                    if (await done.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is true) return NightlyOutcome.AlreadyDone;
                }
                try
                {
                    var details = await work(connection, cancellationToken).ConfigureAwait(false);
                    await RecordAsync(connection, job, runFor, started, ok: true, details, cancellationToken).ConfigureAwait(false);
                    LogDone(logger, job, details);
                    return NightlyOutcome.Done;
                }
                catch (Exception e) when (e is NpgsqlException or TimeoutException)
                {
                    LogFailed(logger, job, e);
                    // only the kind of failure goes to the table: a message can quote data
                    var what = e is PostgresException pg ? $"{pg.SqlState} {pg.GetType().Name}" : e.GetType().Name;
                    if (connection.FullState == System.Data.ConnectionState.Open)
                        await RecordAsync(connection, job, runFor, started, ok: false, what, CancellationToken.None).ConfigureAwait(false);
                    return NightlyOutcome.Failed;
                }
            }
            finally
            {
                if (connection.FullState == System.Data.ConnectionState.Open)
                {
                    await using var unlock = new NpgsqlCommand($"SELECT pg_advisory_unlock({LockId})", connection);
                    await unlock.ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);
                }
            }
        }
        catch (Exception e) when (e is NpgsqlException or TimeoutException)
        {
            LogFailed(logger, job, e);
            return NightlyOutcome.Failed;
        }
        finally
        {
            if (connection is not null) await connection.DisposeAsync().ConfigureAwait(false);
        }
    }

    private async Task RecordAsync(NpgsqlConnection connection, string job, DateOnly? runFor, DateTimeOffset started, bool ok, string details,
        CancellationToken ct)
    {
        await using var run = new NpgsqlCommand(
            "INSERT INTO analytics.job_run (job, started_at, finished_at, ok, details, run_for) VALUES (@job, @s, @f, @ok, @d, @day)", connection);
        run.Parameters.AddWithValue("job", job);
        run.Parameters.AddWithValue("s", started);
        run.Parameters.AddWithValue("f", clock.GetUtcNow());
        run.Parameters.AddWithValue("ok", ok);
        run.Parameters.AddWithValue("d", details);
        run.Parameters.Add(new NpgsqlParameter("day", NpgsqlDbType.Date) { Value = runFor is { } d ? d : DBNull.Value });
        await run.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    private static async Task<int> RollupsAsync(NpgsqlConnection connection, IReadOnlyList<DateOnly> days, CancellationToken ct)
    {
        var (from, to) = NightlyPlan.ReceivedWindow(days.ToList());
        await using var tx = await connection.BeginTransactionAsync(ct).ConfigureAwait(false);
        await using (var cmd = new NpgsqlCommand(NightlySql.Rollups, connection, tx))
        {
            cmd.Parameters.AddWithValue("from", from);
            cmd.Parameters.AddWithValue("to", to);
            cmd.Parameters.AddWithValue("days", days.ToArray());
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
        await using var count = new NpgsqlCommand("""
            SELECT (SELECT count(*) FROM analytics.daily_store WHERE day = ANY (@days)) + (SELECT count(*) FROM analytics.daily_facet WHERE day = ANY (@days))
                 + (SELECT count(*) FROM analytics.daily_search WHERE day = ANY (@days)) + (SELECT count(*) FROM analytics.daily_zero WHERE day = ANY (@days))
            """, connection, tx);
        count.Parameters.AddWithValue("days", days.ToArray());
        var rows = Convert.ToInt32(await count.ExecuteScalarAsync(ct).ConfigureAwait(false), System.Globalization.CultureInfo.InvariantCulture);
        await tx.CommitAsync(ct).ConfigureAwait(false);
        return rows;
    }

    private static async Task<string> RetentionAsync(NpgsqlConnection connection, DateTimeOffset now, CancellationToken ct)
    {
        // old months go whole: DROP TABLE frees the space at once and leaves nothing to vacuum. DETACH … CONCURRENTLY is not allowed
        // while the table has a default partition, so the drop takes its short lock on analytics.event, at night.
        var names = new List<string>();
        await using (var list = new NpgsqlCommand(NightlySql.Partitions, connection))
        await using (var reader = await list.ExecuteReaderAsync(ct).ConfigureAwait(false))
            while (await reader.ReadAsync(ct).ConfigureAwait(false)) names.Add(reader.GetString(0));
        var dropped = NightlyPlan.PartitionsToDrop(names, now);
        foreach (var name in dropped)
        {
#pragma warning disable CA2100 // the name is a partition name checked by NightlyPlan (event_YYYY_MM)
            await using var drop = new NpgsqlCommand($"SET LOCAL ROLE analytics_owner; DROP TABLE IF EXISTS analytics.{name}", connection);
#pragma warning restore CA2100
            await using var tx = await connection.BeginTransactionAsync(ct).ConfigureAwait(false);
            drop.Transaction = tx;
            await drop.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            await tx.CommitAsync(ct).ConfigureAwait(false);
        }

        long oldRollups;
        await using (var rollups = new NpgsqlCommand(NightlySql.OldRollups, connection))
        {
            rollups.Parameters.AddWithValue("before", NightlyPlan.OldestRollupDay(now));
            oldRollups = Convert.ToInt64(await rollups.ExecuteScalarAsync(ct).ConfigureAwait(false), System.Globalization.CultureInfo.InvariantCulture);
        }

        var before = NightlyPlan.UninstalledBefore(now);
        var stores = new List<int>();
        await using (var find = new NpgsqlCommand(NightlySql.UninstalledStores, connection))
        {
            find.Parameters.AddWithValue("before", before);
            await using var reader = await find.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await reader.ReadAsync(ct).ConfigureAwait(false)) stores.Add(reader.GetInt32(0));
        }
        foreach (var store in stores)
        {
            await using var tx = await connection.BeginTransactionAsync(ct).ConfigureAwait(false);
            await using var delete = new NpgsqlCommand(NightlySql.DeleteStore, connection, tx);
            delete.Parameters.AddWithValue("store", store);
            delete.Parameters.AddWithValue("before", before);
            await delete.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            await tx.CommitAsync(ct).ConfigureAwait(false);
        }

        return $"partitions dropped: {(dropped.Count == 0 ? "none" : string.Join(", ", dropped))}; old rollup rows: {oldRollups}; " +
               $"uninstalled stores deleted: {stores.Count}";
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Job {Job} done: {Details}")]
    private static partial void LogDone(ILogger logger, string job, string details);

    [LoggerMessage(Level = LogLevel.Error, Message = "Job {Job} failed")]
    private static partial void LogFailed(ILogger logger, string job, Exception e);
}
