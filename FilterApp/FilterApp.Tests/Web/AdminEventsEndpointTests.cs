using System.Net;
using System.Text.RegularExpressions;
using FilterApp.Application;
using FilterApp.Application.Abstractions;
using FilterApp.Infrastructure;
using FilterApp.Infrastructure.Analytics;
using FilterApp.Tests.Fakes;
using FurnitureCommon.Filters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FilterApp.Tests.Web;

/// <summary>
/// The admin events and the analytics mode in the .NET 10 app (task 5.4.0): the session user goes with the events,
/// the form switches the mode, and the "left without saving" beacon needs the session and the antiforgery token.
/// </summary>
public sealed partial class AdminEventsEndpointTests : IDisposable
{
    private readonly FilterAppFactory factory = new();
    private readonly HttpClient client;

    public AdminEventsEndpointTests() => client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
    }

    [Fact]
    public async Task Opening_the_form_reports_the_session_user()
    {
        factory.Installed();
        factory.WithSettings();
        await SignInAsync();

        await client.GetStringAsync(new Uri("/home/index", UriKind.Relative), Ct);

        Assert.Contains("opened:abc123:42:ready", factory.Admin.Events);
    }

    [Fact]
    public async Task The_form_shows_the_three_modes_with_the_current_one_chosen()
    {
        factory.Installed();
        factory.WithSettings();
        await SignInAsync();

        var html = await client.GetStringAsync(new Uri("/home/index", UriKind.Relative), Ct);

        Assert.Equal(["off", "counts", "full"], ModeRadio().Matches(html).Select(m => m.Groups[1].Value));
        Assert.Matches("<input[^>]*value=\"counts\"[^>]*checked", html);
        Assert.DoesNotMatch("<input[^>]*value=\"full\"[^>]*checked", html);
    }

    [Fact]
    public async Task Saving_switches_the_mode_and_reports_the_save_with_the_user()
    {
        factory.Installed();
        factory.WithSettings();
        await SignInAsync();
        var token = await TokenAsync();

        var response = await PostAsync("/home/index", token, ("On", "true"), ("AnalyticsMode", "full"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(AnalyticsModes.Full, factory.ReadSettings()!.CurrentAnalyticsMode());
        Assert.Contains("saved:abc123:42", factory.Admin.Events);
    }

    [Fact]
    public async Task Leaving_without_saving_is_reported()
    {
        factory.Installed();
        factory.WithSettings();
        await SignInAsync();
        var token = await TokenAsync();

        var response = await PostAsync("/home/leftunsaved", token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains("left_unsaved:abc123:42", factory.Admin.Events);
    }

    [Fact]
    public async Task The_beacon_without_the_antiforgery_token_is_refused()
    {
        factory.Installed();
        factory.WithSettings();
        await SignInAsync();

        var response = await PostAsync("/home/leftunsaved", token: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain(factory.Admin.Events, e => e.StartsWith("left_unsaved", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_beacon_without_a_session_reports_nothing()
    {
        factory.Installed();

        var response = await PostAsync("/home/leftunsaved", token: null);

        Assert.NotEqual(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(factory.Admin.Events);
    }

    [Fact]
    public async Task The_beacon_of_a_store_that_is_not_installed_reports_nothing()
    {
        factory.Installed();
        factory.WithSettings();
        await SignInAsync();
        var token = await TokenAsync();
        await factory.Stores.DeleteAsync(StoreHash.Parse(FilterAppFactory.Store), Ct);

        var response = await PostAsync("/home/leftunsaved", token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain(factory.Admin.Events, e => e.StartsWith("left_unsaved", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_form_carries_the_beacon_address_and_script()
    {
        factory.Installed();
        factory.WithSettings();
        await SignInAsync();

        var html = await client.GetStringAsync(new Uri("/home/index", UriKind.Relative), Ct);

        Assert.Contains("data-left-unsaved=\"/home/leftunsaved\"", html, StringComparison.Ordinal);
        Assert.Contains("/js/left-unsaved.js", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_the_analytics_settings_nothing_is_sent()
    {
        using var provider = Services(new Dictionary<string, string?>());

        Assert.IsType<NoAdminEvents>(provider.GetRequiredService<IAdminEvents>());
        Assert.DoesNotContain(provider.GetServices<IHostedService>(), s => s is HttpAdminEvents);
    }

    [Fact]
    public void With_the_analytics_settings_events_go_through_the_background_sender()
    {
        using var provider = Services(new Dictionary<string, string?>
        {
            ["Analytics:Endpoint"] = "https://ingest.test/e",
            ["Analytics:AdminKey"] = "server-key-0123456789",
        });

        var events = Assert.IsType<HttpAdminEvents>(provider.GetRequiredService<IAdminEvents>());
        Assert.Contains(provider.GetServices<IHostedService>(), s => ReferenceEquals(s, events));
    }

    private static ServiceProvider Services(Dictionary<string, string?> analytics)
    {
        var settings = new Dictionary<string, string?>(analytics)
        {
            ["ConnectionStrings:FilterApp"] = "Server=unused",
            ["Storage:SettingsRoot"] = Path.GetTempPath(),
            ["BigCommerce:ClientId"] = "c",
            ["BigCommerce:ClientSecret"] = "s",
            ["BigCommerce:RedirectUri"] = "https://localhost/home/auth",
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection().AddLogging();
        services.AddFilterAppApplication().AddFilterAppInfrastructure(configuration);
        return services.BuildServiceProvider();
    }

    private async Task SignInAsync()
    {
        var response = await client.GetAsync(new Uri("/home/load?signed_payload_jwt=" + Payloads.Jwt(DateTimeOffset.UtcNow), UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private async Task<string> TokenAsync()
    {
        var html = await client.GetStringAsync(new Uri("/home/index", UriKind.Relative), Ct);
        return TokenPattern().Match(html).Groups[1].Value;
    }

    private async Task<HttpResponseMessage> PostAsync(string path, string? token, params (string Key, string Value)[] fields)
    {
        var form = fields.ToList();
        if (token is not null)
        {
            form.Add(("__RequestVerificationToken", token));
        }

        using var content = new FormUrlEncodedContent(form.Select(f => new KeyValuePair<string, string>(f.Key, f.Value)));
        return await client.PostAsync(new Uri(path, UriKind.Relative), content, Ct);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();

    [GeneratedRegex("<input type=\"radio\" name=\"AnalyticsMode\" value=\"([a-z]+)\"")]
    private static partial Regex ModeRadio();
}
