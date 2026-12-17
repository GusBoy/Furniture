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
    TimeProvider time, ILogger<WorkApi> logger)
{
    /// <summary>The job name of a store's filter run, shared with the runner (one run per store).</summary>
    public static string FilterJob(string storeId) => "Filter:" + storeId;

    public WorkReply GetBoxes(string? clientId, IReadOnlyCollection<string>? skus) => throw new NotImplementedException();

    /// <param name="runToken">Stops the started run (the worker's stop token, not the request's).</param>
    public Task<WorkReply> RunFilterAsync(string? clientId, string? login, string? id, CancellationToken runToken, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<WorkReply> StatusFilterAsync(string? clientId, string? login, string? id, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    /// <summary>StatusFilter with no id: every store of the login with its status.</summary>
    public Task<WorkReply> StatusAllAsync(string? clientId, string? login, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<WorkReply> GetFilterDomainsAsync(string? clientId, string? login, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
