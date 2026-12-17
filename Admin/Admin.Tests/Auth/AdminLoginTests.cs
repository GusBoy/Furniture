using Admin.Auth;
using Admin.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;

namespace Admin.Tests.Auth;

public sealed class AdminLoginTests
{
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeSpan.Zero));

    private AdminLogin Login(LoginThrottle? throttle = null) =>
        new(new FixedCredentials(FormsCredentials.Parse(Configs.Document())), throttle ?? new LoginThrottle(time));

    [Fact]
    public void The_right_password_signs_in() =>
        Assert.Equal(LoginOutcome.SignedIn, Login().Check(Configs.AdminUser, Configs.AdminPassword));

    [Theory]
    [InlineData(Configs.AdminUser, "wrong")]
    [InlineData("nobody", Configs.AdminPassword)]
    [InlineData("", "")]
    [InlineData(null, null)]
    public void Anything_else_is_invalid(string? name, string? password) =>
        Assert.Equal(LoginOutcome.Invalid, Login().Check(name, password));

    [Fact]
    public void The_session_lasts_as_long_as_the_old_forms_timeout() =>
        Assert.Equal(TimeSpan.FromMinutes(45), Login().SessionLength);

    [Fact]
    public void A_locked_out_name_is_refused_even_with_the_right_password()
    {
        var login = Login();
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(LoginOutcome.Invalid, login.Check(Configs.AdminUser, "wrong"));
        }

        Assert.Equal(LoginOutcome.LockedOut, login.Check(Configs.AdminUser, Configs.AdminPassword));

        time.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal(LoginOutcome.SignedIn, login.Check(Configs.AdminUser, Configs.AdminPassword));
    }

    [Fact]
    public void A_success_resets_the_count()
    {
        var throttle = new LoginThrottle(time);
        var login = Login(throttle);
        for (var i = 0; i < 4; i++)
        {
            login.Check(Configs.AdminUser, "wrong");
        }

        login.Check(Configs.AdminUser, Configs.AdminPassword);
        login.Check(Configs.AdminUser, "wrong");

        Assert.False(throttle.IsLockedOut(Configs.AdminUser));
    }

    [Fact]
    public void Empty_names_are_not_tracked()
    {
        var throttle = new LoginThrottle(time);
        var login = Login(throttle);

        login.Check("", "x");
        login.Check(null, "x");
        login.Check("   ", "x");

        Assert.Equal(0, throttle.TrackedNames);
    }

    private sealed class FixedCredentials(FormsCredentials credentials) : ICredentialSource
    {
        public FormsCredentials Current => credentials;
    }
}
