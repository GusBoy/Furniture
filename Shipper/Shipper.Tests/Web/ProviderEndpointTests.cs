using System.Net;
using System.Text.RegularExpressions;
using Shipper.Application;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Web;

/// <summary>The app callbacks (auth, load, uninstall) and the boats SKU form over HTTP.</summary>
public sealed partial class ProviderEndpointTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task SignInAsync(HttpClient client)
    {
        var response = await client.GetAsync(new Uri("/provider/load?signed_payload_jwt=" + Payloads.Jwt(DateTimeOffset.UtcNow), UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/provider/index/", response.Headers.Location?.OriginalString);
    }

    private static async Task<HttpResponseMessage> PostSkusAsync(HttpClient client, string skus, bool withToken = true)
    {
        var form = new List<KeyValuePair<string, string>> { new("SkusInput", skus) };
        if (withToken)
        {
            var html = await client.GetStringAsync(new Uri("/provider/index", UriKind.Relative), Ct);
            form.Add(new("__RequestVerificationToken", TokenPattern().Match(html).Groups[1].Value));
        }

        using var content = new FormUrlEncodedContent(form);
        return await client.PostAsync(new Uri("/provider/index", UriKind.Relative), content, Ct);
    }

    [Theory]
    [InlineData("furniture", "101")]
    [InlineData("boats", "202")]
    public async Task Install_saves_the_store_registers_the_carrier_and_says_so(string site, string carrier)
    {
        using var factory = new ShipperFactory(site);
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/provider/auth?code=c1&scope=store_v2_default&context=stores/abc123", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(AppMessages.Installed, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal("token-c1", factory.Installations.Saved[ShipperFactory.Store].AccessToken);
        Assert.Equal((ShipperFactory.Store, "token-c1", carrier), Assert.Single(factory.Carrier.Calls));
    }

    [Fact]
    public async Task Install_tells_the_merchant_when_the_carrier_was_not_registered()
    {
        using var factory = new ShipperFactory("furniture");
        factory.Carrier.Accepts = false;
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/provider/auth?code=c1&scope=s&context=stores/abc123", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Contains(AppMessages.CarrierNotConnected, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/provider/auth")]
    [InlineData("/provider/auth?code=c1&context=stores/abc123")]
    public async Task Install_without_a_usable_code_is_refused(string url)
    {
        using var factory = new ShipperFactory("furniture");
        factory.OAuth.Respond = _ => null;
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri(url, UriKind.Relative), Ct);

        Assert.True(response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.BadGateway);
        Assert.Contains(AppMessages.InstallFailed, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Empty(factory.Installations.Saved);
    }

    [Fact]
    public async Task Load_signs_in_with_an_iframe_safe_cookie_and_furniture_shows_its_status()
    {
        using var factory = new ShipperFactory("furniture");
        using var client = factory.CreateClient();

        var load = await client.GetAsync(new Uri("/provider/load?signed_payload_jwt=" + Payloads.Jwt(DateTimeOffset.UtcNow), UriKind.Relative), Ct);
        var page = await client.GetStringAsync(new Uri("/provider/index", UriKind.Relative), Ct);

        var cookie = Assert.Single(load.Headers.GetValues("Set-Cookie"), c => c.StartsWith("__Host-shipper=", StringComparison.Ordinal));
        Assert.Contains("samesite=none", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("partitioned", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("The Shipper Orange5 app status", page, StringComparison.Ordinal);
        Assert.Contains("owner@example.com", page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Load_accepts_the_legacy_payload()
    {
        using var factory = new ShipperFactory("boats");
        using var client = factory.CreateClient();

        var response = await client.GetAsync(
            new Uri("/provider/load?signed_payload=" + Uri.EscapeDataString(Payloads.Legacy(Payloads.LegacyJson())), UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Theory]
    [InlineData("/provider/load")]
    [InlineData("/provider/load?signed_payload_jwt=not.a.token")]
    public async Task Load_without_a_valid_payload_is_refused(string url)
    {
        using var factory = new ShipperFactory("furniture");
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri(url, UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(AppMessages.InvalidSignedPayload, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_page_without_a_session_asks_to_open_the_app_from_the_control_panel()
    {
        using var factory = new ShipperFactory("boats");
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/provider/index", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AppMessages.OpenFromControlPanel, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Boats_show_the_saved_products_in_the_sku_form()
    {
        using var factory = new ShipperFactory("boats");
        factory.Installed();
        factory.Products.Add(ShipperFactory.Store, InMemoryStoreProducts.Product("B1"), InMemoryStoreProducts.Product("B2", 2));
        using var client = factory.CreateClient();
        await SignInAsync(client);

        var html = await client.GetStringAsync(new Uri("/provider/index", UriKind.Relative), Ct);

        Assert.Contains(">B1,B2</textarea>", html, StringComparison.Ordinal);
        Assert.Contains("<td>B2</td>", html, StringComparison.Ordinal);
        Assert.Contains("__RequestVerificationToken", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Boats_import_the_skus_and_list_the_ones_not_found_without_running_their_markup()
    {
        using var factory = new ShipperFactory("boats");
        factory.Installed();
        factory.StoreCatalog.Products["B1"] = InMemoryStoreProducts.Product("B1");
        using var client = factory.CreateClient();
        await SignInAsync(client);

        var response = await PostSkusAsync(client, "B1\r\n<script>x</script>");
        var html = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["B1"], factory.Products.Files[ShipperFactory.Store].Select(p => p.Sku));
        Assert.Contains("<td>B1</td>", html, StringComparison.Ordinal);
        Assert.Contains("Product with SKU &lt;script&gt;x&lt;/script&gt; not found.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<script>x</script>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Boats_say_when_no_skus_were_typed()
    {
        using var factory = new ShipperFactory("boats");
        factory.Installed();
        using var client = factory.CreateClient();
        await SignInAsync(client);

        var html = await (await PostSkusAsync(client, " , \n")).Content.ReadAsStringAsync(Ct);

        Assert.Contains(AppMessages.NoSkus, WebUtility.HtmlDecode(html), StringComparison.Ordinal);
        Assert.False(factory.Products.Files.ContainsKey(ShipperFactory.Store));
    }

    [Fact]
    public async Task Posting_skus_without_the_antiforgery_token_is_refused()
    {
        using var factory = new ShipperFactory("boats");
        factory.Installed();
        using var client = factory.CreateClient();
        await SignInAsync(client);

        var response = await PostSkusAsync(client, "B1", withToken: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Furniture_has_no_sku_form()
    {
        using var factory = new ShipperFactory("furniture");
        using var client = factory.CreateClient();
        await SignInAsync(client);

        using var content = new FormUrlEncodedContent([new("SkusInput", "B1")]);
        var response = await client.PostAsync(new Uri("/provider/index", UriKind.Relative), content, Ct);

        Assert.True(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest);
        Assert.Empty(factory.StoreCatalog.Tokens);
    }

    [Theory]
    [InlineData("furniture")]
    [InlineData("boats")]
    public async Task Uninstall_removes_the_store(string site)
    {
        using var factory = new ShipperFactory(site);
        factory.Installed();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/provider/uninstall?signed_payload_jwt=" + Payloads.Jwt(DateTimeOffset.UtcNow), UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([ShipperFactory.Store], factory.Installations.Removed);
    }

    [Fact]
    public async Task Uninstall_with_a_bad_payload_changes_nothing()
    {
        using var factory = new ShipperFactory("furniture");
        factory.Installed();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/provider/uninstall?signed_payload_jwt=bad", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(factory.Installations.Removed);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();
}
