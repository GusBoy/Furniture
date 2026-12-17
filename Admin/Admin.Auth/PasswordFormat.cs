namespace Admin.Auth;

/// <summary>The passwordFormat values of &lt;credentials&gt; that FormsAuthentication.Authenticate understood.</summary>
public enum PasswordFormat
{
    Clear,
    SHA1,
    MD5,
    SHA256,
    SHA384,
    SHA512,
}
