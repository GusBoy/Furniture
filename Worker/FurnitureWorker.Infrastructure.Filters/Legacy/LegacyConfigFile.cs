using System.Configuration;
using System.Xml.Linq;
using Furniture.LegacyConfig;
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
    public static string DefaultPath => LegacyConfigDocument.DefaultPath("FurnitureWorker.Host.dll.config");

    /// <summary>
    /// A copy of the legacy config with a &lt;configSections&gt; entry for every section .NET 10 does not know:
    /// system.net/mailSettings/smtp → the SmtpSection shim the job code reads, every other one → IgnoreSection.
    /// appSettings, startup and runtime are left as they are; no value is changed.
    /// </summary>
    public static XDocument Prepare(XDocument legacy) => LegacyConfigDocument.Prepare(legacy, SmtpSectionType);

    /// <summary>The appSettings of the file that the new host reads, under their new paths (see <see cref="KeyMap"/>).</summary>
    public static IEnumerable<KeyValuePair<string, string?>> ReadWorkerSettings(string path)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        var appSettings = XDocument.Load(path).Root?.Elements().FirstOrDefault(e => e.Name.LocalName == "appSettings");
        var values = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var entry in appSettings?.Elements() ?? [])
        {
            var key = (string?)entry.Attribute("key");
            switch (entry.Name.LocalName)
            {
                case "add" when key is not null && KeyMap.TryGetValue(key, out var target):
                    values[target] = (string?)entry.Attribute("value") ?? string.Empty;
                    break;
                case "remove" when key is not null && KeyMap.TryGetValue(key, out var removed):
                    values.Remove(removed);
                    break;
                case "clear":
                    values.Clear();
                    break;
            }
        }

        return values;
    }

    /// <summary>
    /// What stops the job code from reading the file: missing, unreadable by System.Configuration, or no AshleySql when the host's
    /// jobs use the SQL Server database (<paramref name="requireDatabase"/>; the filter service reads PostgreSQL, AD-F6).
    /// </summary>
    public static IReadOnlyList<string> Problems(string path, bool requireDatabase = true)
    {
        var problems = LegacyConfigDocument.Problems(path, "FurnitureService.exe.config").ToList();
        if (!requireDatabase || !File.Exists(path) || problems.Any(p => p.StartsWith("System.Configuration cannot read", StringComparison.Ordinal)))
        {
            return problems;
        }

        try
        {
            var config = ConfigurationManager.OpenMappedExeConfiguration(
                new ExeConfigurationFileMap { ExeConfigFilename = path }, ConfigurationUserLevel.None);
            if (config.AppSettings.Settings["AshleySql"] is null)
            {
                problems.Add("appSettings has no AshleySql; the job code cannot reach the database.");
            }
        }
        catch (ConfigurationErrorsException ex)
        {
            problems.Add(LegacyConfigDocument.CannotRead(path, ex));
        }

        return problems;
    }

    private const string SmtpSectionType = "System.Net.Configuration.SmtpSection, FurnitureWorker.LegacyFilter";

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
