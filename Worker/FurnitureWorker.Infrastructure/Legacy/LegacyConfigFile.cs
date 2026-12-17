using System.Configuration;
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
    public static XDocument Prepare(XDocument legacy)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        var copy = new XDocument(legacy);
        var root = copy.Root ?? throw new FormatException("The config file has no root element.");
        var ns = root.Name.Namespace;

        var sections = root.Elements().FirstOrDefault(e => e.Name.LocalName == "configSections");
        if (sections is null)
        {
            sections = new XElement(ns + "configSections");
            root.AddFirst(sections);
        }
        else if (root.Elements().First() != sections)
        {
            sections.Remove();
            root.AddFirst(sections);
        }

        var declared = Declared(sections);
        foreach (var element in root.Elements().Where(e => e != sections).ToArray())
        {
            var name = element.Name.LocalName;
            if (KnownSections.Contains(name) || declared.Contains(name))
            {
                continue;
            }

            sections.Add(name == "system.net" ? SystemNetGroup(ns, element) : Ignored(ns, name));
            declared.Add(name);
        }

        return copy;
    }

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

    /// <summary>What stops the job code from reading the file: missing, unreadable by System.Configuration, or no AshleySql.</summary>
    public static IReadOnlyList<string> Problems(string path)
    {
        if (!File.Exists(path))
        {
            return [$"The legacy config file {Path.GetFileName(path)} is missing; copy FurnitureService.exe.config there with --prepare-config."];
        }

        var problems = new List<string>();
        try
        {
            var config = ConfigurationManager.OpenMappedExeConfiguration(
                new ExeConfigurationFileMap { ExeConfigFilename = path }, ConfigurationUserLevel.None);
            CollectUndeclared(config.Sections, string.Empty, problems);
            foreach (ConfigurationSectionGroup group in config.SectionGroups)
            {
                CollectUndeclared(group, problems);
            }

            if (config.AppSettings.Settings["AshleySql"] is null)
            {
                problems.Add("appSettings has no AshleySql; the job code cannot reach the database.");
            }
        }
        catch (ConfigurationErrorsException ex)
        {
            problems.Add($"System.Configuration cannot read {Path.GetFileName(path)}: {ex.BareMessage}");
        }

        return problems;
    }

    /// <summary>The top-level sections .NET 10's System.Configuration knows without a declaration.</summary>
    private static readonly HashSet<string> KnownSections = new(StringComparer.Ordinal)
    {
        "configSections", "appSettings", "connectionStrings", "configProtectedData", "startup", "runtime", "windows",
        "assemblyBinding", "satelliteassemblies", "mscorlib", "system.diagnostics", "system.runtime.remoting",
    };

    private const string IgnoreSectionType = "System.Configuration.IgnoreSection, System.Configuration.ConfigurationManager";

    private const string SmtpSectionType = "System.Net.Configuration.SmtpSection, FurnitureWorker.LegacyJobs";

    private static HashSet<string> Declared(XElement sections) =>
        sections.Elements()
            .Where(e => e.Name.LocalName is "section" or "sectionGroup")
            .Select(e => (string?)e.Attribute("name"))
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);

    private static XElement Ignored(XNamespace ns, string name) =>
        new(ns + "section", new XAttribute("name", name), new XAttribute("type", IgnoreSectionType));

    /// <summary>system.net as .NET Framework's machine.config declared it, as far as the job code reads it.</summary>
    private static XElement SystemNetGroup(XNamespace ns, XElement systemNet)
    {
        var group = new XElement(ns + "sectionGroup", new XAttribute("name", "system.net"));
        foreach (var child in systemNet.Elements().Select(e => e.Name.LocalName).Distinct(StringComparer.Ordinal))
        {
            if (child == "mailSettings")
            {
                group.Add(new XElement(ns + "sectionGroup", new XAttribute("name", "mailSettings"),
                    new XElement(ns + "section", new XAttribute("name", "smtp"), new XAttribute("type", SmtpSectionType))));
            }
            else
            {
                group.Add(Ignored(ns, child));
            }
        }

        return group;
    }

    private static void CollectUndeclared(ConfigurationSectionGroup group, List<string> problems)
    {
        CollectUndeclared(group.Sections, group.SectionGroupName + "/", problems);
        foreach (ConfigurationSectionGroup inner in group.SectionGroups)
        {
            CollectUndeclared(inner, problems);
        }
    }

    private static void CollectUndeclared(ConfigurationSectionCollection sections, string prefix, List<string> problems)
    {
        foreach (string key in sections.Keys)
        {
            if (sections[key] is DefaultSection)
            {
                problems.Add($"Section {prefix}{key} is not declared, so System.Configuration cannot read the file; run --prepare-config.");
            }
        }
    }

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
