using FurnitureService.Filter;
using FurnitureWorker.Application.Jobs;

namespace FurnitureWorker.Infrastructure.Legacy;

/// <summary>
/// The one job of the filter-only service: StartFilter (FeedRun.Start, the filter build and WebDAV upload of every store),
/// exactly as RunIt called it. The furniture jobs stay in LegacyJobBodies.
/// </summary>
public sealed class FilterJobBodies : IJobBodies
{
    public const string StartFilter = "StartFilter";

    public IReadOnlyCollection<string> Names { get; } = [StartFilter];

    public Func<CancellationToken, Task> BodyOf(string name) =>
        string.Equals(name, StartFilter, StringComparison.Ordinal)
            ? static _ =>
            {
                FeedRun.Start();
                return Task.CompletedTask;
            }
            : throw new KeyNotFoundException("No filter job is called " + name);
}
