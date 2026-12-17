using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FurnitureWorker.Application.Jobs;

/// <summary>
/// The legacy RunIt.Start: load the box cache (in the background, as before), run the RunActionOnStart jobs one after
/// another, then keep the scheduled jobs on their timers until the worker stops.
/// </summary>
public sealed partial class WorkerOrchestrator(
    JobScheduler scheduler, JobRunner runner, IJobBodies bodies, SkuBoxCache boxes, IOptions<WorkerOptions> options,
    ILogger<WorkerOrchestrator> logger)
{
    /// <summary>The name the box cache load runs under (no overlap, busy-since and logging like any job).</summary>
    public const string BoxesJob = "Boxes";

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var plan = StartupPlan.Create(options.Value.RunOnStart, bodies.Names);
        foreach (var name in plan.Unknown)
        {
            LogUnknown(name);
        }

        var loadBoxes = runner.RunAsync(BoxesJob, async ct => await boxes.ReloadAsync(ct).ConfigureAwait(false), cancellationToken);

        foreach (var job in plan.RunFirst)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            await runner.RunAsync(job.Name, bodies.BodyOf(job.Name), cancellationToken).ConfigureAwait(false);
        }

        var loops = plan.Schedule.Select(job => scheduler.RunLoopAsync(job, cancellationToken)).ToList();
        loops.Add(loadBoxes);
        await Task.WhenAll(loops).ConfigureAwait(false);
        LogNothingLeft();
    }

    /// <summary>
    /// The --run-once command: runs the named jobs (comma list, like RunActionOnStart) one after another and returns how
    /// each ended. Runs nothing when a name is unknown. No timer is started.
    /// </summary>
    public async Task<RunNowResult> RunNowAsync(string? names, CancellationToken cancellationToken)
    {
        var plan = StartupPlan.Create(names, bodies.Names);
        if (plan.Unknown.Count > 0 || plan.RunFirst.Count == 0)
        {
            foreach (var name in plan.Unknown)
            {
                LogUnknown(name);
            }

            return new RunNowResult(plan.Unknown, []);
        }

        var outcomes = new List<KeyValuePair<string, JobOutcome>>();
        foreach (var job in plan.RunFirst)
        {
            var outcome = await runner.RunAsync(job.Name, bodies.BodyOf(job.Name), cancellationToken).ConfigureAwait(false);
            outcomes.Add(new(job.Name, outcome));
        }

        return new RunNowResult([], outcomes);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unknown job {Job} in the start list; it is skipped")]
    private partial void LogUnknown(string job);

    [LoggerMessage(Level = LogLevel.Information, Message = "No job is left on a timer; the worker stays up for the Work API")]
    private partial void LogNothingLeft();
}
