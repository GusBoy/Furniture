using Admin.Auth;
using Admin.Hosting;
using Admin.Tests.Fakes;
using Furniture.LegacyConfig;

namespace Admin.Tests.Hosting;

/// <summary>The start is stopped, with the reason, when the prepared copy of the old Web.config cannot be used.</summary>
public sealed class LegacyConfigGateTests
{
    [Fact]
    public void A_prepared_copy_with_the_database_and_users_is_fine()
    {
        using var file = Configs.File(Prepared(Configs.WebConfig().Replace(
            "<add key=\"Warehouse\"", "<add key=\"AshleySql\" value=\"Server=test\" /><add key=\"Warehouse\"", StringComparison.Ordinal)));

        Assert.Empty(LegacyConfigGate.Problems(file.Path, "Web.config"));
    }

    [Fact]
    public void An_unprepared_copy_says_to_prepare_it()
    {
        using var file = Configs.File(Configs.WebConfig());

        Assert.NotEmpty(LegacyConfigGate.Problems(file.Path, "Web.config"));
    }

    [Fact]
    public void No_database_is_reported()
    {
        using var file = Configs.File(Prepared(Configs.WebConfig()));

        Assert.Contains(LegacyConfigGate.Problems(file.Path, "Web.config"), p => p.Contains("AshleySql", StringComparison.Ordinal));
    }

    [Fact]
    public void No_users_is_reported()
    {
        using var file = Configs.File(Prepared(Configs.WebConfig(users: string.Empty)));

        Assert.Contains(LegacyConfigGate.Problems(file.Path, "Web.config"), p => p.Contains("nobody could sign in", StringComparison.Ordinal));
    }

    [Fact]
    public void Broken_users_are_reported()
    {
        using var file = Configs.File(Prepared(Configs.WebConfig(format: "Bcrypt")));

        Assert.Contains(LegacyConfigGate.Problems(file.Path, "Web.config"), p => p.StartsWith("The sign-in users cannot be read", StringComparison.Ordinal));
    }

    private static string Prepared(string webConfig) =>
        LegacyConfigDocument.Prepare(System.Xml.Linq.XDocument.Parse(webConfig)).ToString();
}
