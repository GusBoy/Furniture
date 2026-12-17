using System.Xml;
using System.Xml.Linq;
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
    public static int? PrepareConfig(string[] args, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        var at = Array.IndexOf(args, "--prepare-config");
        if (at < 0)
        {
            return null;
        }

        var source = ValueAfter(args, at);
        if (string.IsNullOrEmpty(source))
        {
            error.WriteLine("Usage: --prepare-config <FurnitureService.exe.config> [--out <file>] [--force]");
            return 2;
        }

        var target = ValueAfter(args, Array.IndexOf(args, "--out"))
            ?? Path.Combine(AppContext.BaseDirectory, "FurnitureWorker.Host.dll.config");
        if (File.Exists(target) && !args.Contains("--force", StringComparer.Ordinal))
        {
            error.WriteLine($"{target} already exists; add --force to replace it.");
            return 2;
        }

        XDocument prepared;
        try
        {
            prepared = LegacyConfigFile.Prepare(XDocument.Load(source, LoadOptions.PreserveWhitespace));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException or FormatException)
        {
            error.WriteLine($"Cannot read {source}: {ex.Message}");
            return 2;
        }

        // Write next to the target first, so a failure never leaves half a config behind.
        var temp = target + ".tmp";
        prepared.Save(temp);
        File.Move(temp, target, overwrite: true);
        output.WriteLine($"Wrote {target}. No value was changed; check it with the service stopped before you start it.");
        return 0;
    }

    /// <summary>The job names after --run-once, or null when the command is not given.</summary>
    public static string? RunOnceNames(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var at = Array.IndexOf(args, "--run-once");
        return at < 0 ? null : ValueAfter(args, at) ?? string.Empty;
    }

    /// <summary>The argument after position <paramref name="at"/>, unless it is missing or another option.</summary>
    private static string? ValueAfter(string[] args, int at) =>
        at >= 0 && at + 1 < args.Length && !args[at + 1].StartsWith("--", StringComparison.Ordinal) ? args[at + 1] : null;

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
