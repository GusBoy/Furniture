using System.Configuration;
using Furniture.LegacyConfig;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Admin.Hosting;

/// <summary>
/// Stops the start, with the reason, when the legacy code could not read its config (the prepared copy of the old
/// Web.config) or the copy has no users. Without it the first page would fail on a missing connection string, and every
/// sign-in would fail with no hint why.
/// </summary>
internal sealed partial class LegacyConfigGate(
    IOptions<AdminHostOptions> options, AdminApp app, AdminLegacyConfig legacy,
    ILogger<LegacyConfigGate> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.RequireLegacyConfig)
        {
            return Task.CompletedTask;
        }

        var problems = Problems(legacy.Path, app.LegacySourceName);
        if (problems.Count == 0)
        {
            return Task.CompletedTask;
        }

        var reason = string.Join("; ", problems);
        LogBlocked(legacy.Path, reason);
        throw new InvalidOperationException(
            $"The legacy config file cannot be used: {reason}. Run: dotnet {app.LegacyUi.GetName().Name}.Web.dll --prepare-config <{app.LegacySourceName}>");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    internal static List<string> Problems(string path, string sourceName) => throw new NotImplementedException();

    private static List<string> ProblemsOld(string path, string sourceName, Admin.Auth.ICredentialSource credentials)
    {
        var problems = LegacyConfigDocument.Problems(path, sourceName).ToList();
        if (problems.Count > 0)
        {
            return problems;
        }

        try
        {
            var config = ConfigurationManager.OpenMappedExeConfiguration(
                new ExeConfigurationFileMap { ExeConfigFilename = path }, ConfigurationUserLevel.None);
            if (config.AppSettings.Settings["AshleySql"] is null)
            {
                problems.Add("appSettings has no AshleySql; the legacy code cannot reach the database.");
            }
        }
        catch (ConfigurationErrorsException ex)
        {
            problems.Add($"System.Configuration cannot read {Path.GetFileName(path)}: {ex.BareMessage}");
        }

        try
        {
            if (credentials.Current.Count == 0)
            {
                problems.Add("system.web/authentication/forms/credentials has no user; nobody could sign in.");
            }
        }
        catch (FormatException ex)
        {
            problems.Add("The sign-in users cannot be read: " + ex.Message);
        }

        return problems;
    }

    [LoggerMessage(Level = LogLevel.Critical, Message = "Legacy config {Path} cannot be used: {Reason}")]
    private partial void LogBlocked(string path, string reason);
}

/// <summary>Where the legacy config is in this process.</summary>
public sealed record AdminLegacyConfig(string Path);
