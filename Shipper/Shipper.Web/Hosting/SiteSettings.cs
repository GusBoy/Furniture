using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration.Json;

namespace Shipper.Web.Hosting;

/// <summary>The "Site" setting and its appsettings.{Site}.json.</summary>
public static partial class SiteSettings
{
    public const string Key = "Site";

    /// <summary>
    /// Adds appsettings.{Site}.json right after appsettings.json, so the environment file, user secrets, environment
    /// variables and the command line still override it. A missing or unknown site stops the app at start-up.
    /// </summary>
    public static WebApplicationBuilder AddSiteSettings(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var site = builder.Configuration[Key];
        if (string.IsNullOrWhiteSpace(site) || !SiteName().IsMatch(site))
        {
            throw new InvalidOperationException("Set \"Site\" to the site this host serves (furniture or boats).");
        }

        var file = $"appsettings.{site}.json";
        if (!builder.Environment.ContentRootFileProvider.GetFileInfo(file).Exists)
        {
            throw new InvalidOperationException($"No {file} next to the app for site \"{site}\".");
        }

        var sources = ((IConfigurationBuilder)builder.Configuration).Sources;
        var after = sources
            .Select((source, index) => (source, index))
            .LastOrDefault(s => s.source is JsonConfigurationSource { Path: "appsettings.json" });
        var position = after.source is null ? 0 : after.index + 1;

        var siteSource = new JsonConfigurationSource
        {
            Path = file,
            Optional = false,
            ReloadOnChange = false,
            FileProvider = builder.Environment.ContentRootFileProvider,
        };
        sources.Insert(position, siteSource);
        return builder;
    }

    [GeneratedRegex("^[a-z][a-z0-9-]{0,30}$")]
    private static partial Regex SiteName();
}
