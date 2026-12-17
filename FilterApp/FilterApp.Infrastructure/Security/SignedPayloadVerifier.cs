using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FilterApp.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FilterApp.Infrastructure.Security;

/// <summary>
/// Verifies BigCommerce's signed payloads with the app's client secret: the current JWT (signed_payload_jwt, HS256,
/// audience = client id, issuer "bc") and the legacy format (signed_payload: base64 JSON "." base64 of the lowercase hex
/// HMAC-SHA256 of that JSON). Anything malformed is a failed verification, never an exception.
/// </summary>
public sealed class SignedPayloadVerifier : ISignedPayloadVerifier
{
    public SignedPayloadVerifier(IOptions<BigCommerceOptions> options, TimeProvider timeProvider, ILogger<SignedPayloadVerifier> logger)
    {
        throw new NotImplementedException();
    }

    public StoreSession? Verify(string? signedPayloadJwt, string? signedPayload) => throw new NotImplementedException();
}
