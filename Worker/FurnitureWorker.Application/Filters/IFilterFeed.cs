namespace FurnitureWorker.Application.Filters;

/// <summary>Builds and uploads one store's filter data (the legacy FeedRun.Start(storeId)).</summary>
public interface IFilterFeed
{
    Task RunAsync(string storeId, CancellationToken cancellationToken);
}
