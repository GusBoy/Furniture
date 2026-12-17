using FilterApp.Application.Stores;
using FurnitureCommon.Filters;

namespace FilterApp.Application.Abstractions;

/// <summary>
/// What merchants do in the app, for the analytics ingest (POST /a; openspec/changes/filter-analytics, decisions 8, 23, 29).
/// Fire and forget: every call returns at once and never throws, so the admin works the same when the ingest is slow,
/// down or not configured. <paramref name="user"/> parameters are the BigCommerce user ID; the ingest hashes it.
/// </summary>
public interface IAdminEvents
{
    void Installed(StoreRecord store);

    void Uninstalled(StoreHash store);

    void Opened(StoreRecord store, string? user, bool settingsReady);

    /// <param name="before">The settings as they were, or null for a first save.</param>
    void Saved(StoreRecord store, string? user, FilterSettings? before, FilterSettings after);

    /// <param name="reason">"synonyms" or "exception".</param>
    void SaveFailed(StoreRecord store, string? user, string reason);

    /// <param name="reason">"missing_scope" or "failed".</param>
    void TokenProblem(StoreRecord store, string reason);

    void LeftUnsaved(StoreRecord store, string? user);

    /// <summary>The analytics mode changed without a save in the app, e.g. on Gus's request from the console.</summary>
    /// <param name="by">Who asked: "console".</param>
    void ModeChanged(StoreRecord store, string fromMode, string toMode, string by);
}

/// <summary>No ingest configured: nothing is sent.</summary>
public sealed class NoAdminEvents : IAdminEvents
{
    public void Installed(StoreRecord store)
    {
    }

    public void Uninstalled(StoreHash store)
    {
    }

    public void Opened(StoreRecord store, string? user, bool settingsReady)
    {
    }

    public void Saved(StoreRecord store, string? user, FilterSettings? before, FilterSettings after)
    {
    }

    public void SaveFailed(StoreRecord store, string? user, string reason)
    {
    }

    public void TokenProblem(StoreRecord store, string reason)
    {
    }

    public void LeftUnsaved(StoreRecord store, string? user)
    {
    }

    public void ModeChanged(StoreRecord store, string fromMode, string toMode, string by)
    {
    }
}
