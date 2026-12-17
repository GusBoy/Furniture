using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;

namespace FilterApp.Application.Settings;

/// <summary>
/// The settings form was changed and its tab closed without saving (the form's beacon). Reported for an installed store
/// only; nothing else happens.
/// </summary>
public sealed class ReportLeftUnsaved(IStoreRepository stores, IAdminEvents events)
{
    public async Task HandleAsync(StoreHash store, string? user, CancellationToken cancellationToken)
    {
        if (await stores.FindAsync(store, cancellationToken).ConfigureAwait(false) is { } record)
        {
            events.LeftUnsaved(record, user);
        }
    }
}
