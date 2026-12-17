using FurnitureWorker.Hosting;
using FurnitureWorker.Infrastructure;

namespace FurnitureWorker.FilterHost;

/// <summary>The filter-only worker: StartFilter alone, the filter routes of the Work API, no boxes.</summary>
public static class FilterWorker
{
    public const string ConfigFile = "FurnitureWorker.FilterHost.dll.config";

    public static WorkerHostParts Parts { get; } = new(
        "FurnitureFilterWorker", ConfigFile, services => services.AddWorkerFilterInfrastructure(), ServesBoxes: false);
}
