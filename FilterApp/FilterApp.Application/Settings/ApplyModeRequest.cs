using FilterApp.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace FilterApp.Application.Settings;

/// <summary>
/// Applies a mode Gus asked for in the console: the same change a save in the app makes to the analytics fields of the settings
/// file, then the storefront config, then analytics_mode_changed with by = "console" (its "shop" carries the new mode, so the
/// analytics store row follows). A request for the mode and sample the store already has changes nothing and counts as applied.
/// </summary>
public sealed partial class ApplyModeRequest(
    IStoreRepository stores, IStoreSettingsStore settings, IStorefrontSetup storefront, IAdminEvents events, ILogger<ApplyModeRequest> logger)
{
    public const string ByConsole = "console";

    public async Task<ModeRequestOutcome> HandleAsync(ModeRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.SampleRate is { } rate && rate is not (> 0 and <= 1))
        {
            return ModeRequestOutcome.Failed;
        }

        var record = await stores.FindAsync(request.Store, cancellationToken).ConfigureAwait(false);
        if (record is null)
        {
            return ModeRequestOutcome.NotInstalled;
        }

        var current = await settings.ReadAsync(request.Store, cancellationToken).ConfigureAwait(false);
        if (current is null)
        {
            return ModeRequestOutcome.NotReady;
        }

        var from = current.CurrentAnalyticsMode();
        var changed = current.ApplyAnalyticsMode(request.Mode);
        if (!changed && !string.Equals(from, request.Mode, StringComparison.Ordinal))
        {
            return ModeRequestOutcome.Failed; // not off, counts or full
        }

        if (request.SampleRate is { } sample && current.AnalyticsSample != sample)
        {
            current.AnalyticsSample = sample;
            changed = true;
        }

        if (!changed)
        {
            return ModeRequestOutcome.Applied;
        }

        try
        {
            await settings.WriteAsync(request.Store, current, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            LogWriteFailed(logger, e, request.Store.Value);
            return ModeRequestOutcome.Failed;
        }

        var to = current.CurrentAnalyticsMode();
        LogApplied(logger, request.Store.Value, from, to);
        events.ModeChanged(record, from, to, ByConsole);
        if (record.CanCallApi && !await storefront.PublishConfigAsync(record, createIfMissing: false, cancellationToken).ConfigureAwait(false))
        {
            return ModeRequestOutcome.Failed;
        }

        return ModeRequestOutcome.Applied;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Store {Store}: analytics mode {From} -> {To} on a console request")]
    private static partial void LogApplied(ILogger logger, string store, string from, string to);

    [LoggerMessage(Level = LogLevel.Error, Message = "Store {Store}: writing the settings for a console mode request failed")]
    private static partial void LogWriteFailed(ILogger logger, Exception exception, string store);
}
