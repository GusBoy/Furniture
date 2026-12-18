using BigCommerceAPI;
using FurnitureWorker.Hosting;
using FurnitureWorker.Infrastructure;

namespace FurnitureWorker.FilterHost;

/// <summary>
/// The filter-only worker: StartFilter alone, the filter routes of the Work API, no boxes. It runs on Linux in Docker
/// (deploy/filter-service), so it is a plain generic host and not a Windows service.
/// </summary>
public static class FilterWorker
{
    public const string ConfigFile = "FurnitureWorker.FilterHost.dll.config";

    public static WorkerHostParts Parts { get; } = new(
        "FurnitureFilterWorker", ConfigFile, services => services.AddWorkerFilterInfrastructure(), ServesBoxes: false,
        WindowsService: false);

    /// <summary>The setting that points the BigCommerce client at a local stub (tools/filter-sandbox).</summary>
    public const string SandboxApiSetting = "Worker:Sandbox:BigCommerceApiBaseUrl";

    /// <summary>
    /// For a local run against stub servers only: sends the BigCommerce REST calls to <see cref="SandboxApiSetting"/>.
    /// BcApi accepts only loopback addresses there, so a store token cannot be sent anywhere else. Empty: the real API.
    /// </summary>
    public static void UseSandboxApi(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (configuration[SandboxApiSetting] is { Length: > 0 } url)
        {
            BcApi.ApiBaseUrl = url;
        }
    }
}
