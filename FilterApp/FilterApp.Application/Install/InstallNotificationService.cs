using FilterApp.Application.Stores;

namespace FilterApp.Application.Install;

public enum InstallNotifyOutcome
{
    Sent,
    /// <summary>The record already had this token: a repeated install callback.</summary>
    SkippedSameToken,
    /// <summary>A notification for this store went out less than the window ago.</summary>
    SkippedRecent,
    /// <summary>Sending failed; the install is not affected and a retry may send.</summary>
    Failed,
}

/// <summary>
/// One "app installed" notification per install (same rules as the legacy InstallNotifier): only for a new record or a
/// changed token, never twice for one store within <see cref="Window"/>, and a failed send frees the slot. Singleton.
/// </summary>
public sealed class InstallNotificationService
{
    public static readonly TimeSpan DefaultWindow = TimeSpan.FromMinutes(10);

    public InstallNotificationService(TimeProvider timeProvider, TimeSpan? window = null)
    {
        throw new NotImplementedException();
    }

    public TimeSpan Window => throw new NotImplementedException();

    public Task<InstallNotifyOutcome> NotifyAsync(
        StoreHash store, UpsertOutcome upsert, Func<CancellationToken, Task> send, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
