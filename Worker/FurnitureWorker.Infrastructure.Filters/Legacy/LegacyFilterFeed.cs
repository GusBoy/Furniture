using FurnitureCommon;
using FurnitureService.Filter;
using FurnitureWorker.Application.Filters;
using LegacyProgram = FurnitureService.Program;

namespace FurnitureWorker.Infrastructure.Legacy;

/// <summary>One store's filter run, as the legacy WorkController started it (FeedRun.Start(storeId, "WorkController")).</summary>
public sealed class LegacyFilterFeed(IFilterSettingsStore records) : IFilterFeed
{
    private const string Log = "WorkController";

    public Task RunAsync(string storeId, CancellationToken cancellationToken) => Task.Run(() =>
    {
        FeedRun.Start(records, storeId, Log);
        LegacyProgram.LogIt(LegacyProgram.LogType.Info, "WorkController.Loaded: " + storeId, Log);
    }, cancellationToken);
}
