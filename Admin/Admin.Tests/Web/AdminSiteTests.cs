using System.Net;
using Admin.Tests.Fakes;
using Microsoft.Net.Http.Headers;

namespace Admin.Tests.Web;

/// <summary>What both admin sites do the same way: sign-in, sign-out, the guard on every page, headers and health.</summary>
public abstract class AdminSiteTests<TProgram>(AdminSite<TProgram> site) : IClassFixture<AdminSite<TProgram>>
    where TProgram : class
{
    protected AdminSite<TProgram> Site { get; } = site;

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    protected abstract string CookiePrefix { get; }

    [Theory]
    [InlineData("/")]
    [InlineData("/Home/Index")]
    public async Task Every_page_sends_a_stranger_to_the_sign_in_page(string path)
    {
        var response = await Site.CreateClient().GetAsync(path, Ct);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("https://localhost/Account/Login?ReturnUrl=", response.Headers.Location!.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_sign_in_page_is_open_and_carries_an_antiforgery_token()
    {
        var client = Site.CreateClient();

        var response = await client.GetAsync("/Account/Login", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEmpty(await Browser.TokenAsync(client));
    }

    [Fact]
    public async Task A_sign_in_without_the_token_is_refused()
    {
        var response = await Site.CreateClient().PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Login"] = Configs.AdminUser,
            ["Pwd"] = Configs.AdminPassword,
        }), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_wrong_password_shows_the_old_message_and_sets_no_cookie()
    {
        var response = await Browser.SignInAsync(Site.CreateClient(), "nobody-" + Guid.NewGuid().ToString("N"), "wrong");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("The user name or password provided is incorrect.", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.DoesNotContain(AuthCookies(response), c => c.Value.Length > 0);
    }

    [Fact]
    public async Task The_right_password_signs_in_with_a_host_only_secure_cookie()
    {
        var response = await Browser.SignInAsync(Site.CreateClient(), Configs.AdminUser, Configs.AdminPassword);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", response.Headers.Location!.ToString());
        var cookie = Assert.Single(AuthCookies(response));
        Assert.Equal($"__Host-{CookiePrefix}.auth", cookie.Name.Value);
        Assert.True(cookie.HttpOnly);
        Assert.True(cookie.Secure);
        Assert.Equal(SameSiteMode.Lax, cookie.SameSite);
        Assert.Equal("/", cookie.Path.Value);
        Assert.Null(cookie.Domain.Value);
        // The Expires header has whole seconds.
        var expected = Site.Time.GetUtcNow().AddMinutes(45);
        Assert.Equal(expected.AddTicks(-(expected.Ticks % TimeSpan.TicksPerSecond)), cookie.Expires);
    }

    [Fact]
    public async Task The_user_name_is_case_insensitive_as_before()
    {
        var response = await Browser.SignInAsync(Site.CreateClient(), Configs.OtherUser.ToUpperInvariant(), Configs.OtherPassword);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task A_local_return_url_is_honoured()
    {
        var response = await Browser.SignInAsync(Site.CreateClient(), Configs.AdminUser, Configs.AdminPassword, "/Home/Index?x=1");

        Assert.Equal("/Home/Index?x=1", response.Headers.Location!.ToString());
    }

    [Theory]
    [InlineData("https://evil.example/")]
    [InlineData("//evil.example/")]
    [InlineData("/\\evil.example/")]
    public async Task A_return_url_to_another_site_is_ignored(string returnUrl)
    {
        var response = await Browser.SignInAsync(Site.CreateClient(), Configs.AdminUser, Configs.AdminPassword, returnUrl);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Five_wrong_passwords_lock_the_name_for_five_minutes()
    {
        var client = Site.CreateClient();
        for (var i = 0; i < 5; i++)
        {
            await Browser.SignInAsync(client, Configs.OtherUser, "wrong");
        }

        var locked = await Browser.SignInAsync(client, Configs.OtherUser, Configs.OtherPassword);
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
        Assert.Contains("Too many failed sign-in attempts.", await locked.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);

        Site.Time.Advance(TimeSpan.FromMinutes(5));
        var after = await Browser.SignInAsync(client, Configs.OtherUser, Configs.OtherPassword);
        Assert.Equal(HttpStatusCode.Redirect, after.StatusCode);
    }

    [Fact]
    public async Task Registration_is_gone()
    {
        // A stranger is sent to the sign-in page (the fallback policy covers unknown addresses too), and gets no cookie.
        var stranger = Site.CreateClient();
        var post = await stranger.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Login"] = "someone",
        }), Ct);
        Assert.Equal(HttpStatusCode.Redirect, post.StatusCode);
        Assert.Contains("/Account/Login", post.Headers.Location!.ToString(), StringComparison.Ordinal);
        Assert.False(post.Headers.Contains("Set-Cookie") && post.Headers.GetValues("Set-Cookie").Any(c => c.Contains(".auth", StringComparison.Ordinal)));

        // Signed in, the address does not exist.
        var client = await Site.SignedInClientAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/Account/Register", Ct)).StatusCode);
    }

    [Fact]
    public async Task Sign_out_is_a_post_with_a_token_and_ends_the_session()
    {
        var client = await Site.SignedInClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Account/Login", Ct)).StatusCode);
        var token = await Browser.TokenAsync(client);

        var get = await client.GetAsync("/Account/Logout", Ct);
        Assert.True(get.StatusCode is HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotFound, "A GET must not sign out.");
        var response = await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
        }), Ct);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login", response.Headers.Location!.ToString());
        var home = await client.GetAsync("/Home/Index", Ct);
        Assert.Equal(HttpStatusCode.Redirect, home.StatusCode);
        Assert.Contains("/Account/Login", home.Headers.Location!.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_post_from_another_site_is_refused()
    {
        var client = await Site.SignedInClientAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/Home/Index") { Content = new StringContent("") };
        request.Headers.Add("Origin", "https://evil.example");

        var response = await client.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Pages_carry_the_security_headers()
    {
        var response = await Site.CreateClient().GetAsync("/Account/Login", Ct);

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("SAMEORIGIN", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("frame-ancestors 'self'", response.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);
        Assert.NotEmpty(response.Headers.GetValues("Referrer-Policy"));
    }

    [Fact]
    public async Task Plain_http_is_sent_to_https()
    {
        var client = Site.CreateClient(new() { BaseAddress = new Uri("http://localhost"), AllowAutoRedirect = false });

        var response = await client.GetAsync("/Account/Login", Ct);

        Assert.True(response.StatusCode is HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect or HttpStatusCode.Redirect);
        Assert.Equal("https", response.Headers.Location!.Scheme);
    }

    [Fact]
    public async Task Liveness_is_open_and_healthy() =>
        Assert.Equal(HttpStatusCode.OK, (await Site.CreateClient().GetAsync("/health", Ct)).StatusCode);

    [Fact]
    public async Task Readiness_fails_while_the_database_is_out_of_reach() =>
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Site.CreateClient().GetAsync("/health/ready", Ct)).StatusCode);

    [Fact]
    public async Task The_site_serves_the_old_scripts_and_styles()
    {
        var client = Site.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Content/Site.css", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Scripts/bootstrap.js", Ct)).StatusCode);
    }

    private static IEnumerable<SetCookieHeaderValue> AuthCookies(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values)
            ? SetCookieHeaderValue.ParseList(values.ToList()).Where(c => c.Name.Value!.EndsWith(".auth", StringComparison.Ordinal))
            : [];
}

public sealed class Furniture5SiteTests(AdminSite<Admin.Furniture5.Web.Program> site)
    : AdminSiteTests<Admin.Furniture5.Web.Program>(site)
{
    protected override string CookiePrefix => "furniture5";

    [Fact]
    public async Task A_signed_in_user_sees_the_old_about_page_in_the_old_layout()
    {
        var client = await Site.SignedInClientAsync();

        var response = await client.GetAsync("/Home/About", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadAsStringAsync(Ct);
        Assert.Contains("Your application description page.", page, StringComparison.Ordinal);
        Assert.Contains("/Scripts/bootstrap.js", page, StringComparison.Ordinal);
    }
}

public sealed class ClientWebSiteTests(AdminSite<Admin.ClientWeb.Web.Program> site)
    : AdminSiteTests<Admin.ClientWeb.Web.Program>(site)
{
    protected override string CookiePrefix => "clientweb";

    [Fact]
    public async Task The_old_layout_signs_out_with_a_form_post()
    {
        var client = await Site.SignedInClientAsync();

        var page = await client.GetStringAsync("/Account/Login", Ct);

        Assert.Contains("action=\"/Account/Logout\"", page, StringComparison.Ordinal);
        Assert.Contains("method=\"post\"", page, StringComparison.OrdinalIgnoreCase);
    }
}
