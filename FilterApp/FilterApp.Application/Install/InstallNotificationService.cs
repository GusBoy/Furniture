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
/// The memory is per process, as before: with several instances each one applies the window on its own.
/// </summary>
public sealed class InstallNotificationService
{
    public static readonly TimeSpan DefaultWindow = TimeSpan.FromMinutes(10);

    private readonly TimeProvider timeProvider;
    private readonly Dictionary<string, DateTimeOffset> lastSent = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock sync = new();

    public InstallNotificationService(TimeProvider timeProvider, TimeSpan? window = null)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        this.timeProvider = timeProvider;
        Window = window ?? DefaultWindow;
    }

    public TimeSpan Window { get; }

    public async Task<InstallNotifyOutcome> NotifyAsync(
        StoreHash store, UpsertOutcome upsert, Func<CancellationToken, Task> send, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(send);

        if (upsert == UpsertOutcome.Unchanged)
        {
            return InstallNotifyOutcome.SkippedSameToken;
        }

        var now = timeProvider.GetUtcNow();

        // Reserve the slot before sending so two concurrent callbacks cannot both send.
        lock (sync)
        {
            if (lastSent.TryGetValue(store.Value, out var previous) && now - previous < Window)
            {
                return InstallNotifyOutcome.SkippedRecent;
            }

            lastSent[store.Value] = now;
        }

        try
        {
            await send(cancellationToken).ConfigureAwait(false);
            return InstallNotifyOutcome.Sent;
        }
#pragma warning disable CA1031 // A notification must never break the install; the caller logs the outcome.
        catch (Exception)
#pragma warning restore CA1031
        {
            lock (sync)
            {
                lastSent.Remove(store.Value);
            }

            return InstallNotifyOutcome.Failed;
        }
    }
}
