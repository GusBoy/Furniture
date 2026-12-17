using Microsoft.Extensions.DependencyInjection;
using OrangeFilters.ConsoleApp.Accounts;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

/// <summary>The console's parts that need no database (tasks 5.2 and 5.3); signing in and deleting are checked by the specs.</summary>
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

    private static readonly DateTimeOffset SignedIn = new(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);

    private static string Stamp(DateTimeOffset at) => at.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);

    [Theory]
    [InlineData(0, true)]
    [InlineData(9, true)]
    [InlineData(10, true)]
    [InlineData(11, false)]
    [InlineData(120, false)]
    [InlineData(-1, true)]   // a clock a little behind another
    [InlineData(-5, false)]  // a stamp from the future is not a sign-in
    public void A_sign_in_is_fresh_for_ten_minutes(int minutesLater, bool fresh) =>
        Assert.Equal(fresh, FreshSignIn.IsFresh(Stamp(SignedIn), SignedIn.AddMinutes(minutesLater)));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("yesterday")]
    [InlineData("-60")]
    [InlineData("99999999999999999999")]
    [InlineData("9223372036854775807")]
    public void A_missing_or_unreadable_stamp_is_not_fresh(string? stamp) => Assert.False(FreshSignIn.IsFresh(stamp, SignedIn));

    private static Microsoft.AspNetCore.Authentication.Cookies.CookieSigningInContext SigningIn(DateTimeOffset now, Microsoft.AspNetCore.Authentication.AuthenticationProperties properties)
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection()
            .AddSingleton<TimeProvider>(new Microsoft.Extensions.Time.Testing.FakeTimeProvider(now)).BuildServiceProvider();
        var http = new Microsoft.AspNetCore.Http.DefaultHttpContext { RequestServices = services };
        var scheme = new Microsoft.AspNetCore.Authentication.AuthenticationScheme("Identity.Application", null,
            typeof(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationHandler));
        return new(http, scheme, new(), new System.Security.Claims.ClaimsPrincipal(), properties, new());
    }

    [Fact]
    public async Task Signing_in_stamps_the_time()
    {
        var properties = new Microsoft.AspNetCore.Authentication.AuthenticationProperties();
        await FreshSignIn.StampAsync(SigningIn(SignedIn, properties));
        Assert.Equal(Stamp(SignedIn), properties.GetString(FreshSignIn.Item));
    }

    [Fact]
    public async Task A_refreshed_sign_in_keeps_the_time_of_the_real_one()
    {
        // Identity's RefreshSignInAsync signs in again with the cookie's own properties: that is not a new password and code
        var properties = new Microsoft.AspNetCore.Authentication.AuthenticationProperties();
        properties.SetString(FreshSignIn.Item, Stamp(SignedIn));
        await FreshSignIn.StampAsync(SigningIn(SignedIn.AddHours(2), properties));
        Assert.Equal(Stamp(SignedIn), properties.GetString(FreshSignIn.Item));
    }

    [Theory]
    [InlineData("""{"id":"AQID","rawId":"AQID","type":"public-key"}""", "AQID")]
    [InlineData("""{"id":"AQID"}""", "AQID")]
    [InlineData("""{"rawId":"BAUG","id":"AQID"}""", "BAUG")] // rawId is what the browser sends the bytes in
    public void A_passkey_answer_gives_its_credential_id(string json, string id) =>
        Assert.Equal(id, PasskeyCredential.ToText(PasskeyCredential.Id(json)!));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"type":"public-key"}""")]
    [InlineData("""{"rawId":42}""")]
    [InlineData("""{"rawId":""}""")]
    [InlineData("""{"rawId":"*"}""")]
    public void A_passkey_answer_without_a_credential_id_gives_none(string? json) => Assert.Null(PasskeyCredential.Id(json));

    [Fact]
    public void A_credential_id_longer_than_WebAuthn_allows_is_not_read() =>
        Assert.Null(PasskeyCredential.Id($$"""{"rawId":"{{PasskeyCredential.ToText(new byte[1024])}}"}"""));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("*")]
    public void A_removed_key_id_that_is_not_base64url_is_none(string? text) => Assert.Null(PasskeyCredential.FromText(text));

    [Fact]
    public void A_key_id_survives_the_page()
    {
        byte[] id = [0, 1, 250, 251, 252];
        Assert.Equal(id, PasskeyCredential.FromText(PasskeyCredential.ToText(id)));
    }
}
