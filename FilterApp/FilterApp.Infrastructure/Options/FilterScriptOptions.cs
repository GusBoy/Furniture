namespace FilterApp.Infrastructure.Options;

/// <summary>
/// The storefront script ("FilterScript" section; legacy keys FilterScriptBaseUrl, FilterScriptVersion).
/// While either is empty the app publishes no page tags, as before.
/// </summary>
public sealed class FilterScriptOptions
{
    public const string Section = "FilterScript";

    public string BaseUrl { get; set; } = string.Empty;

    public string Version { get; set; } = string.Empty;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(Version);
}
