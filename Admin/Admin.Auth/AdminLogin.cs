namespace Admin.Auth;

public enum LoginOutcome
{
    SignedIn,
    Invalid,
    LockedOut,
}

/// <summary>The sign-in check of both admin sites: the legacy credentials and the lockout.</summary>
public sealed class AdminLogin(ICredentialSource credentials, LoginThrottle throttle)
{
    /// <summary>The old sites' message for a wrong or empty user name or password.</summary>
    public const string InvalidMessage = "The user name or password provided is incorrect.";

    public const string LockedOutMessage = "Too many failed sign-in attempts. Try again in a few minutes.";

    /// <summary>The cookie lifetime: the forms timeout of the legacy file.</summary>
    public TimeSpan SessionLength => credentials.Current.Timeout;

    internal LoginThrottle Throttle { get; } = throttle;

    public LoginOutcome Check(string? login, string? password)
    {
        var tracked = !string.IsNullOrWhiteSpace(login);
        if (tracked && Throttle.IsLockedOut(login!))
        {
            // Not checked at all while locked, so guessing gains nothing.
            return LoginOutcome.LockedOut;
        }

        if (credentials.Current.Verify(login, password))
        {
            Throttle.RecordSuccess(login!);
            return LoginOutcome.SignedIn;
        }

        if (tracked)
        {
            Throttle.RecordFailure(login!);
        }

        return LoginOutcome.Invalid;
    }
}
