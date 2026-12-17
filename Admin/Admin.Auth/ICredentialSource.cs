namespace Admin.Auth;

/// <summary>Where the current credentials come from.</summary>
public interface ICredentialSource
{
    FormsCredentials Current { get; }
}

/// <summary>
/// Credentials read from a config file, read again when the file changes (as IIS restarted the old site on a Web.config
/// change). A missing or unreadable file lets nobody in; the start-up check names the reason.
/// </summary>
public sealed class FileCredentialSource(string path) : ICredentialSource
{
    private Snapshot snapshot = new(DateTime.MinValue, -1, FormsCredentials.Empty);

    public string Path { get; } = path;

    public FormsCredentials Current
    {
        get
        {
            var file = new FileInfo(Path);
            var stamp = file.Exists ? file.LastWriteTimeUtc : DateTime.MinValue;
            var length = file.Exists ? file.Length : -1;
            var current = Volatile.Read(ref snapshot);
            if (current.Written == stamp && current.Length == length && current.Length != -1)
            {
                return current.Credentials;
            }

            var next = new Snapshot(stamp, length, Read());
            Volatile.Write(ref snapshot, next);
            return next.Credentials;
        }
    }

    private FormsCredentials Read()
    {
        try
        {
            return FormsCredentials.Load(Path);
        }
        catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException)
        {
            return FormsCredentials.Empty;
        }
    }

    private sealed record Snapshot(DateTime Written, long Length, FormsCredentials Credentials);
}
