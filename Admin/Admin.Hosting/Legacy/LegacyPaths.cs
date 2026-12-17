namespace Admin.Hosting.Legacy;

/// <summary>
/// The old site's folder for the legacy code, which reads files with static calls (App_Data, Import, Stock). Set once at
/// start from <see cref="AdminHostOptions.LegacyContentRoot"/>.
/// </summary>
public static class LegacyPaths
{
    private static string contentRoot = AppContext.BaseDirectory;

    public static string ContentRoot => Volatile.Read(ref contentRoot);

    /// <summary>A path under <see cref="ContentRoot"/>.</summary>
    public static string Combine(params string[] parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        return Path.Combine([ContentRoot, .. parts]);
    }

    internal static void Set(string? root) =>
        Volatile.Write(ref contentRoot, string.IsNullOrWhiteSpace(root) ? AppContext.BaseDirectory : Path.GetFullPath(root));
}
