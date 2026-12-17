using System.Globalization;
using System.Security;
using System.Xml.Linq;
using Admin.Auth;
using Microsoft.Extensions.Time.Testing;

namespace Admin.Specs.Steps;

[Binding]
public sealed class SignInSteps
{
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeSpan.Zero));
    private readonly MutableCredentials source = new();
    private string format = "Clear";
    private string users = string.Empty;
    private string timeout = "30";
    private AdminLogin? login;
    private LoginOutcome? outcome;

    private AdminLogin Login => login ??= new AdminLogin(source, new LoginThrottle(time));

    [Given(@"^the old Web\.config lists these users with (clear|SHA1) passwords:$")]
    public void GivenTheUsers(string kind, DataTable table)
    {
        format = kind == "clear" ? "Clear" : kind;
        users = string.Concat(table.Rows.Select(r =>
            $"<user name=\"{SecurityElement.Escape(r["name"])}\" password=\"{SecurityElement.Escape(r["password"])}\" />"));
        Reload();
    }

    [Given(@"^the old forms timeout is (\d+) minutes$")]
    public void GivenTheTimeout(int minutes)
    {
        timeout = minutes.ToString(CultureInfo.InvariantCulture);
        Reload();
    }

    [Given(@"^""([^""]*)"" has typed a wrong password (\d+) times$")]
    public void GivenWrongPasswords(string name, int times)
    {
        for (var i = 0; i < times; i++)
        {
            Assert.Equal(LoginOutcome.Invalid, Login.Check(name, "wrong-" + i));
        }
    }

    [When(@"^""([^""]*)"" signs in with ""([^""]*)""$")]
    public void WhenSignsIn(string name, string password) => outcome = Login.Check(name, password);

    [When(@"^(\d+) minutes pass$")]
    public void WhenMinutesPass(int minutes) => time.Advance(TimeSpan.FromMinutes(minutes));

    [Then(@"^the sign-in succeeds$")]
    public void ThenSucceeds() => Assert.Equal(LoginOutcome.SignedIn, outcome);

    [Then(@"^the sign-in is refused with ""([^""]*)""$")]
    public void ThenRefused(string message)
    {
        var expected = outcome switch
        {
            LoginOutcome.Invalid => AdminLogin.InvalidMessage,
            LoginOutcome.LockedOut => AdminLogin.LockedOutMessage,
            _ => "(signed in)",
        };
        Assert.Equal(message, expected);
    }

    [Then(@"^the session lasts (\d+) minutes$")]
    public void ThenSessionLasts(int minutes) => Assert.Equal(TimeSpan.FromMinutes(minutes), Login.SessionLength);

    private void Reload() => source.Current = FormsCredentials.Parse(XDocument.Parse($"""
        <configuration>
          <system.web>
            <authentication mode="Forms">
              <forms loginUrl="~/Account/Login" timeout="{timeout}">
                <credentials passwordFormat="{format}">{users}</credentials>
              </forms>
            </authentication>
          </system.web>
        </configuration>
        """));

    private sealed class MutableCredentials : ICredentialSource
    {
        public FormsCredentials Current { get; set; } = FormsCredentials.Empty;
    }
}
