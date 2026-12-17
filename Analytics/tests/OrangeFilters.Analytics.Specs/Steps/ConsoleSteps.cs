using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OrangeFilters.Analytics.Specs.Support;
using OrangeFilters.ConsoleApp.Accounts;
using Reqnroll;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Steps;

/// <summary>Signing in to the console (task 5.2): the forms are filled and sent as a browser sends them.</summary>
[Binding]
[Scope(Tag = "console")]
public sealed partial class ConsoleSteps(ConsoleWorld console, IngestWorld ingest)
{
    [Given(@"^администратор ""([^""]*)"" создан командой консоли$")]
    public async Task GivenAdminCreatedAsync(string name)
    {
        await using var scope = console.Factory.Services.CreateAsyncScope();
        var accounts = scope.ServiceProvider.GetRequiredService<AdminAccounts>();
        var created = await accounts.CreateAsync(name, ConsoleWorld.Password);
        Assert.StartsWith("otpauth://totp/", created.AuthenticatorUri.AbsoluteUri, StringComparison.Ordinal);
        // the command asks for the first code from the phone before it turns the second factor on
        var codes = await accounts.ConfirmTwoFactorAsync(name, Totp.Code(created.AuthenticatorKey, DateTimeOffset.UtcNow));
        Assert.NotNull(codes);
        Assert.Equal(AdminAccounts.RecoveryCodeCount, codes.Count);
        console.AuthenticatorKeys[name] = created.AuthenticatorKey;
        console.RecoveryCodes[name] = [.. codes];
    }

    [Given(@"^в консоли есть пользователь ""([^""]*)"" с паролем и без TOTP$")]
    public async Task GivenUserWithoutTotpAsync(string name)
    {
        // created by the command, but the first code from the phone never came
        await using var scope = console.Factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AdminAccounts>().CreateAsync(name, ConsoleWorld.Password);
    }

    [When(@"^""([^""]*)"" вводит верный пароль и верный код TOTP$")]
    public async Task WhenPasswordAndTotpAsync(string name)
    {
        await PasswordAsync(name, ConsoleWorld.Password);
        await SecondStepAsync(new() { ["Code"] = Totp.Code(console.AuthenticatorKeys[name], DateTimeOffset.UtcNow) });
    }

    [When(@"^администратор вводит верный пароль без кода TOTP$")]
    public Task<HttpResponseMessage> WhenPasswordOnlyAsync() => PasswordAsync(console.AuthenticatorKeys.Keys.Single(), ConsoleWorld.Password);

    [When(@"^""([^""]*)"" вводит верный пароль$")]
    public Task<HttpResponseMessage> WhenPasswordAsync(string name) => PasswordAsync(name, ConsoleWorld.Password);

    [When(@"^""([^""]*)"" вводит верный пароль и код восстановления$")]
    public Task WhenRecoveryCodeAsync(string name) => RecoveryAsync(name, console.RecoveryCodes[name][0]);

    [When(@"^пароль введён неверно (\d+) раз подряд$")]
    public async Task WhenWrongPasswordAsync(int times)
    {
        var name = console.AuthenticatorKeys.Keys.Single();
        for (var i = 0; i < times; i++)
        {
            await console.SubmitAsync("/account/login", new Dictionary<string, string> { ["UserName"] = name, ["Password"] = $"wrong {i}" });
            Assert.Equal(HttpStatusCode.OK, console.LastResponse.StatusCode);
        }
    }

    [When(@"^без входа открывают ""([^""]*)""$")]
    [When(@"^открывают ""([^""]*)""$")]
    public Task WhenOpenedAsync(string path) => console.GetAsync(Address(path));

    [Given(@"^администратор ""([^""]*)"" вошёл в консоль$")]
    public async Task GivenSignedInAsync(string name)
    {
        await GivenAdminCreatedAsync(name);
        await WhenPasswordAndTotpAsync(name);
        await ThenSignedInAsync();
    }

    [When(@"^администратор нажимает «Выйти»$")]
    public async Task WhenSignsOutAsync()
    {
        // the layout's only form on a report page is "Выйти"
        await console.SubmitAsync("/stores", new Dictionary<string, string>());
        Assert.Equal("/account/login", console.LastResponse.Headers.Location?.OriginalString);
    }

    [Then(@"^ответ 200 и на странице таблица ""([^""]*)""$")]
    public void ThenPageWithTable(string table)
    {
        Assert.Equal(HttpStatusCode.OK, console.LastResponse.StatusCode);
        Assert.True(console.LastPage.QuerySelector($"table[data-report='{table}']") is not null,
            $"no table {table} on {console.LastResponse.RequestMessage!.RequestUri}");
    }

    [Then(@"^ответ 200 с файлом ""([^""]*)""$")]
    public async Task ThenFileAsync(string fileName)
    {
        Assert.Equal(HttpStatusCode.OK, console.LastResponse.StatusCode);
        Assert.Equal("text/csv", console.LastResponse.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", console.LastResponse.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal(fileName, console.LastResponse.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
        _file = await console.LastResponse.Content.ReadAsByteArrayAsync();
    }

    private byte[] _file = [];

    [Then(@"^в файле те же строки, что в таблице ""([^""]*)"" на странице ""([^""]*)""$")]
    public async Task ThenFileMatchesPageAsync(string table, string path)
    {
        Assert.Equal(System.Text.Encoding.UTF8.GetPreamble(), _file[..3]);
        var lines = ReportSteps.Csv(System.Text.Encoding.UTF8.GetString(_file, 3, _file.Length - 3));
        await console.GetAsync(Address(path));
        var shown = console.LastPage.QuerySelector($"table[data-report='{table}']");
        Assert.NotNull(shown);
        List<List<string>> onPage = [[.. shown.QuerySelectorAll("thead th").Select(th => th.TextContent)],
            .. shown.QuerySelectorAll("tbody tr").Select(tr => tr.QuerySelectorAll("td").Select(td => td.TextContent).ToList())];
        Assert.True(onPage.Count >= 3, "the page should have rows to compare");
        Assert.Equal(onPage, lines);
    }

    /// <summary>"/stores/{orange5}/filters" with the store's ID in place of its name.</summary>
    private string Address(string path) => StoreName().Replace(path, m => ingest.StoreIds[m.Groups[1].Value].ToString(System.Globalization.CultureInfo.InvariantCulture));

    [System.Text.RegularExpressions.GeneratedRegex(@"\{([a-z0-9]+)\}")]
    private static partial System.Text.RegularExpressions.Regex StoreName();

    [When(@"^форма входа отправлена без токена защиты от подделки$")]
    public Task WhenNoAntiforgeryAsync() => console.SubmitAsync("/account/login",
        new Dictionary<string, string> { ["UserName"] = console.AuthenticatorKeys.Keys.Single(), ["Password"] = ConsoleWorld.Password }, withToken: false);

    [Then(@"^вход выполнен и открыт список магазинов$")]
    public async Task ThenSignedInAsync()
    {
        var page = await console.FollowAsync();
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal("/stores", page.RequestMessage!.RequestUri!.AbsolutePath);
        var stores = console.LastPage.QuerySelector("table[data-report='stores']");
        Assert.True(stores is not null, "the page has no store list");
        Assert.Contains(stores.QuerySelectorAll("tbody tr"), tr => tr.TextContent.Contains("orange5", StringComparison.Ordinal));
    }

    [Then(@"^вход не выполнен$")]
    public Task ThenNotSignedInAsync() => AssertSignedOutAsync();

    [Then(@"^тот же код восстановления второй раз не подходит$")]
    public async Task ThenRecoveryCodeUsedAsync()
    {
        var name = console.RecoveryCodes.Keys.Single();
        console.NewBrowser();
        await RecoveryAsync(name, console.RecoveryCodes[name][0]);
        await AssertSignedOutAsync();
    }

    [Then(@"^вход заблокирован на (\d+) минут$")]
    public async Task ThenLockedOutAsync(int minutes)
    {
        var name = console.AuthenticatorKeys.Keys.Single();
        var end = await Database.ScalarAsync<DateTime>(
            """SELECT "LockoutEnd" FROM analytics.console_users WHERE "NormalizedUserName" = upper(@name)""", ("name", name));
        var left = new DateTimeOffset(end, TimeSpan.Zero) - DateTimeOffset.UtcNow;
        Assert.InRange(left, TimeSpan.FromMinutes(minutes - 1), TimeSpan.FromMinutes(minutes));
        // the right password and code do not help while the lock lasts
        console.NewBrowser();
        await PasswordAsync(name, ConsoleWorld.Password);
        Assert.NotNull(console.LastPage.QuerySelector("[data-error='locked']"));
        await AssertSignedOutAsync();
    }

    [Then(@"^попытка записана в журнал действий$")]
    public async Task ThenAuditedAsync()
    {
        var name = console.AuthenticatorKeys.Keys.Single();
        Assert.True(await Database.ScalarAsync<long>(
            "SELECT count(*) FROM analytics.audit_log WHERE action = 'sign_in_locked' AND actor = @name", ("name", name)) >= 1);
        Assert.Equal(4L, await Database.ScalarAsync<long>(
            "SELECT count(*) FROM analytics.audit_log WHERE action = 'sign_in_failed' AND actor = @name", ("name", name)));
    }

    [Then(@"^консоль отправляет на страницу входа$")]
    public void ThenSentToSignIn()
    {
        Assert.True(ConsoleWorld.IsRedirect(console.LastResponse), $"answered {(int)console.LastResponse.StatusCode}");
        var to = new Uri(new Uri("https://localhost"), console.LastResponse.Headers.Location!);
        Assert.Equal("/account/login", to.AbsolutePath);
        Assert.Contains("ReturnUrl=%2Fstores", to.Query, StringComparison.Ordinal);
    }

    [Then(@"^ответ (\d+)$")]
    public void ThenStatus(int status) => Assert.Equal(status, (int)console.LastResponse.StatusCode);

    [Then(@"^в ответе Content-Security-Policy без 'unsafe-inline' и X-Frame-Options DENY$")]
    public void ThenSecurityHeaders()
    {
        var headers = console.LastResponse.Headers;
        Assert.True(headers.TryGetValues("Content-Security-Policy", out var csp), "no Content-Security-Policy");
        var policy = string.Join(";", csp);
        Assert.DoesNotContain("unsafe-inline", policy, StringComparison.Ordinal);
        Assert.Contains("default-src 'self'", policy, StringComparison.Ordinal);
        Assert.Contains("frame-ancestors 'none'", policy, StringComparison.Ordinal);
        Assert.Equal("DENY", Assert.Single(headers.GetValues("X-Frame-Options")));
        Assert.Equal("nosniff", Assert.Single(headers.GetValues("X-Content-Type-Options")));
    }

    [Then(@"^cookie защиты от подделки HttpOnly, Secure и SameSite=Strict$")]
    public void ThenCookies()
    {
        // every cookie the sign-in page sets, the anti-forgery one among them
        Assert.True(console.LastResponse.Headers.TryGetValues("Set-Cookie", out var cookies), "the sign-in page sets no cookie");
        foreach (var cookie in cookies)
        {
            var attributes = cookie.Split(';').Skip(1).Select(a => a.Trim().ToUpperInvariant()).ToList();
            Assert.True(attributes.Contains("HTTPONLY") && attributes.Contains("SECURE") && attributes.Contains("SAMESITE=STRICT"), cookie);
        }
        Assert.NotNull(console.LastPage.QuerySelector("form input[name='__RequestVerificationToken']"));
    }

    private Task<HttpResponseMessage> PasswordAsync(string name, string password) =>
        console.SubmitAsync("/account/login", new Dictionary<string, string> { ["UserName"] = name, ["Password"] = password });

    /// <summary>After the right password the console asks for the second factor on a page of its own.</summary>
    private async Task SecondStepAsync(Dictionary<string, string> fields, bool recovery = false)
    {
        Assert.True(ConsoleWorld.IsRedirect(console.LastResponse), $"the password step answered {(int)console.LastResponse.StatusCode}");
        var page = console.LastResponse.Headers.Location!.OriginalString;
        Assert.StartsWith("/account/login-2fa", page, StringComparison.Ordinal);
        if (recovery)
        {
            await console.GetAsync(page);
            page = console.LastPage.QuerySelector("a[data-link='recovery']")?.GetAttribute("href");
            Assert.False(string.IsNullOrEmpty(page), "the second step has no link to a recovery code");
        }
        await console.SubmitAsync(page, fields);
    }

    private async Task RecoveryAsync(string name, string code)
    {
        await PasswordAsync(name, ConsoleWorld.Password);
        await SecondStepAsync(new() { ["RecoveryCode"] = code }, recovery: true);
    }

    private async Task AssertSignedOutAsync()
    {
        var stores = await console.GetAsync("/stores");
        Assert.True(ConsoleWorld.IsRedirect(stores), $"/stores answered {(int)stores.StatusCode} without a sign-in");
        Assert.Equal("/account/login", new Uri(new Uri("https://localhost"), stores.Headers.Location!).AbsolutePath);
    }
}
