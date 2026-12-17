using System.Xml.Linq;
using Admin.Tests.Fakes;
using Furniture.LegacyConfig;

namespace Admin.Tests.LegacyConfig;

/// <summary>The shared --prepare-config logic, as the admin sites use it on the old Web.config files.</summary>
public sealed class LegacyConfigDocumentTests
{
    private const string IgnoreSection = "System.Configuration.IgnoreSection, System.Configuration.ConfigurationManager";

    [Fact]
    public void Declares_the_sections_dotnet10_does_not_know()
    {
        var prepared = LegacyConfigDocument.Prepare(Configs.Document());
        var sections = prepared.Root!.Element("configSections")!;

        Assert.Equal("configSections", prepared.Root!.Elements().First().Name.LocalName);
        foreach (var name in new[] { "system.web", "system.webServer", "system.codedom" })
        {
            Assert.Contains(sections.Elements("section"), s => (string?)s.Attribute("name") == name && (string?)s.Attribute("type") == IgnoreSection);
        }

        Assert.DoesNotContain(sections.Elements("section"), s => (string?)s.Attribute("name") is "appSettings" or "runtime");
    }

    [Fact]
    public void A_declared_section_whose_type_cannot_load_on_dotnet10_is_ignored()
    {
        // ClientWeb's Web.config declares entityFramework with the EF6 type, which is not there on .NET 10.
        var prepared = LegacyConfigDocument.Prepare(Configs.Document());
        var entityFramework = prepared.Root!.Element("configSections")!.Elements("section")
            .Single(s => (string?)s.Attribute("name") == "entityFramework");

        Assert.Equal(IgnoreSection, (string?)entityFramework.Attribute("type"));
    }

    [Fact]
    public void A_declared_section_whose_type_loads_is_kept()
    {
        var legacy = XDocument.Parse("""
            <configuration>
              <configSections><section name="custom" type="System.Configuration.AppSettingsSection, System.Configuration.ConfigurationManager" /></configSections>
              <custom />
            </configuration>
            """);

        var custom = LegacyConfigDocument.Prepare(legacy).Root!.Element("configSections")!.Element("section")!;

        Assert.Equal("System.Configuration.AppSettingsSection, System.Configuration.ConfigurationManager", (string?)custom.Attribute("type"));
    }

    [Fact]
    public void No_value_is_changed()
    {
        var legacy = Configs.Document();
        var prepared = LegacyConfigDocument.Prepare(legacy);

        var before = legacy.Root!.Elements().Where(e => e.Name.LocalName != "configSections").Select(e => e.ToString());
        var after = prepared.Root!.Elements().Where(e => e.Name.LocalName != "configSections").Select(e => e.ToString());
        Assert.Equal(before, after);
    }

    [Fact]
    public void Preparing_twice_changes_nothing_more()
    {
        var once = LegacyConfigDocument.Prepare(Configs.Document());

        Assert.Equal(once.ToString(), LegacyConfigDocument.Prepare(once).ToString());
    }

    [Fact]
    public void System_net_smtp_gets_the_given_type()
    {
        var legacy = XDocument.Parse("<configuration><system.net><mailSettings><smtp /></mailSettings><settings /></system.net></configuration>");

        var group = LegacyConfigDocument.Prepare(legacy, "Some.SmtpSection, Some").Root!.Element("configSections")!.Element("sectionGroup")!;

        Assert.Equal("system.net", (string?)group.Attribute("name"));
        Assert.Equal("Some.SmtpSection, Some", (string?)group.Element("sectionGroup")!.Element("section")!.Attribute("type"));
        Assert.Contains(group.Elements("section"), s => (string?)s.Attribute("name") == "settings");
    }

    [Fact]
    public void System_net_smtp_is_ignored_without_a_type()
    {
        var legacy = XDocument.Parse("<configuration><system.net><mailSettings><smtp /></mailSettings></system.net></configuration>");

        var smtp = LegacyConfigDocument.Prepare(legacy).Root!.Element("configSections")!.Element("sectionGroup")!
            .Element("sectionGroup")!.Element("section")!;

        Assert.Equal(IgnoreSection, (string?)smtp.Attribute("type"));
    }

    [Fact]
    public void A_file_without_a_root_is_refused() =>
        Assert.Throws<FormatException>(() => LegacyConfigDocument.Prepare(new XDocument()));

    [Fact]
    public void The_old_web_config_is_unreadable_before_and_readable_after()
    {
        using var raw = Configs.File(Configs.WebConfig());
        Assert.NotEmpty(LegacyConfigDocument.Problems(raw.Path, "Web.config"));

        using var prepared = Configs.File(LegacyConfigDocument.Prepare(Configs.Document()).ToString());
        Assert.Empty(LegacyConfigDocument.Problems(prepared.Path, "Web.config"));
    }

    [Fact]
    public void A_missing_file_says_what_to_copy_there()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".config");

        var problem = Assert.Single(LegacyConfigDocument.Problems(path, "Web.config of the old site"));

        Assert.Equal($"The legacy config file {Path.GetFileName(path)} is missing; copy Web.config of the old site there with --prepare-config.", problem);
    }

    [Fact]
    public void The_default_path_falls_back_to_the_given_name() =>
        Assert.EndsWith(".config", LegacyConfigDocument.DefaultPath("Admin.Furniture5.Web.dll.config"), StringComparison.Ordinal);
}
