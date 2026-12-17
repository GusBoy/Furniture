namespace FurnitureWorker.Application.Options;

/// <summary>
/// The worker's settings (section "Worker"). The legacy app.config keys still work: the host maps ServiceApiUrl,
/// SecretKeyToRunFurnitureService, RunActionOnStart and the job time keys onto these (LegacyConfigFile.KeyMap).
/// </summary>
public sealed class WorkerOptions
{
    public const string Section = "Worker";

    /// <summary>The address the Work API listens on (legacy ServiceApiUrl), e.g. http://localhost:8090. Empty: no API.</summary>
    public string ApiUrl { get; set; } = "";

    /// <summary>The value the Client_Id header must have (legacy SecretKeyToRunFurnitureService). Required with an API.</summary>
    public string ClientKey { get; set; } = "";

    /// <summary>Comma list of jobs to run at start instead of the normal schedule (legacy RunActionOnStart).</summary>
    public string RunOnStart { get; set; } = "";

    /// <summary>
    /// Windows service name. Its own name, so the old service stays registered (Manual) next to it for the rollback
    /// (sc stop FurnitureWorker, sc start the old one); use the name given to sc create.
    /// </summary>
    public string ServiceName { get; set; } = "FurnitureWorker";

    /// <summary>Fail at start when the legacy config file (FurnitureWorker.Host.dll.config) is missing or unreadable.</summary>
    public bool RequireLegacyConfig { get; set; } = true;

    /// <summary>The job times by legacy key (AllProcessImportAndExport = "02:00", ...); empty or missing = never.</summary>
    public Dictionary<string, string> Schedule { get; } = new(StringComparer.OrdinalIgnoreCase);
}
