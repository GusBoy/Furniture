using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Filters;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FurnitureWorker.Application.Work;

/// <summary>
/// The legacy WorkController: box lookup for the shipping-rate apps, and start/status of a store's filter run for the
/// filter admin. Every call needs the Client_Id header to equal Worker:ClientKey (the legacy StatusFilter() and
/// GetFilterDomains() skipped that check; all their callers send it). The filter calls also need the store's login.
/// </summary>
public sealed partial class WorkApi(
    IOptionsMonitor<WorkerOptions> options, IFilterStoreSource stores, IFilterFeed feed, SkuBoxCache boxes, JobRunner runner,
    ILogger<WorkApi> logger)
{
    /// <summary>The job name of a store's filter run, shared with the runner (one run per store).</summary>
    public static string FilterJob(string storeId) => "Filter:" + storeId;

    public WorkReply GetBoxes(string? clientId, IReadOnlyCollection<string>? skus)
    {
        if (!KeyMatches(clientId))
        {
            return WorkReply.Text(WorkMessages.AccessDenied);
        }

        var found = skus is null ? [] : boxes.Find(skus);
        return found.Count == 0 ? WorkReply.Text(WorkMessages.NotFound) : new WorkReply(found);
    }

    /// <param name="runToken">Stops the started run (the worker's stop token, not the request's).</param>
    public async Task<WorkReply> RunFilterAsync(string? clientId, string? login, string? id, CancellationToken runToken, CancellationToken cancellationToken)
    {
        if (!KeyMatches(clientId))
        {
            return WorkReply.Text(WorkMessages.AccessDenied);
        }

        try
        {
            if (await OwnStoreAsync(login, id, cancellationToken).ConfigureAwait(false) is not { } store)
            {
                return WorkReply.Text(WorkMessages.AccessDenied);
            }

            var storeId = store.StoreId;
            if (!runner.TryStart(FilterJob(storeId), ct => feed.RunAsync(storeId, ct), runToken, out var since))
            {
                return WorkReply.Text(RunningSince(since));
            }

            LogFilterStarted(storeId, since);
            return WorkReply.Text(WorkMessages.Executed);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
#pragma warning disable CA1031 // The caller gets a plain error; the details go to the log only.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogStoresFailed(ex, nameof(RunFilterAsync));
            return WorkReply.Text(WorkMessages.ServiceError);
        }
    }

    public async Task<WorkReply> StatusFilterAsync(string? clientId, string? login, string? id, CancellationToken cancellationToken)
    {
        if (!KeyMatches(clientId))
        {
            return WorkReply.Text(WorkMessages.AccessDenied);
        }

        try
        {
            return await OwnStoreAsync(login, id, cancellationToken).ConfigureAwait(false) is { } store
                ? WorkReply.Text(StatusOf(store.StoreId))
                : WorkReply.Text(WorkMessages.AccessDenied);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
#pragma warning disable CA1031 // The caller gets a plain error; the details go to the log only.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogStoresFailed(ex, nameof(StatusFilterAsync));
            return WorkReply.Text(WorkMessages.ServiceError);
        }
    }

    /// <summary>StatusFilter with no id: every store of the login with its status.</summary>
    public async Task<WorkReply> StatusAllAsync(string? clientId, string? login, CancellationToken cancellationToken)
    {
        if (!KeyMatches(clientId))
        {
            return WorkReply.Text(WorkMessages.AccessDenied);
        }

        try
        {
            var list = (await StoresOfAsync(login, cancellationToken).ConfigureAwait(false))
                .Select(s => new DomainInfo(s.Name, s.Domain, s.StoreId, s.WebDavPath, false, false, StatusOf(s.StoreId), "---"))
                .ToArray();
            return new WorkReply(list);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
#pragma warning disable CA1031 // The caller gets a plain error; the details go to the log only.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogStoresFailed(ex, nameof(StatusAllAsync));
            return WorkReply.Text(WorkMessages.ServiceError);
        }
    }

    public async Task<WorkReply> GetFilterDomainsAsync(string? clientId, string? login, CancellationToken cancellationToken)
    {
        if (!KeyMatches(clientId))
        {
            return WorkReply.Text(WorkMessages.AccessDenied);
        }

        try
        {
            var list = (await StoresOfAsync(login, cancellationToken).ConfigureAwait(false))
                .Select(s => new DomainInfo(
                    s.Name, s.Domain, s.StoreId, s.WebDavPath, s.DontLoadProductsFromSubCats, s.DontAddCatsToFilter, null, null))
                .ToArray();
            return new WorkReply(list);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
#pragma warning disable CA1031 // The caller gets a plain error; the details go to the log only.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogStoresFailed(ex, nameof(GetFilterDomainsAsync));
            return WorkReply.Text(WorkMessages.DomainsError);
        }
    }

    /// <summary>Compares the header with the key in constant time; an empty key lets nobody in.</summary>
    private bool KeyMatches(string? clientId)
    {
        var key = options.CurrentValue.ClientKey;
        if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(clientId))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(clientId), Encoding.UTF8.GetBytes(key));
    }

    private async Task<IReadOnlyList<FilterStore>> StoresOfAsync(string? login, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(login))
        {
            return [];
        }

        var all = await stores.ListAsync(cancellationToken).ConfigureAwait(false);
        return all.Where(s => string.Equals(s.Logins, login, StringComparison.Ordinal)).ToArray();
    }

    private async Task<FilterStore?> OwnStoreAsync(string? login, string? id, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        var own = await StoresOfAsync(login, cancellationToken).ConfigureAwait(false);
        return own.FirstOrDefault(s => string.Equals(s.StoreId, id, StringComparison.Ordinal));
    }

    private string StatusOf(string storeId) =>
        runner.BusySince(FilterJob(storeId)) is { } since ? RunningSince(since) : WorkMessages.NotRunning;

    private static string RunningSince(DateTimeOffset since) =>
        WorkMessages.RunningSince + since.UtcDateTime.ToString(CultureInfo.CurrentCulture);

    [LoggerMessage(Level = LogLevel.Information, Message = "Filter run started for store {StoreId} at {At}")]
    private partial void LogFilterStarted(string storeId, DateTimeOffset at);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Call} failed reading the filter stores")]
    private partial void LogStoresFailed(Exception exception, string call);
}
