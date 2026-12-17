using OrangeFilters.ConsoleApp.Accounts;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

/// <summary>The console's parts that need no database (task 5.2); signing in itself is checked by the specs.</summary>
public sealed class ConsoleTests
{
    [Fact]
    public void The_authenticator_link_follows_the_key_uri_format()
    {
        var uri = AdminAccounts.AuthenticatorUri("gus", "JBSWY3DPEHPK3PXP");
        Assert.Equal("otpauth://totp/OrangeFilters%20Console:gus?secret=JBSWY3DPEHPK3PXP&issuer=OrangeFilters%20Console&digits=6&period=30",
            uri.AbsoluteUri);
    }

    [Fact]
    public void The_authenticator_link_escapes_the_name() =>
        Assert.Contains(":a%20b%26c?", AdminAccounts.AuthenticatorUri("a b&c", "K").AbsoluteUri, StringComparison.Ordinal);

    [Theory]
    [InlineData]
    [InlineData(" ")]
    public async Task Create_admin_without_a_name_shows_the_usage(params string[] args)
    {
        using var output = new StringWriter();
        var command = new AdminCommand(null!, TextReader.Null, output, _ => throw new InvalidOperationException("no password asked"));
        Assert.Equal(2, await command.RunAsync(args));
        Assert.Contains("create-admin <имя>", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Create_admin_stops_when_the_passwords_differ()
    {
        using var output = new StringWriter();
        var answers = new Queue<string>(["first password 1", "second password 2"]);
        var command = new AdminCommand(null!, TextReader.Null, output, _ => answers.Dequeue());
        Assert.Equal(1, await command.RunAsync(["gus"]));
        Assert.Contains("не совпали", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void The_content_security_policy_allows_no_inline_code_and_no_frames()
    {
        var policy = OrangeFilters.ConsoleApp.Program.ContentSecurityPolicy;
        Assert.DoesNotContain("unsafe", policy, StringComparison.Ordinal);
        Assert.Contains("frame-ancestors 'none'", policy, StringComparison.Ordinal);
        Assert.Contains("form-action 'self'", policy, StringComparison.Ordinal);
    }
}
