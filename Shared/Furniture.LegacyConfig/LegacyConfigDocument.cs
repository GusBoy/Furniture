using System.Configuration;
using System.Reflection;
using System.Xml.Linq;

namespace Furniture.LegacyConfig;

/// <summary>
/// An old .NET Framework config file (app.config, Web.config) on .NET 10. Legacy code reads it through
/// System.Configuration, which on .NET reads "{entry assembly}.dll.config" and rejects sections that nothing declares
/// (system.net, system.web: machine.config declared them on .NET Framework) and declarations whose type is not there
/// (EntityFramework 6). <see cref="Prepare"/> makes the old file readable without touching any value.
/// </summary>
public static class LegacyConfigDocument
{
    /// <summary>The type that makes System.Configuration skip a section.</summary>
    public const string IgnoreSectionType = "System.Configuration.IgnoreSection, System.Configuration.ConfigurationManager";

    /// <summary>The top-level sections .NET 10's System.Configuration knows without a declaration.</summary>
    private static readonly HashSet<string> KnownSections = new(StringComparer.Ordinal)
    {
        "configSections", "appSettings", "connectionStrings", "configProtectedData", "startup", "runtime", "windows",
        "assemblyBinding", "satelliteassemblies", "mscorlib", "system.diagnostics", "system.runtime.remoting",
    };

    /// <summary>
    /// A copy of <paramref name="legacy"/> with a &lt;configSections&gt; entry for every top-level section .NET 10 does not
    /// know: system.net/mailSettings/smtp → <paramref name="smtpSectionType"/> when given, every other one →
    /// IgnoreSection. A declared section whose type cannot be loaded here is switched to IgnoreSection too. appSettings,
    /// startup and runtime are left as they are; no value is changed.
    /// </summary>
    public static XDocument Prepare(XDocument legacy, string? smtpSectionType = null)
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

        IgnoreUnloadable(sections, smtpSectionType);

        var declared = Declared(sections);
        foreach (var element in root.Elements().Where(e => e != sections).ToArray())
        {
            var name = element.Name.LocalName;
            if (KnownSections.Contains(name) || declared.Contains(name))
            {
                continue;
            }

            sections.Add(name == "system.net" ? SystemNetGroup(ns, element, smtpSectionType) : Ignored(ns, name));
            declared.Add(name);
        }

        return copy;
    }

    /// <summary>What stops System.Configuration from reading the file: missing, unreadable, or a section nothing declares.</summary>
    public static IReadOnlyList<string> Problems(string path, string sourceName)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (!File.Exists(path))
        {
            return [$"The legacy config file {Path.GetFileName(path)} is missing; copy {sourceName} there with --prepare-config."];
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
        }
        catch (ConfigurationErrorsException ex)
        {
            problems.Add(CannotRead(path, ex));
        }

        return problems;
    }

    /// <summary>The message for a file System.Configuration refused.</summary>
    public static string CannotRead(string path, ConfigurationErrorsException error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return $"System.Configuration cannot read {Path.GetFileName(path)}: {error.BareMessage}";
    }

    /// <summary>The file System.Configuration reads in this process ("{entry assembly}.dll.config").</summary>
    public static string DefaultPath(string fallbackFileName) =>
        AppContext.GetData("APP_CONFIG_FILE") as string
        ?? (Assembly.GetEntryAssembly()?.Location is { Length: > 0 } entry
            ? entry + ".config"
            : Path.Combine(AppContext.BaseDirectory, fallbackFileName));

    private static HashSet<string> Declared(XElement sections) =>
        sections.Elements()
            .Where(e => e.Name.LocalName is "section" or "sectionGroup")
            .Select(e => (string?)e.Attribute("name"))
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);

    private static XElement Ignored(XNamespace ns, string name) =>
        new(ns + "section", new XAttribute("name", name), new XAttribute("type", IgnoreSectionType));

    /// <summary>system.net as .NET Framework's machine.config declared it, as far as legacy code reads it.</summary>
    private static XElement SystemNetGroup(XNamespace ns, XElement systemNet, string? smtpSectionType)
    {
        var group = new XElement(ns + "sectionGroup", new XAttribute("name", "system.net"));
        foreach (var child in systemNet.Elements().Select(e => e.Name.LocalName).Distinct(StringComparer.Ordinal))
        {
            if (child == "mailSettings")
            {
                group.Add(new XElement(ns + "sectionGroup", new XAttribute("name", "mailSettings"),
                    new XElement(ns + "section", new XAttribute("name", "smtp"), new XAttribute("type", smtpSectionType ?? IgnoreSectionType))));
            }
            else
            {
                group.Add(Ignored(ns, child));
            }
        }

        return group;
    }

    /// <summary>Switches every declared section whose type is not there on .NET 10 (EntityFramework 6 and the like) to IgnoreSection.</summary>
    private static void IgnoreUnloadable(XElement sections, string? smtpSectionType)
    {
        foreach (var section in sections.Descendants().Where(e => e.Name.LocalName == "section"))
        {
            var type = section.Attribute("type");
            if (type is null || type.Value == IgnoreSectionType || type.Value == smtpSectionType || Loads(type.Value))
            {
                continue;
            }

            type.Value = IgnoreSectionType;
        }
    }

    private static bool Loads(string typeName)
    {
        try
        {
            return Type.GetType(typeName, throwOnError: false) is not null;
        }
        catch (Exception ex) when (ex is IOException or BadImageFormatException or ArgumentException or TypeLoadException)
        {
            return false;
        }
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
}
