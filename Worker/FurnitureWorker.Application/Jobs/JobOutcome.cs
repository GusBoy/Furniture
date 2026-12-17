namespace FurnitureWorker.Application.Jobs;

/// <summary>How one run of a job ended.</summary>
public enum JobOutcome
{
    Completed,
    Failed,
    Cancelled,
    AlreadyRunning,
}
