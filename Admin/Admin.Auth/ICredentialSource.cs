namespace Admin.Auth;

/// <summary>Where the current credentials come from.</summary>
public interface ICredentialSource
{
    FormsCredentials Current { get; }
}

/// <summary>Credentials read from a config file, read again when the file changes (as IIS restarted the old site).</summary>
public sealed class FileCredentialSource(string path) : ICredentialSource
{
    public string Path { get; } = path;

    public FormsCredentials Current => throw new NotImplementedException();
}
