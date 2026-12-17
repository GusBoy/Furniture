using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.Configuration.Memory;
using FurnitureWorker.Infrastructure.Legacy;

namespace FurnitureWorker.Host.Hosting;

/// <summary>Adds the mapped legacy appSettings (LegacyConfigFile.ReadWorkerSettings) to the host's configuration.</summary>
public static class LegacySettingsSource
{
    /// <summary>
    /// Inserts the legacy keys right after the last JSON file source, so appsettings*.json are overridden by the old
    /// config file and the old file by environment variables and the command line. No file: nothing is added.
    /// </summary>
    public static void Insert(IConfigurationBuilder configuration, string legacyConfigPath)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (!File.Exists(legacyConfigPath))
        {
            return;
        }

        var source = new MemoryConfigurationSource { InitialData = LegacyConfigFile.ReadWorkerSettings(legacyConfigPath).ToArray() };
        var lastJson = -1;
        for (var i = 0; i < configuration.Sources.Count; i++)
        {
            if (configuration.Sources[i] is JsonConfigurationSource)
            {
                lastJson = i;
            }
        }

        configuration.Sources.Insert(lastJson + 1, source);
    }
}
