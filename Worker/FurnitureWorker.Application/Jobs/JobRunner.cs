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
    public DateTimeOffset? BusySince(string name) => throw new NotImplementedException();

    /// <summary>Runs the job now and waits for it. Never throws for a job failure; returns how it ended.</summary>
    public Task<JobOutcome> RunAsync(string name, Func<CancellationToken, Task> body, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    /// <summary>Starts the job in the background unless it is already running; then <paramref name="busySince"/> says since when.</summary>
    public bool TryStart(string name, Func<CancellationToken, Task> body, CancellationToken cancellationToken, out DateTimeOffset busySince) =>
        throw new NotImplementedException();

    /// <summary>Waits for the background runs started by <see cref="TryStart"/>.</summary>
    public Task DrainAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
}
