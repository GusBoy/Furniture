using System.Reflection;
using System.Xml.Linq;
using FurnitureWorker.Application.Jobs;

namespace FurnitureWorker.Infrastructure.Legacy;

/// <summary>
/// The legacy FurnitureService.exe.config on .NET 10. The job code reads it through System.Configuration, which on .NET
/// reads "{entry assembly}.dll.config" (FurnitureWorker.Host.dll.config) and rejects sections that nothing declares
/// (system.net, system.web: machine.config declared them on .NET Framework). <see cref="Prepare"/> makes the old file
/// readable without touching any value; <see cref="ReadWorkerSettings"/> maps the keys the new host reads.
/// </summary>
public static class LegacyConfigFile
{
    /// <summary>Legacy appSettings key → new configuration path. Every other key is read by the job code only.</summary>
    public static IReadOnlyDictionary<string, string> KeyMap { get; } = BuildKeyMap();

    /// <summary>The file System.Configuration reads in this process.</summary>
    public static string DefaultPath =>
        AppContext.GetData("APP_CONFIG_FILE") as string
        ?? (Assembly.GetEntryAssembly()?.Location is { Length: > 0 } entry
            ? entry + ".config"
            : Path.Combine(AppContext.BaseDirectory, "FurnitureWorker.Host.dll.config"));

    /// <summary>
    /// A copy of the legacy config with a &lt;configSections&gt; entry for every section .NET 10 does not know:
    /// system.net/mailSettings/smtp → the SmtpSection shim the job code reads, every other one → IgnoreSection.
    /// appSettings, startup and runtime are left as they are; no value is changed.
    /// </summary>
    public static XDocument Prepare(XDocument legacy) => throw new NotImplementedException();

    /// <summary>The appSettings of the file that the new host reads, under their new paths (see <see cref="KeyMap"/>).</summary>
    public static IEnumerable<KeyValuePair<string, string?>> ReadWorkerSettings(string path) => throw new NotImplementedException();

    /// <summary>What stops the job code from reading the file: missing, unreadable by System.Configuration, or no AshleySql.</summary>
    public static IReadOnlyList<string> Problems(string path) => throw new NotImplementedException();

    private static Dictionary<string, string> BuildKeyMap()
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["ServiceApiUrl"] = "Worker:ApiUrl",
            ["SecretKeyToRunFurnitureService"] = "Worker:ClientKey",
            ["RunActionOnStart"] = "Worker:RunOnStart",
        };
        foreach (var key in JobCatalog.TimeKeys)
        {
            map[key] = "Worker:Schedule:" + key;
        }

        return map;
    }
}
