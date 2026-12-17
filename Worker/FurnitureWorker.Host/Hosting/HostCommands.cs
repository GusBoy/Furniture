using Furniture.LegacyConfig;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Infrastructure.Legacy;

namespace FurnitureWorker.Host.Hosting;

/// <summary>
/// The two commands of the host:
/// <c>--prepare-config &lt;FurnitureService.exe.config&gt; [--out &lt;file&gt;] [--force]</c> writes the old config, made
/// readable on .NET 10, as FurnitureWorker.Host.dll.config (next to the host by default), and
/// <c>--run-once &lt;job[,job...]&gt;</c> runs jobs now and exits (exit code: 0 done, 1 a job failed, 2 unknown job).
/// </summary>
public static partial class HostCommands
{
    /// <summary>Runs --prepare-config when it is in <paramref name="args"/>; returns the exit code, or null for other commands.</summary>
    public static int? PrepareConfig(string[] args, TextWriter output, TextWriter error) =>
        PrepareConfigCommand.Run(args, PrepareSpec, output, error);

    /// <summary>What --prepare-config does for the worker: FurnitureService.exe.config → FurnitureWorker.Host.dll.config.</summary>
    public static PrepareConfigSpec PrepareSpec { get; } = new(
        "FurnitureService.exe.config",
        Path.Combine(AppContext.BaseDirectory, "FurnitureWorker.Host.dll.config"),
        LegacyConfigFile.Prepare);

    /// <summary>The job names after --run-once, or null when the command is not given.</summary>
    public static string? RunOnceNames(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var at = Array.IndexOf(args, "--run-once");
        return at < 0 ? null : PrepareConfigCommand.ValueAfter(args, at) ?? string.Empty;
    }

    public static async Task<int> RunOnceAsync(WebApplication app, string names)
    {
        ArgumentNullException.ThrowIfNull(app);
        LegacyLogBridge.Connect(app.Services.GetRequiredService<ILoggerFactory>());
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("FurnitureWorker.RunOnce");
        var result = await app.Services.GetRequiredService<WorkerOrchestrator>()
            .RunNowAsync(names, CancellationToken.None).ConfigureAwait(false);
        foreach (var unknown in result.Unknown)
        {
            LogUnknown(logger, unknown);
        }

        foreach (var (job, outcome) in result.Outcomes)
        {
            LogOutcome(logger, job, outcome);
        }

        return result.ExitCode;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unknown job {Job}; nothing was run")]
    private static partial void LogUnknown(ILogger logger, string job);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Job}: {Outcome}")]
    private static partial void LogOutcome(ILogger logger, string job, JobOutcome outcome);
}
