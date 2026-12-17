using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Admin.Auth;

/// <summary>
/// The users of a legacy Web.config (<c>configuration/system.web/authentication/forms/credentials</c>) and the forms
/// timeout, checked as <c>System.Web.Security.FormsAuthentication.Authenticate</c> checked them: the user name is found
/// ignoring case, a Clear password must match exactly, a hashed one is the hex of the hash of the password's UTF-8
/// bytes, compared ignoring case. Comparisons take the same time whatever matches.
/// </summary>
public sealed class FormsCredentials
{
    private const int DefaultTimeoutMinutes = 30;

    public static FormsCredentials Empty { get; } =
        new(PasswordFormat.Clear, new Dictionary<string, string>(), TimeSpan.FromMinutes(DefaultTimeoutMinutes));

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
    public static FormsCredentials Parse(XDocument config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var forms = Child(Child(Child(config.Root, "system.web"), "authentication"), "forms");
        var timeout = ParseTimeout((string?)forms?.Attribute("timeout"));
        var credentials = Child(forms, "credentials");
        if (credentials is null)
        {
            return new FormsCredentials(PasswordFormat.Clear, new Dictionary<string, string>(), timeout);
        }

        var formatText = (string?)credentials.Attribute("passwordFormat") ?? nameof(PasswordFormat.SHA1);
        if (!Enum.TryParse<PasswordFormat>(formatText, ignoreCase: true, out var format) || !Enum.IsDefined(format) ||
            formatText.All(char.IsDigit))
        {
            throw new FormatException($"passwordFormat \"{formatText}\" is not one of Clear, SHA1, MD5, SHA256, SHA384, SHA512.");
        }

        var users = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var user in credentials.Elements().Where(e => e.Name.LocalName == "user"))
        {
            var name = (string?)user.Attribute("name");
            if (string.IsNullOrEmpty(name))
            {
                throw new FormatException("A <user> of forms/credentials has no name.");
            }

            if (!users.TryAdd(name.ToLowerInvariant(), (string?)user.Attribute("password") ?? string.Empty))
            {
                throw new FormatException($"The user \"{name}\" is listed twice in forms/credentials.");
            }
        }

        return new FormsCredentials(format, users, timeout);
    }

    /// <summary>
    /// Reads the file; a missing file has no users. Throws <see cref="FormatException"/> when the file is not XML or holds
    /// what System.Web refused.
    /// </summary>
    public static FormsCredentials Load(string path)
    {
        if (!File.Exists(path))
        {
            return Empty;
        }

        try
        {
            return Parse(XDocument.Load(path));
        }
        catch (XmlException ex)
        {
            throw new FormatException($"{Path.GetFileName(path)} is not valid XML: {ex.Message}", ex);
        }
    }

    /// <summary>True when the user exists and the password matches.</summary>
    public bool Verify(string? name, string? password)
    {
        if (name is null || password is null)
        {
            return false;
        }

        var found = Users.TryGetValue(name.ToLowerInvariant(), out var stored);
        stored ??= string.Empty;
        var clear = Format == PasswordFormat.Clear;
        var expected = Encoding.UTF8.GetBytes(clear ? stored : stored.ToUpperInvariant());
        var actual = Encoding.UTF8.GetBytes(clear ? password : Hash(password));

        // Compare even for an unknown user, so the answer takes about as long either way.
        return CryptographicOperations.FixedTimeEquals(expected, actual) & found;
    }

    private string Hash(string password)
    {
        var bytes = Encoding.UTF8.GetBytes(password);
#pragma warning disable CA5350, CA5351 // The old Web.config may store SHA1 or MD5 hashes; they are only read, never written.
        var hash = Format switch
        {
            PasswordFormat.SHA1 => SHA1.HashData(bytes),
            PasswordFormat.MD5 => MD5.HashData(bytes),
            PasswordFormat.SHA256 => SHA256.HashData(bytes),
            PasswordFormat.SHA384 => SHA384.HashData(bytes),
            PasswordFormat.SHA512 => SHA512.HashData(bytes),
            _ => throw new InvalidOperationException("Clear passwords are not hashed."),
        };
#pragma warning restore CA5350, CA5351
        return Convert.ToHexString(hash);
    }

    private static TimeSpan ParseTimeout(string? text)
    {
        if (text is null)
        {
            return TimeSpan.FromMinutes(DefaultTimeoutMinutes);
        }

        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var minutes) || minutes < 1)
        {
            throw new FormatException($"The forms timeout \"{text}\" is not a whole number of minutes above 0.");
        }

        return TimeSpan.FromMinutes(minutes);
    }

    private static XElement? Child(XElement? parent, string name) =>
        parent?.Elements().FirstOrDefault(e => e.Name.LocalName == name);
}
