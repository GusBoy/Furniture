using System.Net;
using System.Text.RegularExpressions;
using FilterApp.Application;
using FilterApp.Tests.Fakes;

namespace FilterApp.Tests.Web;

/// <summary>The BigCommerce callbacks and the settings form over HTTP, as BigCommerce and the merchant's browser use them.</summary>
public sealed partial class HomeEndpointTests : IDisposable
{
    private readonly FilterAppFactory factory = new();
    private readonly HttpClient client;
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public HomeEndpointTests() => client = factory.CreateClient();

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
    }

    private async Task SignInAsync()
    {
        var response = await client.GetAsync(new Uri("/home/load?signed_payload_jwt=" + Payloads.Jwt(DateTimeOffset.UtcNow), UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private async Task<string> AntiforgeryTokenAsync()
    {
        var html = await client.GetStringAsync(new Uri("/home/index", UriKind.Relative), Ct);
        return TokenPattern().Match(html).Groups[1].Value;
    }

    private async Task<HttpResponseMessage> PostSettingsAsync(string? token, params (string Key, string Value)[] fields)
    {
        var form = fields.ToList();
        if (token is not null)
        {
            form.Add(("__RequestVerificationToken", token));
        }

        using var content = new FormUrlEncodedContent(form.Select(f => new KeyValuePair<string, string>(f.Key, f.Value)));
        return await client.PostAsync(new Uri("/home/index", UriKind.Relative), content, Ct);
    }

    [Fact]
    public async Task Health_is_reported()
    {
        var response = await client.GetAsync(new Uri("/health", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task The_form_without_a_session_asks_to_open_the_app_from_the_control_panel()
    {
        var response = await client.GetAsync(new Uri("/home/index", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AppMessages.OpenFromControlPanel, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Load_with_a_valid_payload_signs_in_with_an_iframe_safe_cookie()
    {
        var response = await client.GetAsync(new Uri("/home/load?signed_payload_jwt=" + Payloads.Jwt(DateTimeOffset.UtcNow), UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/home/index/", response.Headers.Location?.OriginalString);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("__Host-filterapp=", StringComparison.Ordinal));
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=none", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("partitioned", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Load_accepts_the_legacy_payload_too()
    {
        var response = await client.GetAsync(
            new Uri("/home/load?signed_payload=" + Uri.EscapeDataString(Payloads.Legacy(Payloads.LegacyJson())), UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Theory]
    [InlineData("/home/load", AppMessages.PayloadEmpty)]
    [InlineData("/home/load?signed_payload_jwt=not.a.token", AppMessages.PayloadInvalid)]
    public async Task Load_without_a_valid_payload_is_refused(string url, string message)
    {
        var response = await client.GetAsync(new Uri(url, UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task After_load_the_form_shows_the_settings()
    {
        factory.Installed();
        factory.WithSettings();
        await SignInAsync();

        var response = await client.GetAsync(new Uri("/home/index", UriKind.Relative), Ct);
        var html = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Color", html, StringComparison.Ordinal);
        Assert.Contains("Size", html, StringComparison.Ordinal);
        Assert.Contains("__RequestVerificationToken", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_store_that_is_not_installed_is_told_so()
    {
        await SignInAsync();
        var response = await client.GetAsync(new Uri("/home/index", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains(AppMessages.NotInstalled, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Saving_writes_the_file_and_redirects_back_to_the_form()
    {
        factory.Installed();
        factory.WithSettings();
        await SignInAsync();
        var token = await AntiforgeryTokenAsync();

        var response = await PostSettingsAsync(token,
            ("On", "true"), ("On", "false"), ("SortingValue", "price_asc"), ("SearchSynonyms", "sofa, couch"),
            ("FilterChecks[0]", "false"), ("FilterChecks[1]", "true"), ("FilterChecks[1]", "false"),
            ("StoreId", "otherstore"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var saved = factory.ReadSettings()!;
        Assert.True(saved.On);
        Assert.Equal("price_asc", saved.SortingValue);
        Assert.Equal("sofa, couch", saved.SearchSynonyms);
        Assert.Equal([false, true], saved.FiltersViewModels.Select(x => x.IsChecked));
        Assert.Contains("publish:update", factory.Storefront.Calls);
    }

    [Fact]
    public async Task Saving_without_the_antiforgery_token_is_refused()
    {
        factory.Installed();
        factory.WithSettings();
        await SignInAsync();

        var response = await PostSettingsAsync(null, ("On", "true"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(factory.ReadSettings()!.On);
    }

    [Fact]
    public async Task Synonyms_over_the_limit_come_back_with_the_reason()
    {
        factory.Installed();
        factory.WithSettings();
        await SignInAsync();
        var token = await AntiforgeryTokenAsync();
        var tooMany = string.Join("\n", Enumerable.Range(0, 201).Select(i => $"a{i}, b{i}"));

        var response = await PostSettingsAsync(token, ("On", "true"), ("SearchSynonyms", tooMany));
        var html = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(AppMessages.NotSaved, html, StringComparison.Ordinal);
        Assert.Contains("at most 200 groups", html, StringComparison.Ordinal);
        Assert.Contains("a200, b200", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Install_saves_the_store_signs_in_and_opens_the_form()
    {
        var response = await client.GetAsync(new Uri("/home/auth?code=c1&scope=store_v2_content&context=stores%2Fabc123", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/home/index/", response.Headers.Location?.OriginalString);
        Assert.Equal("token-c1", factory.Stores.Get("abc123")?.AccessToken);
        Assert.NotNull(factory.ReadSettings());

        var form = await client.GetAsync(new Uri("/home/index/", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.OK, form.StatusCode);
    }

    [Fact]
    public async Task A_refused_install_code_is_reported()
    {
        factory.OAuth.Respond = _ => null;
        var response = await client.GetAsync(new Uri("/home/auth?code=c1&scope=s&context=stores%2Fabc123", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Contains(AppMessages.InstallFailed, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Install_without_a_code_is_refused()
    {
        var response = await client.GetAsync(new Uri("/home/auth", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(factory.OAuth.Received);
    }

    [Fact]
    public async Task Uninstall_removes_the_store()
    {
        factory.Installed();
        var response = await client.GetAsync(new Uri("/home/uninstall?signed_payload_jwt=" + Payloads.Jwt(DateTimeOffset.UtcNow), UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(factory.Stores.Get("abc123"));
        Assert.Equal(["remove"], factory.Storefront.Calls);
    }

    [Fact]
    public async Task Uninstall_with_a_forged_payload_changes_nothing()
    {
        factory.Installed();
        var forged = Payloads.Jwt(DateTimeOffset.UtcNow, secret: "another-secret-0123456789-0123456789-0123456789");

        var response = await client.GetAsync(new Uri("/home/uninstall?signed_payload_jwt=" + forged, UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(factory.Stores.Get("abc123"));
    }

    [Fact]
    public async Task Pages_may_be_framed_by_BigCommerce_only()
    {
        var response = await client.GetAsync(new Uri("/home/load", UriKind.Relative), Ct);

        var csp = string.Join(";", response.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("frame-ancestors https://*.bigcommerce.com https://*.mybigcommerce.com", csp, StringComparison.Ordinal);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.False(response.Headers.Contains("X-Frame-Options"));
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();
}
