using System.Xml.Linq;
using FurnitureWorker.Host.Hosting;
using FurnitureWorker.Infrastructure.Legacy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace FurnitureWorker.Tests.Web;

public sealed class ApiAddressTests
{
    [Theory]
    [InlineData("http://localhost:8090", "http://*:8090")]
    [InlineData("http://localhost:8090/", "http://*:8090")]
    [InlineData("http://10.0.0.5:8090/svc", "http://*:8090")]
    [InlineData("https://api.example.com", "https://*:443")]
    [InlineData("http://localhost", "http://*:80")]
    [InlineData(" http://localhost:8090 ", "http://*:8090")]
    public void Kestrel_listens_on_every_interface_on_the_legacy_port(string apiUrl, string expected) =>
        Assert.Equal(expected, ApiAddress.ListenUrl(apiUrl));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("localhost:8090")]
    [InlineData("ftp://localhost:21")]
    public void No_valid_address_means_Kestrel_keeps_its_defaults(string? apiUrl) =>
        Assert.Null(ApiAddress.ListenUrl(apiUrl));

    [Fact]
    public void A_path_in_the_address_becomes_the_path_base()
    {
        Assert.Equal(new PathString("/svc"), ApiAddress.PathBase("http://localhost:8090/svc/"));
        Assert.Null(ApiAddress.PathBase("http://localhost:8090/"));
        Assert.Null(ApiAddress.PathBase(""));
    }
}

public sealed class HostCommandsTests : IDisposable
{
    private const string Legacy = """
        <configuration>
          <appSettings><add key="AshleySql" value="Server=test" /></appSettings>
          <system.net><mailSettings><smtp from="a@example.com" /></mailSettings></system.net>
        </configuration>
        """;

    private readonly DirectoryInfo dir = Directory.CreateTempSubdirectory("worker-cmd-");
    private readonly StringWriter output = new();
    private readonly StringWriter error = new();

    public void Dispose()
    {
        dir.Delete(recursive: true);
        output.Dispose();
        error.Dispose();
    }

    private string Source()
    {
        var path = Path.Combine(dir.FullName, "FurnitureService.exe.config");
        File.WriteAllText(path, Legacy);
        return path;
    }

    private string Out => Path.Combine(dir.FullName, "FurnitureWorker.Host.dll.config");

    [Fact]
    public void Other_arguments_are_not_a_command()
    {
        Assert.Null(HostCommands.PrepareConfig([], output, error));
        Assert.Null(HostCommands.PrepareConfig(["--urls", "http://*:5000"], output, error));
        Assert.Null(HostCommands.RunOnceNames([]));
    }

    [Fact]
    public void Prepare_config_writes_the_prepared_copy()
    {
        var source = Source();

        Assert.Equal(0, HostCommands.PrepareConfig(["--prepare-config", source, "--out", Out], output, error));

        Assert.Equal(LegacyConfigFile.Prepare(XDocument.Load(source)).ToString(), XDocument.Load(Out).ToString());
        Assert.Equal(Legacy, File.ReadAllText(source));
        Assert.Contains(Out, output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Prepare_config_does_not_overwrite_without_force()
    {
        File.WriteAllText(Out, "<configuration />");

        Assert.Equal(2, HostCommands.PrepareConfig(["--prepare-config", Source(), "--out", Out], output, error));
        Assert.Equal("<configuration />", File.ReadAllText(Out));
        Assert.Contains("--force", error.ToString(), StringComparison.Ordinal);

        Assert.Equal(0, HostCommands.PrepareConfig(["--prepare-config", Source(), "--out", Out, "--force"], output, error));
        Assert.Contains("configSections", File.ReadAllText(Out), StringComparison.Ordinal);
    }

    [Fact]
    public void Prepare_config_without_a_readable_source_fails()
    {
        Assert.Equal(2, HostCommands.PrepareConfig(["--prepare-config"], output, error));
        Assert.Equal(2, HostCommands.PrepareConfig(["--prepare-config", Path.Combine(dir.FullName, "missing.config"), "--out", Out], output, error));
        File.WriteAllText(Path.Combine(dir.FullName, "bad.config"), "not xml");
        Assert.Equal(2, HostCommands.PrepareConfig(["--prepare-config", Path.Combine(dir.FullName, "bad.config"), "--out", Out], output, error));
        Assert.False(File.Exists(Out));
    }

    [Theory]
    [InlineData(new[] { "--run-once", "A,B" }, "A,B")]
    [InlineData(new[] { "--urls", "x", "--run-once", "FillComplexSku" }, "FillComplexSku")]
    [InlineData(new[] { "--run-once" }, "")]
    public void Run_once_takes_the_names_after_it(string[] args, string expected) =>
        Assert.Equal(expected, HostCommands.RunOnceNames(args));
}

public sealed class LegacySettingsSourceTests : IDisposable
{
    private readonly DirectoryInfo dir = Directory.CreateTempSubdirectory("worker-settings-");

    public void Dispose() => dir.Delete(recursive: true);

    private string Write(string name, string content)
    {
        var path = Path.Combine(dir.FullName, name);
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void The_old_file_overrides_appsettings_and_is_overridden_by_later_sources()
    {
        var json = Write("appsettings.json", """{ "Worker": { "ApiUrl": "from-json", "ClientKey": "from-json", "RunOnStart": "from-json" } }""");
        var legacy = Write("legacy.config", """
            <configuration><appSettings>
              <add key="ServiceApiUrl" value="from-legacy" />
              <add key="SecretKeyToRunFurnitureService" value="from-legacy" />
            </appSettings></configuration>
            """);
        var builder = new ConfigurationBuilder()
            .AddJsonFile(json)
            .AddInMemoryCollection([new("Worker:ClientKey", "from-environment")]);

        LegacySettingsSource.Insert(builder, legacy);
        var config = builder.Build();

        Assert.Equal("from-legacy", config["Worker:ApiUrl"]);
        Assert.Equal("from-environment", config["Worker:ClientKey"]);
        Assert.Equal("from-json", config["Worker:RunOnStart"]);
    }

    [Fact]
    public void No_old_file_adds_nothing()
    {
        var builder = new ConfigurationBuilder().AddInMemoryCollection([new("a", "b")]);

        LegacySettingsSource.Insert(builder, Path.Combine(dir.FullName, "missing.config"));

        Assert.Single(builder.Sources);
    }
}
