using System.Xml.Linq;
using Admin.Tests.Fakes;
using Furniture.LegacyConfig;

namespace Admin.Tests.LegacyConfig;

public sealed class PrepareConfigCommandTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("admin-prepare-").FullName;

    private PrepareConfigSpec Spec => new("Web.config", Path.Combine(folder, "default.config"), d => LegacyConfigDocument.Prepare(d));

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void Other_commands_are_not_handled() =>
        Assert.Null(PrepareConfigCommand.Run(["--urls", "x"], Spec, TextWriter.Null, TextWriter.Null));

    [Fact]
    public void Writes_the_prepared_copy_next_to_the_host_by_default()
    {
        var source = Write("Web.config", Configs.WebConfig());
        var output = new StringWriter();

        Assert.Equal(0, PrepareConfigCommand.Run(["--prepare-config", source], Spec, output, TextWriter.Null));

        var written = XDocument.Load(Spec.DefaultTarget);
        Assert.Equal("configSections", written.Root!.Elements().First().Name.LocalName);
        Assert.Contains("No value was changed", output.ToString(), StringComparison.Ordinal);
        Assert.False(File.Exists(Spec.DefaultTarget + ".tmp"));
    }

    [Fact]
    public void Writes_to_out_when_given()
    {
        var source = Write("Web.config", Configs.WebConfig());
        var target = Path.Combine(folder, "chosen.config");

        Assert.Equal(0, PrepareConfigCommand.Run(["--prepare-config", source, "--out", target], Spec, TextWriter.Null, TextWriter.Null));

        Assert.True(File.Exists(target));
    }

    [Fact]
    public void Does_not_replace_a_file_without_force()
    {
        var source = Write("Web.config", Configs.WebConfig());
        var target = Write("chosen.config", "keep me");
        var error = new StringWriter();

        Assert.Equal(2, PrepareConfigCommand.Run(["--prepare-config", source, "--out", target], Spec, TextWriter.Null, error));
        Assert.Equal("keep me", File.ReadAllText(target));
        Assert.Contains("--force", error.ToString(), StringComparison.Ordinal);

        Assert.Equal(0, PrepareConfigCommand.Run(["--prepare-config", source, "--out", target, "--force"], Spec, TextWriter.Null, TextWriter.Null));
        Assert.NotEqual("keep me", File.ReadAllText(target));
    }

    [Fact]
    public void A_missing_source_prints_the_usage()
    {
        var error = new StringWriter();

        Assert.Equal(2, PrepareConfigCommand.Run(["--prepare-config"], Spec, TextWriter.Null, error));
        Assert.Contains("Usage: --prepare-config <Web.config> [--out <file>] [--force]", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void An_unreadable_source_is_reported()
    {
        var source = Write("Web.config", "<configuration>");
        var error = new StringWriter();

        Assert.Equal(2, PrepareConfigCommand.Run(["--prepare-config", source], Spec, TextWriter.Null, error));
        Assert.StartsWith($"Cannot read {source}", error.ToString(), StringComparison.Ordinal);
        Assert.False(File.Exists(Spec.DefaultTarget));
    }

    [Theory]
    [InlineData(new[] { "--prepare-config", "a" }, 0, "a")]
    [InlineData(new[] { "--prepare-config", "--out" }, 0, null)]
    [InlineData(new[] { "--prepare-config" }, 0, null)]
    [InlineData(new[] { "x" }, -1, null)]
    public void ValueAfter_skips_options(string[] args, int at, string? expected) =>
        Assert.Equal(expected, PrepareConfigCommand.ValueAfter(args, at));

    private string Write(string name, string content)
    {
        var path = Path.Combine(folder, name);
        File.WriteAllText(path, content);
        return path;
    }
}
