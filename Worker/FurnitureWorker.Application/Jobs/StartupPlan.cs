namespace FurnitureWorker.Application.Jobs;

/// <summary>
/// What the worker does at start, from the RunActionOnStart setting (Worker:RunOnStart).
/// Empty: no job runs at once and the eight scheduled jobs wait for their times (the normal service).
/// A comma list: those jobs run first, one after another in the given order, then the ones among them that restarted
/// their own timer go on on their schedule; nothing else is scheduled. Names are trimmed; unknown names are reported.
/// </summary>
public sealed record StartupPlan(IReadOnlyList<JobDefinition> RunFirst, IReadOnlyList<JobDefinition> Schedule, IReadOnlyList<string> Unknown)
{
    public static StartupPlan Create(string? runOnStart) => throw new NotImplementedException();
}
