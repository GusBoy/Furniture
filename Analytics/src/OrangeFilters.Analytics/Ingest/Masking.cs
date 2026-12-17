using System.Text.RegularExpressions;

namespace OrangeFilters.Analytics.Ingest;

/// <summary>
/// The client masks search text before sending it; the ingest masks it again, so an old or forged client cannot store an e-mail
/// address or a long number (design, decision 14). Same rules as src/track/events.js.
/// </summary>
public static partial class Masking
{
    public static string MaskTerm(string text, int max)
    {
        ArgumentNullException.ThrowIfNull(text);
        var masked = Email().Replace(text, "[email]");
        masked = Digits().Replace(masked, m => m.Value.Count(char.IsAsciiDigit) >= 6 ? "[number]" : m.Value);
        masked = Spaces().Replace(masked, " ").Trim();
        return masked.Length > max ? masked[..max] : masked;
    }

    [GeneratedRegex(@"[^\s@]+@[^\s@]+\.[^\s@]+")]
    private static partial Regex Email();

    [GeneratedRegex(@"\d[\d\s-]{4,}\d")]
    private static partial Regex Digits();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
