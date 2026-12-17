using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace OrangeFilters.ConsoleApp.Accounts;

/// <summary>Reads what the console needs from a browser's WebAuthn answer before Identity checks it.</summary>
public static class PasskeyCredential
{
    /// <summary>
    /// The credential ID in the answer ("rawId", else "id"), so a failed passkey sign-in can still be written against its account.
    /// Null when the answer is not JSON or has no ID that decodes; Identity then refuses it anyway.
    /// </summary>
    public static byte[]? Id(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
            foreach (var name in (ReadOnlySpan<string>)["rawId", "id"])
            {
                if (doc.RootElement.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String &&
                    value.GetString() is { Length: > 0 and <= 1366 } text)
                {
                    var bytes = WebEncoders.Base64UrlDecode(text);
                    return bytes.Length is > 0 and <= 1023 ? bytes : null;
                }
            }
            return null;
        }
        catch (Exception e) when (e is JsonException or FormatException)
        {
            return null;
        }
    }

    public static string ToText(byte[] id) => WebEncoders.Base64UrlEncode(id);

    public static byte[]? FromText(string? text)
    {
        if (string.IsNullOrEmpty(text) || text.Length > 1366) return null;
        try
        {
            var bytes = WebEncoders.Base64UrlDecode(text);
            return bytes.Length == 0 ? null : bytes;
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
