using FurnitureWorker.Application.Options;
using FurnitureWorker.Application.Scheduling;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FurnitureWorker.Application.Jobs;

/// <summary>The timer of one job: wait for the next time, run, and (for jobs that restarted their timer) wait again.</summary>
public sealed partial class JobScheduler(
    JobRunner runner, IJobBodies bodies, IOptions<WorkerOptions> options, TimeProvider time, ILogger<JobScheduler> logger)
{
    /// <summary>The job's time from Worker:Schedule:{TimeKey}; never when the job has no key or the value is empty.</summary>
    public JobTime TimeOf(JobDefinition job)
    {
        ArgumentNullException.ThrowIfNull(job);
        return job.TimeKey is { } key && options.Value.Schedule.TryGetValue(key, out var text)
            ? JobTime.Parse(text)
            : JobTime.Never;
    }

    /// <summary>Runs the job's timer until it stops repeating, has no time, or the worker stops.</summary>
    public async Task RunLoopAsync(JobDefinition job, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        var at = TimeOf(job);
        DateTimeOffset? lastSlot = null;
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                if (NextSlot(job, at, lastSlot) is not { } slot)
                {
                    LogNoTime(job.Name, job.TimeKey ?? "(none)");
                    return;
                }

                LogNext(job.Name, slot);
                var wait = slot - time.GetUtcNow();
                if (wait > TimeSpan.Zero)
                {
                    await Task.Delay(wait, time, cancellationToken).ConfigureAwait(false);
                }

                lastSlot = slot;
                await runner.RunAsync(job.Name, bodies.BodyOf(job.Name), cancellationToken).ConfigureAwait(false);
                if (!job.Repeats)
                {
                    return;
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The worker is stopping.
        }
    }

    /// <summary>
    /// The next run after <paramref name="lastSlot"/>. A run that ends in the same second it started (or a clock that did
    /// not move) would find "exactly now" again, so the slot must be strictly after the last one.
    /// </summary>
    private DateTimeOffset? NextSlot(JobDefinition job, JobTime at, DateTimeOffset? lastSlot)
    {
        var now = time.GetUtcNow();
        if (NextRun.Delay(at, job.LongPeriod, now, time.LocalTimeZone) is not { } delay)
        {
            return null;
        }

        var slot = now + delay;
        if (lastSlot is { } last && slot <= last)
        {
            var from = last + TimeSpan.FromSeconds(1);
            slot = from + (NextRun.Delay(at, job.LongPeriod, from, time.LocalTimeZone) ?? TimeSpan.Zero);
        }

        return slot;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Job {Job} has no time ({TimeKey} is empty); it does not run on a timer")]
    private partial void LogNoTime(string job, string timeKey);

    [LoggerMessage(Level = LogLevel.Information, Message = "Job {Job} runs next at {At}")]
    private partial void LogNext(string job, DateTimeOffset at);
}
