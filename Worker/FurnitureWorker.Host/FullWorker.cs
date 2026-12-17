using FurnitureWorker.Hosting;
using FurnitureWorker.Infrastructure;

namespace FurnitureWorker.Host;

/// <summary>The full worker: every legacy job (furniture and StartFilter) and the whole Work API, GetBoxes included.</summary>
public static class FullWorker
{
    public static WorkerHostParts Parts { get; } = new(
        "FurnitureWorker", HostCommands.FullWorkerConfigFile, services => services.AddWorkerInfrastructure(), ServesBoxes: true);
}
