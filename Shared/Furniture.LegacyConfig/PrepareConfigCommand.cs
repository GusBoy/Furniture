using System.Xml;
using System.Xml.Linq;

namespace Furniture.LegacyConfig;

/// <summary>What one host's --prepare-config reads and writes.</summary>
/// <param name="SourceName">The old file, as the usage text names it (FurnitureService.exe.config, Web.config).</param>
/// <param name="DefaultTarget">Where the prepared copy goes without --out.</param>
/// <param name="Prepare">How the copy is made (see <see cref="LegacyConfigDocument.Prepare"/>).</param>
public sealed record PrepareConfigSpec(string SourceName, string DefaultTarget, Func<XDocument, XDocument> Prepare);

/// <summary><c>--prepare-config &lt;old config&gt; [--out &lt;file&gt;] [--force]</c>, shared by the .NET 10 hosts.</summary>
public static class PrepareConfigCommand
{
    /// <summary>Runs the command when it is in <paramref name="args"/>; returns the exit code, or null for other commands.</summary>
    public static int? Run(string[] args, PrepareConfigSpec spec, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(spec);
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
            error.WriteLine($"Usage: --prepare-config <{spec.SourceName}> [--out <file>] [--force]");
            return 2;
        }

        var target = ValueAfter(args, Array.IndexOf(args, "--out")) ?? spec.DefaultTarget;
        if (File.Exists(target) && !args.Contains("--force", StringComparer.Ordinal))
        {
            error.WriteLine($"{target} already exists; add --force to replace it.");
            return 2;
        }

        XDocument prepared;
        try
        {
            prepared = spec.Prepare(XDocument.Load(source, LoadOptions.PreserveWhitespace));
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

    /// <summary>The argument after position <paramref name="at"/>, unless it is missing or another option.</summary>
    public static string? ValueAfter(string[] args, int at)
    {
        ArgumentNullException.ThrowIfNull(args);
        return at >= 0 && at + 1 < args.Length && !args[at + 1].StartsWith("--", StringComparison.Ordinal) ? args[at + 1] : null;
    }
}
