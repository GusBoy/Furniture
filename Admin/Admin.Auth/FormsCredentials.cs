using System.Xml.Linq;

namespace Admin.Auth;

/// <summary>
/// The users of a legacy Web.config (<c>configuration/system.web/authentication/forms/credentials</c>) and the forms
/// timeout, checked as <c>System.Web.Security.FormsAuthentication.Authenticate</c> checked them.
/// </summary>
public sealed class FormsCredentials
{
    public static FormsCredentials Empty { get; } = new(PasswordFormat.Clear, new Dictionary<string, string>(), TimeSpan.FromMinutes(30));

    private FormsCredentials(PasswordFormat format, IReadOnlyDictionary<string, string> users, TimeSpan timeout)
    {
        Format = format;
        Users = users;
        Timeout = timeout;
    }

    public PasswordFormat Format { get; }

    /// <summary>The forms timeout (sliding), 30 minutes when the file sets none.</summary>
    public TimeSpan Timeout { get; }

    public int Count => Users.Count;

    private IReadOnlyDictionary<string, string> Users { get; }

    /// <summary>Reads the credentials of a Web.config document. Throws <see cref="FormatException"/> on what System.Web refused.</summary>
    public static FormsCredentials Parse(XDocument config) => throw new NotImplementedException();

    /// <summary>Reads the file; a missing file has no users.</summary>
    public static FormsCredentials Load(string path) => throw new NotImplementedException();

    /// <summary>True when the user exists and the password matches.</summary>
    public bool Verify(string? name, string? password) => throw new NotImplementedException();
}
