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

    public LoginOutcome Check(string? login, string? password) => throw new NotImplementedException();

    internal LoginThrottle Throttle { get; } = throttle;
}
