using FilterApp.Application.Stores;

namespace FilterApp.Application.Abstractions;

/// <summary>Verifies the signed payload BigCommerce sends to the load and uninstall callbacks.</summary>
public interface ISignedPayloadVerifier
{
    /// <summary>
    /// The session the payload proves, or null when it is missing, malformed or not signed with the app's secret.
    /// <paramref name="signedPayloadJwt"/> (current BigCommerce format) wins over the legacy <paramref name="signedPayload"/>.
    /// </summary>
    StoreSession? Verify(string? signedPayloadJwt, string? signedPayload);
}
