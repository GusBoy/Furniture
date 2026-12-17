using System.Text.RegularExpressions;

namespace OrangeFilters.Analytics.Ingest;

public enum Device : short { Mobile = 1, Tablet = 2, Desktop = 3 }

/// <summary>
/// What the ingest takes from the User-Agent: whether it is a bot, and the device class. The string itself is never stored
/// (design, decision 3). The bot list follows the common patterns of the isbot package; it does not need to be complete.
/// </summary>
public static partial class UserAgents
{
    public static bool IsBot(string? userAgent) => string.IsNullOrWhiteSpace(userAgent) || Bot().IsMatch(userAgent);

    public static Device DeviceOf(string? userAgent)
    {
        if (string.IsNullOrEmpty(userAgent)) return Device.Desktop;
        if (TabletPattern().IsMatch(userAgent)) return Device.Tablet;
        if (userAgent.Contains("Android", StringComparison.OrdinalIgnoreCase) && !userAgent.Contains("Mobile", StringComparison.OrdinalIgnoreCase))
            return Device.Tablet;
        return MobilePattern().IsMatch(userAgent) ? Device.Mobile : Device.Desktop;
    }

    [GeneratedRegex(@"bot\b|bot/|crawl|spider|slurp|scrap|headless|lighthouse|pagespeed|preview|monitor|uptime|pingdom|phantom|selenium|puppeteer|playwright|python-|curl/|wget|okhttp|java/|go-http|libwww|httpclient|axios|node-fetch|facebookexternalhit|embedly|bingpreview|ahrefs|semrush|mj12|dotbot|petalbot|yandex|baidu|bytespider|gptbot|claudebot|ccbot|amazonbot|applebot",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Bot();

    [GeneratedRegex(@"iPad|Tablet|PlayBook|Silk|Kindle", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TabletPattern();

    [GeneratedRegex(@"Mobi|iPhone|iPod|Android|Windows Phone", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MobilePattern();
}
