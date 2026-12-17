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
    public static int? Run(string[] args, PrepareConfigSpec spec, TextWriter output, TextWriter error) =>
        throw new NotImplementedException();

    /// <summary>The argument after position <paramref name="at"/>, unless it is missing or another option.</summary>
    public static string? ValueAfter(string[] args, int at) => throw new NotImplementedException();
}
