using System.Security.Cryptography;
using System.Text;
using FilterApp.Infrastructure.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FilterApp.Tests.Fakes;

/// <summary>Builds the signed payloads BigCommerce sends, in both formats.</summary>
public static class Payloads
{
    public const string ClientId = "test-client-id";

    // A test value, not a real secret.
    public const string Secret = "test-secret-0123456789-0123456789-0123456789-abcdef";

    public static BigCommerceOptions Options() => new()
    {
        ClientId = ClientId,
        ClientSecret = Secret,
        RedirectUri = "https://filterapp.example.com/home/auth",
    };

    public static string LegacyJson(string context = "stores/abc123", int userId = 42, string email = "owner@example.com") =>
        "{\"user\":{\"id\":" + userId + ",\"email\":\"" + email + "\"},\"owner\":{\"id\":7,\"email\":\"boss@example.com\"}," +
        "\"context\":\"" + context + "\",\"store_hash\":\"abc123\",\"timestamp\":1765965600.5}";

    /// <summary>base64(json) "." base64(lowercase hex of HMAC-SHA256(json, secret)).</summary>
    public static string Legacy(string json, string secret = Secret)
    {
        var mac = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(json));
        var hex = Convert.ToHexStringLower(mac);
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(json)) + "." + Convert.ToBase64String(Encoding.UTF8.GetBytes(hex));
    }

    public static string Jwt(
        DateTimeOffset now,
        string sub = "stores/abc123",
        string audience = ClientId,
        string issuer = "bc",
        string secret = Secret,
        TimeSpan? lifetime = null,
        int userId = 42,
        string email = "owner@example.com")
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Audience = audience,
            Issuer = issuer,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = (now + (lifetime ?? TimeSpan.FromMinutes(10))).UtcDateTime,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = sub,
                ["user"] = new Dictionary<string, object> { ["id"] = userId, ["email"] = email, ["locale"] = "en-US" },
                ["owner"] = new Dictionary<string, object> { ["id"] = 7, ["email"] = "boss@example.com" },
                ["url"] = "/",
            },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), SecurityAlgorithms.HmacSha256),
        };
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
