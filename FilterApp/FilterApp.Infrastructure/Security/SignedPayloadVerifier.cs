using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FilterApp.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FilterApp.Infrastructure.Security;

/// <summary>
/// Verifies BigCommerce's signed payloads with the app's client secret: the current JWT (signed_payload_jwt, HS256,
/// audience = client id, issuer "bc") and the legacy format (signed_payload: base64 JSON "." base64 of the lowercase hex
/// HMAC-SHA256 of that JSON). Anything malformed is a failed verification, never an exception.
/// </summary>
public sealed partial class SignedPayloadVerifier : ISignedPayloadVerifier
{
    private const string Issuer = "bc";

    private readonly BigCommerceOptions options;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<SignedPayloadVerifier> logger;
    private readonly JsonWebTokenHandler handler = new() { MapInboundClaims = false };

    public SignedPayloadVerifier(IOptions<BigCommerceOptions> options, TimeProvider timeProvider, ILogger<SignedPayloadVerifier> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        this.options = options.Value;
        this.timeProvider = timeProvider;
        this.logger = logger;
    }

    public StoreSession? Verify(string? signedPayloadJwt, string? signedPayload)
    {
        if (!string.IsNullOrWhiteSpace(signedPayloadJwt))
        {
            return VerifyJwt(signedPayloadJwt);
        }

        if (!string.IsNullOrWhiteSpace(signedPayload))
        {
            return VerifyLegacy(signedPayload);
        }

        return null;
    }

    private StoreSession? VerifyJwt(string token)
    {
        var parameters = new TokenValidationParameters
        {
            ValidIssuer = Issuer,
            ValidAudience = options.ClientId,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.ClientSecret)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromMinutes(1),
            LifetimeValidator = (notBefore, expires, _, p) =>
            {
                var now = timeProvider.GetUtcNow().UtcDateTime;
                return (notBefore is null || notBefore.Value - p.ClockSkew <= now) && expires is not null && now < expires.Value + p.ClockSkew;
            },
        };

        // ValidateToken (sync) is obsolete in favour of ValidateTokenAsync; the check is CPU-only, so blocking is harmless.
        var result = handler.ValidateTokenAsync(token, parameters).GetAwaiter().GetResult();
        if (!result.IsValid || result.SecurityToken is not JsonWebToken jwt)
        {
            LogRefused(logger, "jwt", result.Exception?.GetType().Name ?? "invalid");
            return null;
        }

        if (!jwt.TryGetPayloadValue<string>("sub", out var subject) || !StoreHash.TryParse(subject, out var store))
        {
            LogRefused(logger, "jwt", "subject");
            return null;
        }

        return jwt.TryGetPayloadValue<JsonElement>("user", out var user)
            ? Session(store, user)
            : Refused("jwt", "user");
    }

    private StoreSession? VerifyLegacy(string payload)
    {
        var parts = payload.Split('.');
        if (parts.Length != 2)
        {
            return Refused("legacy", "format");
        }

        byte[] json;
        byte[] signature;
        try
        {
            json = Convert.FromBase64String(parts[0]);
            signature = Convert.FromBase64String(parts[1]);
        }
        catch (FormatException)
        {
            return Refused("legacy", "base64");
        }

        var expected = Encoding.UTF8.GetBytes(
            Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(options.ClientSecret), json)));
        if (!CryptographicOperations.FixedTimeEquals(expected, signature))
        {
            return Refused("legacy", "signature");
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (!root.TryGetProperty("context", out var context) || !StoreHash.TryParse(context.GetString(), out var store))
            {
                return Refused("legacy", "context");
            }

            return root.TryGetProperty("user", out var user) ? Session(store, user) : Refused("legacy", "user");
        }
        catch (JsonException)
        {
            return Refused("legacy", "json");
        }
    }

    private StoreSession? Session(StoreHash store, JsonElement user)
    {
        if (user.ValueKind != JsonValueKind.Object || !user.TryGetProperty("id", out var id))
        {
            return Refused("payload", "user");
        }

        var userId = id.ValueKind == JsonValueKind.Number
            ? id.GetInt64().ToString(CultureInfo.InvariantCulture)
            : id.GetString();
        if (string.IsNullOrEmpty(userId))
        {
            return Refused("payload", "user id");
        }

        var email = user.TryGetProperty("email", out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() : null;
        return new StoreSession(store, userId, email);
    }

    private StoreSession? Refused(string format, string reason)
    {
        LogRefused(logger, format, reason);
        return null;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Signed payload ({Format}) refused: {Reason}")]
    private static partial void LogRefused(ILogger logger, string format, string reason);
}
