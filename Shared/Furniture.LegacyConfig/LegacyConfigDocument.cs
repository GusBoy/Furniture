using System.Xml.Linq;

namespace Furniture.LegacyConfig;

/// <summary>Makes an old config file readable by System.Configuration on .NET 10 and says what still stops it.</summary>
public static class LegacyConfigDocument
{
    /// <summary>
    /// A copy of <paramref name="legacy"/> with a &lt;configSections&gt; entry for every top-level section .NET 10 does not
    /// know: system.net/mailSettings/smtp → <paramref name="smtpSectionType"/> when given, every other one →
    /// IgnoreSection. No value is changed.
    /// </summary>
    public static XDocument Prepare(XDocument legacy, string? smtpSectionType = null) => throw new NotImplementedException();

    /// <summary>What stops System.Configuration from reading the file: missing, or a section nothing declares.</summary>
    public static IReadOnlyList<string> Problems(string path, string sourceName) => throw new NotImplementedException();

    /// <summary>The file System.Configuration reads in this process ("{entry assembly}.dll.config").</summary>
    public static string DefaultPath(string fallbackFileName) => throw new NotImplementedException();
}
