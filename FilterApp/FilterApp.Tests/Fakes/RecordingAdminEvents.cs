using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FurnitureCommon.Filters;

namespace FilterApp.Tests.Fakes;

/// <summary>Records the admin events as "name:store:user:detail" lines, plus the saved snapshots.</summary>
public sealed class RecordingAdminEvents : IAdminEvents
{
    public List<string> Events { get; } = [];

    public List<(FilterSettings? Before, FilterSettings After)> Snapshots { get; } = [];

    public void Installed(StoreRecord store) => Events.Add($"installed:{store.Store.Value}:{store.UserId}");

    public void Uninstalled(StoreHash store) => Events.Add($"uninstalled:{store.Value}");

    public void Opened(StoreRecord store, string? user, bool settingsReady) =>
        Events.Add($"opened:{store.Store.Value}:{user}:{(settingsReady ? "ready" : "not-ready")}");

    public void Saved(StoreRecord store, string? user, FilterSettings? before, FilterSettings after)
    {
        Events.Add($"saved:{store.Store.Value}:{user}");
        Snapshots.Add((before, after));
    }

    public void SaveFailed(StoreRecord store, string? user, string reason) => Events.Add($"save_failed:{store.Store.Value}:{user}:{reason}");

    public void TokenProblem(StoreRecord store, string reason) => Events.Add($"token_problem:{store.Store.Value}:{reason}");

    public void LeftUnsaved(StoreRecord store, string? user) => Events.Add($"left_unsaved:{store.Store.Value}:{user}");

    public void ModeChanged(StoreRecord store, string fromMode, string toMode, string by) => Events.Add($"mode_changed:{store.Store.Value}:{fromMode}>{toMode}:{by}");
}
