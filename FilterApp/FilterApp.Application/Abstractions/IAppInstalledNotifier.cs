using FilterApp.Application.Stores;

namespace FilterApp.Application.Abstractions;

/// <summary>Tells the team a store installed the app (an email today).</summary>
public interface IAppInstalledNotifier
{
    /// <summary>Throws when sending fails; the caller decides what that means.</summary>
    Task SendAsync(StoreRecord installation, CancellationToken cancellationToken);
}
