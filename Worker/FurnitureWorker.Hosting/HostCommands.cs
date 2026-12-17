using Furniture.LegacyConfig;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Infrastructure.Legacy;

namespace FurnitureWorker.Hosting;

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
        PrepareConfig(args, FullWorkerConfigFile, output, error);

    /// <summary>Runs --prepare-config for a host whose legacy settings file is <paramref name="configFileName"/>.</summary>
    public static int? PrepareConfig(string[] args, string configFileName, TextWriter output, TextWriter error) =>
        PrepareConfigCommand.Run(args, PrepareSpecFor(configFileName), output, error);

    /// <summary>The settings file of the full worker host.</summary>
    public const string FullWorkerConfigFile = "FurnitureWorker.Host.dll.config";

    /// <summary>What --prepare-config does for the full worker: FurnitureService.exe.config → FurnitureWorker.Host.dll.config.</summary>
    public static PrepareConfigSpec PrepareSpec { get; } = PrepareSpecFor(FullWorkerConfigFile);

    /// <summary>What --prepare-config does for a host: FurnitureService.exe.config → <paramref name="configFileName"/> next to it.</summary>
    public static PrepareConfigSpec PrepareSpecFor(string configFileName) => new(
        "FurnitureService.exe.config",
        Path.Combine(AppContext.BaseDirectory, configFileName),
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
