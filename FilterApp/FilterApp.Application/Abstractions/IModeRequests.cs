namespace FilterApp.Application.Abstractions;

/// <summary>A mode Gus asked for in the console (task 5.3.1). A null sample rate keeps the store's.</summary>
public sealed record ModeRequest(long Id, StoreHash Store, string Mode, double? SampleRate);

/// <summary>How the app ended a request; the console shows it on the client's card.</summary>
public enum ModeRequestOutcome
{
    Applied,
    /// <summary>The store has removed the app.</summary>
    NotInstalled,
    /// <summary>The store has no settings file yet.</summary>
    NotReady,
    /// <summary>The settings could not be written, or the storefront config could not be republished.</summary>
    Failed,
}

/// <summary>
/// The console's mode requests (analytics.mode_request, the analytics_modes login). The console has no store tokens and no
/// settings file, so it only asks; the app applies (arch.md, seam "Консоль → смена режима").
/// </summary>
public interface IModeRequests
{
    /// <summary>The waiting requests, oldest first.</summary>
    Task<IReadOnlyList<ModeRequest>> PendingAsync(int max, CancellationToken cancellationToken);

    /// <summary>Marks a request once; false when it no longer waits (replaced meanwhile, or marked by another copy of the app).</summary>
    Task<bool> MarkAsync(long id, ModeRequestOutcome outcome, CancellationToken cancellationToken);
}
