using System.ComponentModel.DataAnnotations;

namespace Admin.Hosting;

/// <summary>The "Admin" section of appsettings.json.</summary>
public sealed class AdminHostOptions
{
    public const string Section = "Admin";

    /// <summary>
    /// The prepared copy of the old Web.config (made with --prepare-config). The legacy code reads its settings there and
    /// the sign-in reads the users there. Empty: "{entry assembly}.dll.config" next to the host.
    /// </summary>
    public string? LegacyConfigPath { get; set; }

    /// <summary>
    /// The old site's folder (the one with App_Data, Import and Stock). The legacy code reads its data files there, so
    /// they are not copied into the new site. Empty: the new site's folder.
    /// </summary>
    public string? LegacyContentRoot { get; set; }

    /// <summary>Where the cookie keys are kept, so sign-ins survive an app pool recycle. Empty: in memory.</summary>
    public string? DataProtectionKeysPath { get; set; }

    /// <summary>Stop the start when the legacy config cannot be read (true outside tests).</summary>
    public bool RequireLegacyConfig { get; set; } = true;

    /// <summary>Secure cookies, HTTPS redirection and HSTS. Turn off only for a site that has no certificate yet.</summary>
    public bool RequireHttps { get; set; } = true;

    /// <summary>How long a session keeps its server-side lists without a request (the old InProc default).</summary>
    [Range(1, 24 * 60)]
    public int SessionIdleMinutes { get; set; } = 20;
}
