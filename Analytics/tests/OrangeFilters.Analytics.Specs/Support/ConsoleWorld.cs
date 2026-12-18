using OrangeFilters.Analytics.Reports;
using OrangeFilters.ConsoleApp.Clients;
using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using OrangeFilters.ConsoleApp;
using OrangeFilters.ConsoleApp.Accounts;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Support;

/// <summary>
/// The console as a browser meets it (task 5.2): the real host over https://localhost, Identity in PostgreSQL under the console's own
/// login of_console (a member of analytics_admin), the reports under of_read. A browser keeps its cookies and does not follow
/// redirects by itself, so a step sees where the console sends it. A new browser starts with no cookies. The console's clock starts at
/// the real time and moves only when a step moves it, as for "signed in 2 hours ago"; the phone and Identity's check of its codes
/// keep the real time.
/// </summary>
public sealed class ConsoleWorld : IAsyncDisposable
{
    public const string Password = "spec: correct horse battery staple";

    private WebApplicationFactory<ConsoleEntry>? _factory;

    public WebApplicationFactory<ConsoleEntry> Factory => _factory ??= Start();

    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    public HttpClient Browser { get; private set; } = default!;

    public Dictionary<string, string> AuthenticatorKeys { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, List<string>> RecoveryCodes { get; } = new(StringComparer.Ordinal);

    public HttpResponseMessage LastResponse { get; private set; } = default!;

    public IDocument LastPage { get; private set; } = default!;

    /// <summary>
    /// What the card's reader of owner contacts answers; a spec may swap it at any time. Null means the console's own reader as
    /// Program wires it (filters.store in the shared PostgreSQL); the default answers nothing, so other specs never touch filters.
    /// </summary>
    public IStoreContacts? Contacts { get; set; } = new NoStoreContacts();

    /// <summary>The reader exactly as Program registers it, under the console's own configuration.</summary>
    public IStoreContacts OwnContacts => ((ForwardContacts)Factory.Services.GetRequiredService<IStoreContacts>()).Own;

    private sealed class ForwardContacts(ConsoleWorld world, IStoreContacts own) : IStoreContacts
    {
        public IStoreContacts Own => own;

        public Task<StoreContact> ContactAsync(string storeHash, CancellationToken ct) => (world.Contacts ?? own).ContactAsync(storeHash, ct);
    }

    private WebApplicationFactory<ConsoleEntry> Start()
    {
        var factory = new WebApplicationFactory<ConsoleEntry>().WithWebHostBuilder(web =>
        {
            web.UseEnvironment("Specs");
            web.UseSetting("ConnectionStrings:AnalyticsConsole", Database.As("of_console"));
            web.UseSetting("ConnectionStrings:AnalyticsRead", Database.As("of_read"));
            web.ConfigureTestServices(services =>
            {
                services.AddSingleton<TimeProvider>(Clock);
                // keep Program's own registration behind the spec's switch, so the specs read through the console's real wiring
                var wired = services.Single(d => d.ServiceType == typeof(IStoreContacts));
                services.Remove(wired);
                services.AddSingleton<IStoreContacts>(sp => new ForwardContacts(this, (IStoreContacts)wired.ImplementationFactory!(sp)));
            });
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
        // a browser names the page a form or a script was sent from; passkeys are checked against it
        Browser.DefaultRequestHeaders.Add("Origin", "https://localhost");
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

    /// <summary>
    /// Opens the page, fills the form (the first one that posts, or the one <paramref name="form"/> picks) with the fields given, and
    /// sends it with its own hidden fields and anti-forgery token.
    /// </summary>
    public async Task<HttpResponseMessage> SubmitAsync(string path, IReadOnlyDictionary<string, string> fields, bool withToken = true,
        string form = "form[method='post']")
    {
        var page = await GetAsync(path);
        Assert.True(page.StatusCode == HttpStatusCode.OK, $"{path} answered {(int)page.StatusCode}");
        var shown = LastPage.QuerySelector(form);
        Assert.True(shown is not null, $"{path} has no {form}");
        var values = new Dictionary<string, string>(fields, StringComparer.Ordinal);
        // as a browser does, the form's own hidden fields go with it; the token is added (or left out) below
        foreach (var hidden in shown.QuerySelectorAll("input[type='hidden'][name]"))
        {
            var name = hidden.GetAttribute("name")!;
            if (name != "__RequestVerificationToken") values.TryAdd(name, hidden.GetAttribute("value") ?? "");
        }
        if (withToken)
        {
            var token = shown.QuerySelector("input[name='__RequestVerificationToken']")?.GetAttribute("value");
            Assert.False(string.IsNullOrEmpty(token), $"the form on {path} has no anti-forgery token");
            values["__RequestVerificationToken"] = token;
        }
        using var content = new FormUrlEncodedContent(values);
        var action = shown.GetAttribute("action");
        return await KeepAsync(await Browser.PostAsync(new Uri(string.IsNullOrEmpty(action) ? path : action, UriKind.Relative), content));
    }

    /// <summary>Makes an admin as the <c>create-admin</c> command does, the first code from the phone included.</summary>
    public async Task CreateAdminAsync(string name)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var accounts = scope.ServiceProvider.GetRequiredService<AdminAccounts>();
        var created = await accounts.CreateAsync(name, Password);
        Assert.StartsWith("otpauth://totp/", created.AuthenticatorUri.AbsoluteUri, StringComparison.Ordinal);
        // the command asks for the first code from the phone before it turns the second factor on
        var codes = await accounts.ConfirmTwoFactorAsync(name, Totp.Code(created.AuthenticatorKey, DateTimeOffset.UtcNow));
        Assert.NotNull(codes);
        Assert.Equal(AdminAccounts.RecoveryCodeCount, codes.Count);
        AuthenticatorKeys[name] = created.AuthenticatorKey;
        RecoveryCodes[name] = [.. codes];
    }

    /// <summary>The password, then the code from the phone, as a browser sends them; answers where the console sends the browser.</summary>
    public async Task<HttpResponseMessage> SignInAsync(string name, string loginPage = "/account/login")
    {
        // a browser that is still signed in also has the layout's "Выйти" form: the sign-in form is the one in the page itself
        await SubmitAsync(loginPage, new Dictionary<string, string> { ["UserName"] = name, ["Password"] = Password }, form: "main form[method='post']");
        Assert.True(IsRedirect(LastResponse), $"the password step answered {(int)LastResponse.StatusCode}");
        var second = LastResponse.Headers.Location!.OriginalString;
        Assert.True(second.StartsWith("/account/login-2fa", StringComparison.Ordinal), $"the password step sent the browser to {second}");
        return await SubmitAsync(second, new Dictionary<string, string> { ["Code"] = Totp.Code(AuthenticatorKeys[name], DateTimeOffset.UtcNow) },
            form: "main form[method='post']");
    }

    /// <summary>Sends fields as a form (or a page's script) does, without opening a page first.</summary>
    public async Task<HttpResponseMessage> PostAsync(string path, IReadOnlyDictionary<string, string> fields)
    {
        using var content = new FormUrlEncodedContent(fields);
        return await KeepAsync(await Browser.PostAsync(new Uri(path, UriKind.Relative), content));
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
