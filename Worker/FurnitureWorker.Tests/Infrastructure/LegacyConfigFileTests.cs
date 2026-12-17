using System.Configuration;
using System.Net.Configuration;
using System.Xml.Linq;
using FurnitureWorker.Infrastructure.Legacy;

namespace FurnitureWorker.Tests.Infrastructure;

/// <summary>
/// The legacy FurnitureService.exe.config on .NET 10, with a made-up file in the same shape (no real value is used).
/// </summary>
public sealed class LegacyConfigFileTests : IDisposable
{
    private const string Legacy = """
        <?xml version="1.0" encoding="utf-8"?>
        <configuration>
          <startup><supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.8" /></startup>
          <appSettings>
            <add key="AshleySql" value="Server=test;Database=test" />
            <add key="ServiceApiUrl" value="http://localhost:8090" />
            <add key="SecretKeyToRunFurnitureService" value="test-key" />
            <add key="RunActionOnStart" value="" />
            <add key="AllProcessImportAndExport" value="02:00" />
            <add key="ExportBigCommerceTime" value="" />
            <add key="SomethingElse" value="x" />
          </appSettings>
          <system.net>
            <mailSettings>
              <smtp from="noreply@example.com"><network host="smtp.example.com" port="587" enableSsl="true" /></smtp>
            </mailSettings>
          </system.net>
          <system.web><compilation debug="true" /></system.web>
          <runtime><gcServer enabled="true" /></runtime>
        </configuration>
        """;

    private readonly DirectoryInfo dir = Directory.CreateTempSubdirectory("worker-config-");

    public void Dispose() => dir.Delete(recursive: true);

    private string Write(string name, string content)
    {
        var path = Path.Combine(dir.FullName, name);
        File.WriteAllText(path, content);
        return path;
    }

    private string WritePrepared(string legacy = Legacy) => Write("prepared.config", LegacyConfigFile.Prepare(XDocument.Parse(legacy)).ToString());

    private static Configuration Open(string path) =>
        ConfigurationManager.OpenMappedExeConfiguration(new ExeConfigurationFileMap { ExeConfigFilename = path }, ConfigurationUserLevel.None);

    [Fact]
    public void The_unprepared_legacy_file_has_undeclared_sections_on_NET_10()
    {
        // Why --prepare-config exists: nothing declares system.net and system.web any more. Read through the static
        // ConfigurationManager (as the job code does) such a file fails with "Configuration system failed to
        // initialize" (checked by hand, see phase-5-worker.md); the mapped API shows the cause as DefaultSection.
        var config = Open(Write("legacy.config", Legacy));

        Assert.IsType<DefaultSection>(config.GetSection("system.net"));
        Assert.IsType<DefaultSection>(config.GetSection("system.web"));
        Assert.Null(config.GetSection("system.net/mailSettings/smtp"));
    }

    [Fact]
    public void The_prepared_file_is_read_by_System_Configuration_with_every_value_unchanged()
    {
        var config = Open(WritePrepared());

        Assert.Equal("Server=test;Database=test", config.AppSettings.Settings["AshleySql"].Value);
        Assert.Equal("02:00", config.AppSettings.Settings["AllProcessImportAndExport"].Value);
        var smtp = Assert.IsType<SmtpSection>(config.GetSection("system.net/mailSettings/smtp"));
        Assert.Equal("noreply@example.com", smtp.From);
        Assert.Equal("smtp.example.com", smtp.Network.Host);
        Assert.Equal(587, smtp.Network.Port);
        Assert.True(smtp.Network.EnableSsl);
    }

    [Fact]
    public void Prepare_adds_only_section_declarations_first_and_changes_no_element()
    {
        var before = XDocument.Parse(Legacy);
        var after = LegacyConfigFile.Prepare(XDocument.Parse(Legacy));

        var root = after.Root!;
        Assert.Equal("configSections", root.Elements().First().Name.LocalName);
        Assert.Equal(
            before.Root!.Elements().Select(e => e.ToString()),
            root.Elements().Skip(1).Select(e => e.ToString()));
        var sections = root.Element("configSections")!;
        Assert.Equal(
            "System.Net.Configuration.SmtpSection, FurnitureWorker.LegacyFilter",
            sections.Element("sectionGroup")!.Element("sectionGroup")!.Element("section")!.Attribute("type")!.Value);
        Assert.Contains(sections.Elements("section"), s => (string?)s.Attribute("name") == "system.web");
    }

    [Fact]
    public void Prepare_keeps_existing_declarations_and_can_run_twice()
    {
        const string withSections = """
            <configuration>
              <configSections><section name="custom" type="System.Configuration.IgnoreSection, System.Configuration.ConfigurationManager" /></configSections>
              <custom a="1" />
              <system.net><mailSettings><smtp from="a@example.com" /></mailSettings></system.net>
            </configuration>
            """;

        var once = LegacyConfigFile.Prepare(XDocument.Parse(withSections));
        var twice = LegacyConfigFile.Prepare(new XDocument(once));

        Assert.Equal(once.ToString(), twice.ToString());
        Assert.Single(once.Root!.Elements("configSections"));
        Assert.Contains(once.Root!.Element("configSections")!.Elements("section"), s => (string?)s.Attribute("name") == "custom");
        Assert.DoesNotContain(LegacyConfigFile.Problems(Write("twice.config", twice.ToString())), p => !p.Contains("AshleySql", StringComparison.Ordinal));
    }

    [Fact]
    public void The_new_host_reads_the_mapped_keys_only()
    {
        var settings = LegacyConfigFile.ReadWorkerSettings(WritePrepared()).ToDictionary(p => p.Key, p => p.Value);

        Assert.Equal("http://localhost:8090", settings["Worker:ApiUrl"]);
        Assert.Equal("test-key", settings["Worker:ClientKey"]);
        Assert.Equal("", settings["Worker:RunOnStart"]);
        Assert.Equal("02:00", settings["Worker:Schedule:AllProcessImportAndExport"]);
        Assert.Equal("", settings["Worker:Schedule:ExportBigCommerceTime"]);
        Assert.DoesNotContain(settings.Keys, k => k.Contains("AshleySql", StringComparison.Ordinal) || k.Contains("SomethingElse", StringComparison.Ordinal));
    }

    [Fact]
    public void The_mapped_keys_are_read_even_from_an_unprepared_file() =>
        Assert.Equal("test-key", LegacyConfigFile.ReadWorkerSettings(Write("legacy.config", Legacy)).Single(p => p.Key == "Worker:ClientKey").Value);

    [Fact]
    public void A_missing_file_has_no_settings_and_is_a_problem()
    {
        var path = Path.Combine(dir.FullName, "missing.config");

        Assert.Empty(LegacyConfigFile.ReadWorkerSettings(path));
        Assert.Single(LegacyConfigFile.Problems(path));
    }

    [Fact]
    public void A_prepared_file_with_AshleySql_has_no_problem() =>
        Assert.Empty(LegacyConfigFile.Problems(WritePrepared()));

    [Fact]
    public void An_unprepared_file_is_a_problem() =>
        Assert.NotEmpty(LegacyConfigFile.Problems(Write("legacy.config", Legacy)));

    [Fact]
    public void A_file_without_AshleySql_is_a_problem()
    {
        var problems = LegacyConfigFile.Problems(WritePrepared(Legacy.Replace("AshleySql", "Other", StringComparison.Ordinal)));

        Assert.Contains(problems, p => p.Contains("AshleySql", StringComparison.Ordinal));
    }

    [Fact]
    public void Every_time_key_is_mapped() =>
        Assert.All(FurnitureWorker.Application.Jobs.JobCatalog.TimeKeys, k => Assert.Equal("Worker:Schedule:" + k, LegacyConfigFile.KeyMap[k]));
}
