namespace FurnitureWorker.Application.Jobs;

/// <summary>What --run-once did: the names it did not know (then nothing ran), and how each job ended.</summary>
public sealed record RunNowResult(IReadOnlyList<string> Unknown, IReadOnlyList<KeyValuePair<string, JobOutcome>> Outcomes)
{
    /// <summary>Process exit code: 2 unknown name or nothing to run, 1 a job did not complete, 0 all completed.</summary>
    public int ExitCode =>
        Unknown.Count > 0 || Outcomes.Count == 0 ? 2 : Outcomes.All(o => o.Value == JobOutcome.Completed) ? 0 : 1;
}
