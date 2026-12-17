namespace FurnitureWorker.Host.Hosting;

/// <summary>
/// Where Kestrel listens, from Worker:ApiUrl (the legacy ServiceApiUrl). The legacy HttpSelfHostServer used the default
/// HostNameComparisonMode.StrongWildcard, so "http://localhost:8090" answered on every host name and interface; the
/// remote callers (shipping-rate sites, client admin) rely on that. Kestrel therefore listens on every interface on that
/// port ("http://*:8090"). A path in the address ("http://host:8090/svc") becomes the path base, as before.
/// </summary>
public static class ApiAddress
{
    /// <summary>The Kestrel URL for the API address, or null when there is no (valid) address.</summary>
    public static string? ListenUrl(string? apiUrl) =>
        Parse(apiUrl) is { } uri ? FormattableString.Invariant($"{uri.Scheme}://*:{uri.Port}") : null;

    /// <summary>The path part of the API address ("/svc"), or null for none.</summary>
    public static PathString? PathBase(string? apiUrl)
    {
        var path = Parse(apiUrl)?.AbsolutePath.TrimEnd('/');
        return string.IsNullOrEmpty(path) ? (PathString?)null : new PathString(path);
    }

    private static Uri? Parse(string? apiUrl) =>
        Uri.TryCreate(apiUrl?.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            ? uri
            : null;
}
