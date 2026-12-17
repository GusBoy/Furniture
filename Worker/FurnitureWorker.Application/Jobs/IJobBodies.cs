namespace FurnitureWorker.Application.Jobs;

/// <summary>The work each job does (the legacy ImportProducts/ExportProducts calls), by job name.</summary>
public interface IJobBodies
{
    /// <summary>The names this implementation can run; the catalog's names.</summary>
    IReadOnlyCollection<string> Names { get; }

    /// <summary>The body of a job.</summary>
    /// <exception cref="KeyNotFoundException">No job has this name.</exception>
    Func<CancellationToken, Task> BodyOf(string name);
}
