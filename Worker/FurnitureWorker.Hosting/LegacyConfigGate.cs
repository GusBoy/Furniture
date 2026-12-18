using FurnitureWorker.Application.Options;
using FurnitureWorker.Infrastructure.Legacy;
using Microsoft.Extensions.Options;

namespace FurnitureWorker.Hosting;

/// <summary>
/// Stops the start, with the reason, when the job code could not read its config file ("{host}.dll.config",
/// made with --prepare-config). Without it the first job would fail hours later on a missing connection string.
/// </summary>
internal sealed partial class LegacyConfigGate(
    IOptions<WorkerOptions> options, WorkerHostParts parts, ILogger<LegacyConfigGate> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.RequireLegacyConfig)
        {
            return Task.CompletedTask;
        }

        var path = LegacyConfigFile.DefaultPath;
        var problems = LegacyConfigFile.Problems(path, parts.UsesLegacyDatabase);
        if (problems.Count == 0)
        {
            return Task.CompletedTask;
        }

        var reason = string.Join("; ", problems);
        LogBlocked(path, reason);
        throw new InvalidOperationException(
            "The legacy config file cannot be used: " + reason + ". Run: " + HostName(parts) + " --prepare-config <FurnitureService.exe.config>");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static string HostName(WorkerHostParts parts) =>
        parts.ConfigFileName.EndsWith(".dll.config", StringComparison.OrdinalIgnoreCase)
            ? parts.ConfigFileName[..^".dll.config".Length]
            : parts.ConfigFileName;

    [LoggerMessage(Level = LogLevel.Critical, Message = "Legacy config {Path} cannot be used: {Reason}")]
    private partial void LogBlocked(string path, string reason);
}
