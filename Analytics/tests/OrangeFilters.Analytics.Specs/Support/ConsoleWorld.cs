using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using OrangeFilters.ConsoleApp;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Support;

/// <summary>
/// The console as a browser meets it (task 5.2): the real host over https://localhost, Identity in PostgreSQL under the console's own
/// login of_console (a member of analytics_admin), the reports under of_read. A browser keeps its cookies and does not follow
/// redirects by itself, so a step sees where the console sends it. A new browser starts with no cookies.
/// </summary>
public sealed class ConsoleWorld : IAsyncDisposable
{
    public const string Password = "spec: correct horse battery staple";

    private WebApplicationFactory<ConsoleEntry>? _factory;

    public WebApplicationFactory<ConsoleEntry> Factory => _factory ??= Start();

    public HttpClient Browser { get; private set; } = default!;

    public Dictionary<string, string> AuthenticatorKeys { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, List<string>> RecoveryCodes { get; } = new(StringComparer.Ordinal);

    public HttpResponseMessage LastResponse { get; private set; } = default!;

    public IDocument LastPage { get; private set; } = default!;

    private WebApplicationFactory<ConsoleEntry> Start()
    {
        var factory = new WebApplicationFactory<ConsoleEntry>().WithWebHostBuilder(web =>
        {
            web.UseEnvironment("Specs");
            web.UseSetting("ConnectionStrings:AnalyticsConsole", Database.As("of_console"));
            web.UseSetting("ConnectionStrings:AnalyticsRead", Database.As("of_read"));
        });
        NewBrowser(factory);
        return factory;
    }

    public void NewBrowser() => NewBrowser(Factory);

    private void NewBrowser(WebApplicationFactory<ConsoleEntry> factory)
    {
        Browser?.Dispose();
        Browser = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = true,
        });
    }

    public async Task<HttpResponseMessage> GetAsync(string path)
    {
        _ = Factory;
        return await KeepAsync(await Browser.GetAsync(new Uri(path, UriKind.Relative)));
    }

    /// <summary>Follows redirects from the last answer, as a browser would, and answers the page it lands on.</summary>
    public async Task<HttpResponseMessage> FollowAsync()
    {
        for (var hops = 0; IsRedirect(LastResponse) && hops < 5; hops++)
            await GetAsync(LastResponse.Headers.Location!.OriginalString);
        return LastResponse;
    }

    /// <summary>Opens the page, fills the form whose fields are given, and sends it with the page's own anti-forgery token.</summary>
    public async Task<HttpResponseMessage> SubmitAsync(string path, IReadOnlyDictionary<string, string> fields, bool withToken = true)
    {
        var page = await GetAsync(path);
        Assert.True(page.StatusCode == HttpStatusCode.OK, $"{path} answered {(int)page.StatusCode}");
        var form = new Dictionary<string, string>(fields, StringComparer.Ordinal);
        if (withToken)
        {
            var token = LastPage.QuerySelector("form input[name='__RequestVerificationToken']")?.GetAttribute("value");
            Assert.False(string.IsNullOrEmpty(token), $"the form on {path} has no anti-forgery token");
            form["__RequestVerificationToken"] = token;
        }
        using var content = new FormUrlEncodedContent(form);
        var action = LastPage.QuerySelector("form[method='post']")?.GetAttribute("action");
        return await KeepAsync(await Browser.PostAsync(new Uri(string.IsNullOrEmpty(action) ? path : action, UriKind.Relative), content));
    }

    public static bool IsRedirect(HttpResponseMessage response) => (int)response.StatusCode is >= 300 and < 400;

    private async Task<HttpResponseMessage> KeepAsync(HttpResponseMessage response)
    {
        LastResponse = response;
        LastPage = await new HtmlParser().ParseDocumentAsync(await response.Content.ReadAsStringAsync());
        return response;
    }

    public async ValueTask DisposeAsync()
    {
        Browser?.Dispose();
        if (_factory is not null) await _factory.DisposeAsync();
    }
}
