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
    public static string? ListenUrl(string? apiUrl) => throw new NotImplementedException();

    /// <summary>The path part of the API address ("/svc"), or null for none.</summary>
    public static PathString? PathBase(string? apiUrl) => throw new NotImplementedException();
}
