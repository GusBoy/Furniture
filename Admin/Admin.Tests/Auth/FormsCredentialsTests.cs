using System.Xml.Linq;
using Admin.Auth;
using Admin.Tests.Fakes;

namespace Admin.Tests.Auth;

/// <summary>
/// Characterization of System.Web.Security.FormsAuthentication.Authenticate (reference source, .NET Framework 4.8):
/// the user name is looked up case-insensitively, a Clear password is compared ordinally, a hashed one is the upper-case
/// hex of the hash of the UTF-8 bytes, compared ignoring case.
/// </summary>
public sealed class FormsCredentialsTests
{
    [Fact]
    public void Reads_the_users_format_and_timeout_of_the_old_web_config()
    {
        var credentials = FormsCredentials.Parse(Configs.Document());

        Assert.Equal(2, credentials.Count);
        Assert.Equal(PasswordFormat.Clear, credentials.Format);
        Assert.Equal(TimeSpan.FromMinutes(45), credentials.Timeout);
    }

    [Fact]
    public void A_clear_password_matches_exactly()
    {
        var credentials = FormsCredentials.Parse(Configs.Document());

        Assert.True(credentials.Verify(Configs.AdminUser, Configs.AdminPassword));
        Assert.True(credentials.Verify(Configs.OtherUser, Configs.OtherPassword));
        Assert.False(credentials.Verify(Configs.AdminUser, Configs.AdminPassword.ToUpperInvariant()));
        Assert.False(credentials.Verify(Configs.AdminUser, Configs.AdminPassword + " "));
        Assert.False(credentials.Verify(Configs.AdminUser, string.Empty));
    }

    [Theory]
    [InlineData("ADMIN")]
    [InlineData("Admin")]
    [InlineData("admin")]
    public void The_user_name_is_case_insensitive(string name) =>
        Assert.True(FormsCredentials.Parse(Configs.Document()).Verify(name, Configs.AdminPassword));

    [Theory]
    [InlineData(null, Configs.AdminPassword)]
    [InlineData(Configs.AdminUser, null)]
    [InlineData("nobody", Configs.AdminPassword)]
    [InlineData("", "")]
    [InlineData(" admin", Configs.AdminPassword)]
    public void Unknown_users_and_missing_values_do_not_match(string? name, string? password) =>
        Assert.False(FormsCredentials.Parse(Configs.Document()).Verify(name, password));

    [Theory]
    // HashPasswordForStoringInConfigFile("password", ...) on .NET Framework.
    [InlineData("SHA1", "5BAA61E4C9B93F3F0682250B6CF8331B7EE68FD8")]
    [InlineData("SHA1", "5baa61e4c9b93f3f0682250b6cf8331b7ee68fd8")]
    [InlineData("MD5", "5F4DCC3B5AA765D61D8327DEB882CF99")]
    [InlineData("SHA256", "5E884898DA28047151D0E56F8DC6292773603D0D6AABBDD62A11EF721D1542D8")]
    [InlineData("sha256", "5E884898DA28047151D0E56F8DC6292773603D0D6AABBDD62A11EF721D1542D8")]
    public void A_hashed_password_is_compared_as_hex_ignoring_case(string format, string stored)
    {
        var credentials = FormsCredentials.Parse(Configs.Document(format, $"<user name=\"u\" password=\"{stored}\" />"));

        Assert.True(credentials.Verify("u", "password"));
        Assert.False(credentials.Verify("u", "Password"));
        Assert.False(credentials.Verify("u", stored));
    }

    [Fact]
    public void A_hashed_password_hashes_the_utf8_bytes()
    {
        var stored = Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Text.Encoding.UTF8.GetBytes("пароль")));
        var credentials = FormsCredentials.Parse(Configs.Document("SHA1", $"<user name=\"u\" password=\"{stored}\" />"));

        Assert.True(credentials.Verify("u", "пароль"));
        Assert.False(credentials.Verify("u", "пароль "));
    }

    [Fact]
    public void A_file_without_forms_credentials_has_no_users()
    {
        var credentials = FormsCredentials.Parse(XDocument.Parse("<configuration><appSettings /></configuration>"));

        Assert.Equal(0, credentials.Count);
        Assert.False(credentials.Verify("admin", "x"));
        Assert.Equal(TimeSpan.FromMinutes(30), credentials.Timeout);
    }

    [Fact]
    public void A_missing_file_has_no_users() =>
        Assert.Equal(0, FormsCredentials.Load(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".config")).Count);

    [Fact]
    public void Load_reads_the_file()
    {
        using var file = Configs.File(Configs.WebConfig());

        Assert.True(FormsCredentials.Load(file.Path).Verify(Configs.AdminUser, Configs.AdminPassword));
    }

    [Fact]
    public void The_same_user_twice_is_refused_as_system_web_did() =>
        Assert.Throws<FormatException>(() => FormsCredentials.Parse(Configs.Document(
            users: "<user name=\"a\" password=\"1\" /><user name=\"A\" password=\"2\" />")));

    [Fact]
    public void An_unknown_password_format_is_refused() =>
        Assert.Throws<FormatException>(() => FormsCredentials.Parse(Configs.Document("Bcrypt")));

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("soon")]
    public void A_bad_timeout_is_refused(string timeout) =>
        Assert.Throws<FormatException>(() => FormsCredentials.Parse(Configs.Document(timeout: timeout)));
}
