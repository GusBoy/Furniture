using FurnitureCommon;
using FurnitureService.Filter;
using FurnitureWorker.Application.Jobs;

namespace FurnitureWorker.Infrastructure.Legacy;

/// <summary>
/// The one job of the filter-only service: StartFilter (FeedRun.Start, the filter build and WebDAV upload of every store),
/// exactly as RunIt called it, over the store records of <see cref="IFilterSettingsStore"/>. The furniture jobs stay in LegacyJobBodies.
/// </summary>
public sealed class FilterJobBodies(IFilterSettingsStore records) : IJobBodies
{
    public const string StartFilter = "StartFilter";

    public IReadOnlyCollection<string> Names { get; } = [StartFilter];

    public Func<CancellationToken, Task> BodyOf(string name) =>
        string.Equals(name, StartFilter, StringComparison.Ordinal)
            ? _ =>
            {
                FeedRun.Start(records);
                return Task.CompletedTask;
            }
            : throw new KeyNotFoundException("No filter job is called " + name);
}
