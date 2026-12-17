using System.Data.Common;
using System.Net;
using System.Text.RegularExpressions;
using FilterApp.Application;
using FilterApp.Tests.Fakes;

namespace FilterApp.Tests.Web;

/// <summary>
/// The store owner's Analytics tab over HTTP (task 5.4; features/console-reports.feature names the data side). The store
/// comes only from the session BigCommerce vouched for; nothing in the address can pick another store.
/// </summary>
public sealed partial class AnalyticsTabTests : IDisposable
{
    private readonly FilterAppFactory factory = new();
    private readonly HttpClient client;
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public AnalyticsTabTests() => client = factory.CreateClient();

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
    }

    private async Task SignInAsync()
    {
        factory.Installed();
        factory.WithSettings();
        var response = await client.GetAsync(new Uri("/home/load?signed_payload_jwt=" + Payloads.Jwt(DateTimeOffset.UtcNow), UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private async Task<(HttpStatusCode Status, string Html)> GetAsync(string url)
    {
        var response = await client.GetAsync(new Uri(url, UriKind.Relative), Ct);
        // Razor writes non-ASCII letters as character references; decode them so the checks read what a browser shows.
        return (response.StatusCode, WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Ct)));
    }

    [Fact]
    public async Task The_tab_without_a_session_asks_to_open_the_app_from_the_control_panel()
    {
        var (status, html) = await GetAsync("/analytics");

        Assert.Equal(HttpStatusCode.Unauthorized, status);
        Assert.Contains(AppMessages.OpenFromControlPanel, html, StringComparison.Ordinal);
        Assert.Empty(factory.Analytics.Asked);
    }

    [Theory]
    [InlineData("a-different-app-secret-of-32-bytes", Payloads.ClientId, 10)]
    [InlineData(Payloads.Secret, "another-app", 10)]
    [InlineData(Payloads.Secret, Payloads.ClientId, -20)]
    public async Task A_forged_or_stale_payload_does_not_open_the_tab(string secret, string audience, int minutes)
    {
        factory.Installed();
        var jwt = Payloads.Jwt(DateTimeOffset.UtcNow.AddMinutes(minutes < 0 ? minutes : 0), audience: audience, secret: secret);

        var load = await client.GetAsync(new Uri("/home/load?signed_payload_jwt=" + jwt, UriKind.Relative), Ct);
        var (status, _) = await GetAsync("/analytics");

        Assert.Equal(HttpStatusCode.BadRequest, load.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, status);
        Assert.Empty(factory.Analytics.Asked);
    }

    [Fact]
    public async Task The_owner_sees_the_overview_of_the_session_store_in_English()
    {
        await SignInAsync();

        var (status, html) = await GetAsync("/analytics");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("<h1>Overview</h1>", html, StringComparison.Ordinal);
        Assert.Contains("List views", html, StringComparison.Ordinal);
        Assert.DoesNotMatch(Cyrillic(), html);
        var asked = Assert.Single(factory.Analytics.Asked);
        Assert.Equal((FilterAppFactory.Store, "overview"), (asked.Store.Value, asked.Screen));
    }

    [Theory]
    [InlineData("filters")]
    [InlineData("dead-ends")]
    [InlineData("search")]
    public async Task Each_owner_screen_is_asked_for_by_name(string screen)
    {
        await SignInAsync();

        var (status, _) = await GetAsync("/analytics/" + screen);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(screen, Assert.Single(factory.Analytics.Asked).Screen);
    }

    [Fact]
    public async Task A_store_in_the_address_is_ignored()
    {
        await SignInAsync();

        var (status, _) = await GetAsync("/analytics/overview?store=acme&storeHash=acme&store_hash=acme&id=2&context=stores/acme");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(FilterAppFactory.Store, Assert.Single(factory.Analytics.Asked).Store.Value);
    }

    [Theory]
    [InlineData("visitors")]
    [InlineData("setup")]
    [InlineData("admin")]
    [InlineData("data")]
    public async Task Console_screens_are_not_in_the_tab(string screen)
    {
        await SignInAsync();

        var (status, _) = await GetAsync("/analytics/" + screen);

        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.Empty(factory.Analytics.Asked);
    }

    [Fact]
    public async Task The_period_and_category_reach_the_analytics()
    {
        await SignInAsync();

        await GetAsync("/analytics/filters?from=2027-01-02&to=2027-01-09&category=7");

        var asked = Assert.Single(factory.Analytics.Asked);
        Assert.Equal((new DateOnly(2027, 1, 2), new DateOnly(2027, 1, 9), (int?)7), (asked.From, asked.To, asked.Category));
    }

    [Fact]
    public async Task A_bad_period_is_refused()
    {
        await SignInAsync();

        var (status, html) = await GetAsync("/analytics/overview?from=2027-01-09&to=2027-01-02");

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Contains("period", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Without_an_analytics_connection_the_tab_says_so_and_the_settings_still_open()
    {
        factory.Analytics.IsConnected = false;
        await SignInAsync();

        var (status, html) = await GetAsync("/analytics");
        var (settingsStatus, _) = await GetAsync("/home/index");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Analytics is not connected", html, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, settingsStatus);
        Assert.Empty(factory.Analytics.Asked);
    }

    [Fact]
    public async Task A_store_the_analytics_does_not_know_yet_gets_a_message()
    {
        factory.Analytics.Answer = _ => null;
        await SignInAsync();

        var (status, html) = await GetAsync("/analytics");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("No analytics for this store yet", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task When_the_analytics_database_fails_the_tab_says_so_without_an_error_page()
    {
        factory.Analytics.Failure = new TestDbException();
        await SignInAsync();

        var (status, html) = await GetAsync("/analytics");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Contains("Analytics is unavailable right now", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_settings_page_links_to_the_tab_and_the_tab_back_to_the_settings()
    {
        await SignInAsync();

        var (_, settings) = await GetAsync("/home/index");
        var (_, tab) = await GetAsync("/analytics");

        Assert.Contains("href=\"/analytics\"", settings, StringComparison.Ordinal);
        Assert.Contains("href=\"/home/index\"", tab, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_category_links_stay_in_the_tab()
    {
        factory.Analytics.Answer = _ => new OrangeFilters.Analytics.Reports.OwnerPage(
            new OrangeFilters.Analytics.Reports.FiltersReport(FakeOwnerAnalytics.Overview().Store, FakeOwnerAnalytics.Period, null,
                [new OrangeFilters.Analytics.Reports.CategoryRef(7, "Sofas")], [], []), FakeOwnerAnalytics.Period);
        await SignInAsync();

        var (_, html) = await GetAsync("/analytics/filters");

        Assert.Contains("href=\"/analytics/filters?from=2027-01-01&amp;to=2027-01-30&amp;category=7\"".Replace("&amp;", "&", StringComparison.Ordinal), html, StringComparison.Ordinal);
        Assert.DoesNotContain("/stores/", html, StringComparison.Ordinal);
        Assert.DoesNotContain(".csv", html, StringComparison.Ordinal);
    }

    private sealed class TestDbException : DbException;

    [GeneratedRegex("[А-Яа-яЁё]")]
    private static partial Regex Cyrillic();
}
