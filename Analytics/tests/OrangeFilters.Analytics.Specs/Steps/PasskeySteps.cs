using System.Net;
using OrangeFilters.Analytics.Specs.Support;
using Reqnroll;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Steps;

/// <summary>
/// Passkeys in the console (task 5.2.1). The page's script asks the console for options, hands them to the browser's WebAuthn and
/// sends the answer in the form; a step does the same with <see cref="SoftwareAuthenticator"/> in place of the browser.
/// </summary>
[Binding]
[Scope(Tag = "console")]
public sealed class PasskeySteps(ConsoleWorld console) : IDisposable
{
    private const string ConsoleOrigin = "https://localhost";
    private readonly Dictionary<string, SoftwareAuthenticator> _keys = new(StringComparer.Ordinal);

    [Given(@"^""([^""]*)"" добавил ключ доступа ""([^""]*)""$")]
    public async Task AddedAsync(string name, string key)
    {
        await AddAsync(name, key);
        Assert.True(ConsoleWorld.IsRedirect(console.LastResponse), $"adding the key answered {(int)console.LastResponse.StatusCode}");
        await console.FollowAsync();
        Assert.Equal("/account/passkeys", console.LastResponse.RequestMessage!.RequestUri!.AbsolutePath);
        Assert.Contains(console.LastPage.QuerySelectorAll("[data-passkey-name]"), li => li.GetAttribute("data-passkey-name") == key);
    }

    [When(@"^""([^""]*)"" добавляет ключ доступа ""([^""]*)""$")]
    public Task AddAsync(string name, string key)
    {
        _ = name; // the key is added to the account the browser is signed in as
        var authenticator = _keys[key] = new SoftwareAuthenticator();
        return CeremonyAsync("/account/passkeys", "form[data-passkey='create']", new() { ["Name"] = key },
            options => authenticator.Create(options, ConsoleOrigin));
    }

    [When(@"^""([^""]*)"" удаляет ключ доступа ""([^""]*)""$")]
    public async Task RemoveAsync(string name, string key)
    {
        _ = name;
        await console.SubmitAsync("/account/passkeys", new Dictionary<string, string>(),
            form: $"form[data-form='passkey-remove'][data-passkey-name='{key}']");
        Assert.True(ConsoleWorld.IsRedirect(console.LastResponse), $"removing the key answered {(int)console.LastResponse.StatusCode}");
    }

    /// <summary>A new browser window with no sign-in, on the console's sign-in page.</summary>
    [When(@"^""([^""]*)"" входит по ключу доступа ""([^""]*)""$")]
    public Task SignInAsync(string name, string key) => SignInAsync(name, key, ConsoleOrigin);

    [When(@"^""([^""]*)"" входит по ключу доступа ""([^""]*)"" со страницы ""([^""]*)""$")]
    public async Task SignInAsync(string name, string key, string page)
    {
        _ = name;
        console.NewBrowser();
        // a look-alike page passes the console's options through to the browser and the answer back to the console
        await CeremonyAsync("/account/login", "form[data-passkey='get']", new(), options => _keys[key].Get(options, page));
    }

    [Given(@"^прошло 2 часа после входа$")]
    public void TwoHoursLater() => console.Clock.Advance(TimeSpan.FromHours(2));

    [Then(@"^консоль просит войти снова, ключ не добавлен$")]
    public async Task NotAddedAsync()
    {
        Assert.True(ConsoleWorld.IsRedirect(console.LastResponse), $"answered {(int)console.LastResponse.StatusCode}");
        var to = new Uri(new Uri(ConsoleOrigin), console.LastResponse.Headers.Location!);
        Assert.Equal("/account/login", to.AbsolutePath);
        Assert.Contains("ReturnUrl=%2Faccount%2Fpasskeys", to.Query, StringComparison.Ordinal);
        Assert.Equal(0L, await Database.ScalarAsync<long>("SELECT count(*) FROM analytics.console_userpasskeys"));
    }

    [Then(@"^в журнале действий ""passkey_added"" с ключом ""([^""]*)"" и ""sign_in"" по ключу$")]
    public async Task AuditedAsync(string key)
    {
        await RemovedAuditedAsync("passkey_added", key);
        Assert.Equal(1L, await Database.ScalarAsync<long>(
            """SELECT count(*) FROM analytics.audit_log WHERE action = 'sign_in' AND actor = 'gus' AND details ->> 'method' = 'passkey'"""));
    }

    [Then(@"^в журнале действий ""(passkey_removed)"" с ключом ""([^""]*)""$")]
    public async Task RemovedAuditedAsync(string action, string key) => Assert.Equal(1L, await Database.ScalarAsync<long>(
        "SELECT count(*) FROM analytics.audit_log WHERE action = @action AND actor = 'gus' AND details ->> 'name' = @key", ("action", action), ("key", key)));

    /// <summary>
    /// What the page's script does: send the form to the console for options, ask the authenticator, put its answer in the form and
    /// send the form. When the console answers the options with anything but JSON (a redirect to sign in again), the script follows
    /// it and so does the step.
    /// </summary>
    private async Task CeremonyAsync(string path, string form, Dictionary<string, string> fields, Func<string, string> authenticator)
    {
        await console.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, console.LastResponse.StatusCode);
        var shown = console.LastPage.QuerySelector(form);
        Assert.True(shown is not null, $"{path} has no {form}");
        var optionsUrl = shown.GetAttribute("data-options");
        Assert.False(string.IsNullOrEmpty(optionsUrl), $"{form} does not say where its options come from");
        var token = shown.QuerySelector("input[name='__RequestVerificationToken']")?.GetAttribute("value") ?? "";
        var options = await console.PostAsync(optionsUrl, new Dictionary<string, string>(fields) { ["__RequestVerificationToken"] = token });
        if (options.Content.Headers.ContentType?.MediaType != "application/json") return;
        var credential = authenticator(await options.Content.ReadAsStringAsync());
        await console.PostAsync(shown.GetAttribute("action")!,
            new Dictionary<string, string>(fields) { ["__RequestVerificationToken"] = token, ["CredentialJson"] = credential });
    }

    public void Dispose()
    {
        foreach (var key in _keys.Values) key.Dispose();
    }
}
