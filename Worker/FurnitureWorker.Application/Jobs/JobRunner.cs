using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace FurnitureWorker.Application.Jobs;

/// <summary>
/// Runs jobs by name: one run of a name at a time (the legacy FSTask stopped its timer while busy), "busy since" for the
/// status calls, every failure logged instead of crashing the process (the legacy async void bodies did), and the
/// background runs (filter runs started from the API) tracked so the host can wait for them at stop.
/// </summary>
public sealed partial class JobRunner(TimeProvider time, ILogger<JobRunner> logger)
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> busy = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<Task, byte> background = new();

    /// <summary>When the running job of this name started (UTC), or null when it is not running.</summary>
    public DateTimeOffset? BusySince(string name) => busy.TryGetValue(name, out var since) ? since : null;

    /// <summary>Runs the job now and waits for it. Never throws for a job failure; returns how it ended.</summary>
    public Task<JobOutcome> RunAsync(string name, Func<CancellationToken, Task> body, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(body);
        var since = time.GetUtcNow();
        if (!busy.TryAdd(name, since))
        {
            LogAlreadyRunning(name, BusySince(name) ?? since);
            return Task.FromResult(JobOutcome.AlreadyRunning);
        }

        return RunClaimedAsync(name, since, body, cancellationToken);
    }

    /// <summary>Starts the job in the background unless it is already running; then <paramref name="busySince"/> says since when.</summary>
    public bool TryStart(string name, Func<CancellationToken, Task> body, CancellationToken cancellationToken, out DateTimeOffset busySince)
    {
        ArgumentNullException.ThrowIfNull(body);
        var now = time.GetUtcNow();
        if (!busy.TryAdd(name, now))
        {
            busySince = BusySince(name) ?? now;
            return false;
        }

        busySince = now;
        var run = Task.Run(() => RunClaimedAsync(name, now, body, cancellationToken), CancellationToken.None);
        background.TryAdd(run, 0);
        _ = run.ContinueWith(t => background.TryRemove(t, out _), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        return true;
    }

    /// <summary>Waits for the background runs started by <see cref="TryStart"/>.</summary>
    public Task DrainAsync(CancellationToken cancellationToken) =>
        Task.WhenAll(background.Keys).WaitAsync(cancellationToken);

    private async Task<JobOutcome> RunClaimedAsync(string name, DateTimeOffset since, Func<CancellationToken, Task> body, CancellationToken cancellationToken)
    {
        LogStarted(name);
        try
        {
            await body(cancellationToken).ConfigureAwait(false);
            var elapsed = time.GetUtcNow() - since;
            LogCompleted(name, elapsed);
            return JobOutcome.Completed;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            LogCancelled(name);
            return JobOutcome.Cancelled;
        }
#pragma warning disable CA1031 // A job failure is logged and reported, never allowed to stop the worker.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogFailed(ex, name);
            return JobOutcome.Failed;
        }
        finally
        {
            busy.TryRemove(name, out _);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Job {Job} started")]
    private partial void LogStarted(string job);

    [LoggerMessage(Level = LogLevel.Information, Message = "Job {Job} completed in {Elapsed}")]
    private partial void LogCompleted(string job, TimeSpan elapsed);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Job {Job} was cancelled")]
    private partial void LogCancelled(string job);

    [LoggerMessage(Level = LogLevel.Error, Message = "Job {Job} failed")]
    private partial void LogFailed(Exception exception, string job);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Job {Job} is still running since {Since}; this run is skipped")]
    private partial void LogAlreadyRunning(string job, DateTimeOffset since);
}
