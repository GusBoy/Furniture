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

    public Task RunAsync(CancellationToken cancellationToken) => throw new NotImplementedException();

    /// <summary>
    /// The --run-once command: runs the named jobs (comma list, like RunActionOnStart) one after another and returns how
    /// each ended. Runs nothing when a name is unknown. No timer is started.
    /// </summary>
    public Task<RunNowResult> RunNowAsync(string? names, CancellationToken cancellationToken) => throw new NotImplementedException();
}
