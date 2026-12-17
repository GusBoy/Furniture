using Admin.Auth;
using Admin.Tests.Fakes;

namespace Admin.Tests.Auth;

public sealed class FileCredentialSourceTests
{
    [Fact]
    public void Reads_the_users_from_the_file()
    {
        using var file = Configs.File(Configs.WebConfig());

        Assert.True(new FileCredentialSource(file.Path).Current.Verify(Configs.AdminUser, Configs.AdminPassword));
    }

    [Fact]
    public void Picks_up_a_changed_file_without_a_restart()
    {
        using var file = Configs.File(Configs.WebConfig());
        var source = new FileCredentialSource(file.Path);
        Assert.Equal(2, source.Current.Count);

        File.WriteAllText(file.Path, Configs.WebConfig(users: "<user name=\"solo\" password=\"x\" />"));
        File.SetLastWriteTimeUtc(file.Path, DateTime.UtcNow.AddMinutes(1));

        Assert.Equal(1, source.Current.Count);
        Assert.True(source.Current.Verify("solo", "x"));
    }

    [Fact]
    public void A_missing_file_means_nobody_can_sign_in() =>
        Assert.Equal(0, new FileCredentialSource(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).Current.Count);

    [Fact]
    public void A_broken_file_means_nobody_can_sign_in()
    {
        using var file = Configs.File("<configuration><system.web>");

        Assert.Equal(0, new FileCredentialSource(file.Path).Current.Count);
    }
}
