using FurnitureWorker.Application.Jobs;

namespace FurnitureWorker.Host.Hosting;

/// <summary>The jobs as a BackgroundService: the orchestrator until the host stops, then the running filter runs drain.</summary>
internal sealed class WorkerService(WorkerOrchestrator orchestrator, JobRunner runner) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => orchestrator.RunAsync(stoppingToken);

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken).ConfigureAwait(false);
        await runner.DrainAsync(cancellationToken).ConfigureAwait(false);
    }
}
