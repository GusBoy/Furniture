using BigCommerceAPI;
using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FilterApp.Infrastructure.Analytics;
using FilterApp.Infrastructure.Options;
using FilterApp.Infrastructure.Storage;
using FurnitureService.Filter;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FilterApp.Infrastructure.BigCommerce;

/// <summary>
/// The Storefront token and the Script Manager tags through the legacy, synchronous BcApi and the shared
/// StorefrontTokenService / FilterConfigPublisher (the same code the update service runs), so behaviour does not change.
/// Trade-off until phase 5: the BigCommerce calls block a thread for their duration (timeout ApiTimeoutSeconds); the
/// interface is already async, so the async client replaces this class without touching the use cases.
/// Platform errors are logged and reported, never thrown, as in the legacy app.
/// </summary>
public sealed partial class BigCommerceStorefrontSetup(
    FileStoreSettingsStore files,
    IOptions<BigCommerceOptions> bigCommerce,
    IOptions<FilterScriptOptions> script,
    IOptions<AnalyticsOptions> analytics,
    TimeProvider timeProvider,
    ILogger<BigCommerceStorefrontSetup> logger) : IStorefrontSetup
{
    private readonly FilterConfigPublisher publisher = new();

    public Task<TokenCheck> EnsureTokenAsync(StoreRecord store, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        cancellationToken.ThrowIfCancellationRequested();

        var service = new StorefrontTokenService(
            message => LogLegacy(logger, store.Store.Value, message),
            () => timeProvider.GetUtcNow(),
            TokenLifetime.App);
        var outcome = service.EnsureTokenInFile(Api(store), store.Store.Value, files.PathFor(store.Store));

        return Task.FromResult(outcome switch
        {
            StorefrontTokenOutcome.Issued => TokenCheck.Issued,
            StorefrontTokenOutcome.MissingScope => TokenCheck.MissingScope,
            StorefrontTokenOutcome.Failed => TokenCheck.Failed,
            _ => TokenCheck.Unchanged,
        });
    }

    public async Task<bool> PublishConfigAsync(StoreRecord store, bool createIfMissing, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        var options = script.Value;
        if (!options.IsConfigured)
        {
            return true;
        }

        try
        {
            var settings = await files.ReadAsync(store.Store, cancellationToken).ConfigureAwait(false);
            if (settings is null)
            {
                return true;
            }

            var result = publisher.Publish(Api(store), settings, options.Version,
                FilterConfigPublisher.ScriptUrl(options.BaseUrl, options.Version), createIfMissing,
                analyticsEndpoint: analytics.Value.StorefrontUrl?.ToString());
            LogPublished(logger, store.Store.Value, result.Config, result.Main);
            return true;
        }
#pragma warning disable CA1031 // The legacy client throws plain exceptions; a failed publish is retried on the next save.
        catch (Exception e) when (e is not OperationCanceledException)
#pragma warning restore CA1031
        {
            LogFailed(logger, e, "publishing the page config", store.Store.Value);
            return false;
        }
    }

    public Task<bool> RemoveTagsAsync(StoreRecord store, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var removed = FilterConfigPublisher.RemoveTags(Api(store));
            LogRemoved(logger, store.Store.Value, removed);
            return Task.FromResult(true);
        }
#pragma warning disable CA1031 // See PublishConfigAsync; the uninstall goes on either way.
        catch (Exception e)
#pragma warning restore CA1031
        {
            LogFailed(logger, e, "removing the page tags", store.Store.Value);
            return Task.FromResult(false);
        }
    }

    private BcApi Api(StoreRecord store) =>
        new(store.ClientId, store.Store.Value, store.AccessToken, bigCommerce.Value.ApiTimeoutSeconds * 1000);

    [LoggerMessage(Level = LogLevel.Information, Message = "Store {Store}: {Message}")]
    private static partial void LogLegacy(ILogger logger, string store, string message);

    [LoggerMessage(Level = LogLevel.Information, Message = "Store {Store}: page config {Config}, script {Main}")]
    private static partial void LogPublished(ILogger logger, string store, TagAction config, TagAction main);

    [LoggerMessage(Level = LogLevel.Information, Message = "Store {Store}: removed tags {Tags}")]
    private static partial void LogRemoved(ILogger logger, string store, IReadOnlyCollection<string> tags);

    [LoggerMessage(Level = LogLevel.Error, Message = "Store {Store}: {Step} failed")]
    private static partial void LogFailed(ILogger logger, Exception exception, string step, string store);
}
