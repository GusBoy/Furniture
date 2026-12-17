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
    public JobTime TimeOf(JobDefinition job) => throw new NotImplementedException();

    /// <summary>Runs the job's timer until it stops repeating, has no time, or the worker stops.</summary>
    public Task RunLoopAsync(JobDefinition job, CancellationToken cancellationToken) => throw new NotImplementedException();
}
