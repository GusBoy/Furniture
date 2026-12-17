using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace FilterApp.Application.Stores;

/// <summary>
/// The BigCommerce store hash ("abc123"). BigCommerce sends it as "stores/abc123"; both forms are accepted.
/// Only letters and digits are allowed, so the value is safe in a file path, a log line and a SQL parameter.
/// The legacy app only stripped "stores/" and trusted the rest.
/// </summary>
public sealed partial record StoreHash
{
    private const string Prefix = "stores/";

    private StoreHash(string value) => Value = value;

    public string Value { get; }

    public static bool TryParse(string? text, [NotNullWhen(true)] out StoreHash? hash)
    {
        hash = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var candidate = text.Trim();
        if (candidate.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            candidate = candidate[Prefix.Length..];
        }

        if (!Pattern().IsMatch(candidate))
        {
            return false;
        }

        hash = new StoreHash(candidate);
        return true;
    }

    public static StoreHash Parse(string? text) =>
        TryParse(text, out var hash) ? hash : throw new FormatException("Not a BigCommerce store hash.");

    public override string ToString() => Value;

    [GeneratedRegex("^[A-Za-z0-9]{1,32}$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
