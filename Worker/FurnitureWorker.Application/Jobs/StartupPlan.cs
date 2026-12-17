namespace FurnitureWorker.Application.Jobs;

/// <summary>
/// What the worker does at start, from the RunActionOnStart setting (Worker:RunOnStart).
/// Empty: no job runs at once and the eight scheduled jobs wait for their times (the normal service).
/// A comma list: those jobs run first, one after another in the given order, then the ones among them that restarted
/// their own timer go on on their schedule; nothing else is scheduled. Names are trimmed; unknown names are reported.
/// A worker that runs only some of the catalog (the filter-only service runs StartFilter alone) passes the names it has:
/// the rest are not scheduled and count as unknown when asked for.
/// </summary>
public sealed record StartupPlan(IReadOnlyList<JobDefinition> RunFirst, IReadOnlyList<JobDefinition> Schedule, IReadOnlyList<string> Unknown)
{
    public static StartupPlan Create(string? runOnStart, IReadOnlyCollection<string>? available = null)
    {
        bool Runs(JobDefinition job) => available is null || available.Contains(job.Name);

        var names = (runOnStart ?? string.Empty)
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (names.Length == 0)
        {
            return new StartupPlan([], JobCatalog.All.Where(j => j.Scheduled && Runs(j)).ToArray(), []);
        }

        var known = new List<JobDefinition>();
        var unknown = new List<string>();
        foreach (var name in names)
        {
            if (JobCatalog.Find(name) is { } job && Runs(job))
            {
                known.Add(job);
            }
            else
            {
                unknown.Add(name);
            }
        }

        return new StartupPlan(known, known.Where(j => j.Repeats && j.TimeKey is not null).ToArray(), unknown);
    }
}
