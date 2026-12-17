using System.Buffers.Binary;
using System.Formats.Cbor;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.WebUtilities;

namespace OrangeFilters.Analytics.Specs.Support;

/// <summary>
/// One passkey, as a platform authenticator and the browser make it (WebAuthn Level 3): an ES256 key pair, "none" attestation, the
/// user present and verified. <see cref="Create"/> answers what <c>navigator.credentials.create()</c> gives to <c>JSON.stringify</c>,
/// <see cref="Get"/> what <c>navigator.credentials.get()</c> gives. The browser writes the page's origin into the signed client data:
/// a key used from another page signs that page's origin, and the console must refuse it.
/// </summary>
public sealed class SoftwareAuthenticator : IDisposable
{
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly byte[] _credentialId = RandomNumberGenerator.GetBytes(16);
    private string _rpId = "";
    private string _userHandle = "";
    private uint _signCount;

    public string CredentialId => WebEncoders.Base64UrlEncode(_credentialId);

    /// <summary>Makes the key for the creation options the console sent.</summary>
    public string Create(string creationOptionsJson, string origin)
    {
        var options = JsonNode.Parse(creationOptionsJson)!;
        _rpId = (string)options["rp"]!["id"]!;
        _userHandle = (string)options["user"]!["id"]!;
        var clientData = ClientData("webauthn.create", (string)options["challenge"]!, origin);
        var authData = AuthenticatorData(attested: true);
        var attestation = new CborWriter();
        attestation.WriteStartMap(3);
        attestation.WriteTextString("fmt");
        attestation.WriteTextString("none");
        attestation.WriteTextString("attStmt");
        attestation.WriteStartMap(0);
        attestation.WriteEndMap();
        attestation.WriteTextString("authData");
        attestation.WriteByteString(authData);
        attestation.WriteEndMap();
        return Credential(new JsonObject
        {
            ["clientDataJSON"] = WebEncoders.Base64UrlEncode(clientData),
            ["attestationObject"] = WebEncoders.Base64UrlEncode(attestation.Encode()),
            ["transports"] = new JsonArray("internal"),
        });
    }

    /// <summary>Signs the console's challenge, as the browser does on the page <paramref name="origin"/>.</summary>
    public string Get(string requestOptionsJson, string origin)
    {
        var options = JsonNode.Parse(requestOptionsJson)!;
        var clientData = ClientData("webauthn.get", (string)options["challenge"]!, origin);
        _signCount++;
        var authData = AuthenticatorData(attested: false);
        var signature = _key.SignData([.. authData, .. SHA256.HashData(clientData)], HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
        return Credential(new JsonObject
        {
            ["clientDataJSON"] = WebEncoders.Base64UrlEncode(clientData),
            ["authenticatorData"] = WebEncoders.Base64UrlEncode(authData),
            ["signature"] = WebEncoders.Base64UrlEncode(signature),
            ["userHandle"] = _userHandle,
        });
    }

    private string Credential(JsonObject response) => new JsonObject
    {
        ["id"] = CredentialId,
        ["rawId"] = CredentialId,
        ["type"] = "public-key",
        ["authenticatorAttachment"] = "platform",
        ["response"] = response,
        ["clientExtensionResults"] = new JsonObject(),
    }.ToJsonString();

    private static byte[] ClientData(string type, string challenge, string origin) => Encoding.UTF8.GetBytes(JsonSerializer.Serialize(
        new Dictionary<string, object> { ["type"] = type, ["challenge"] = challenge, ["origin"] = origin, ["crossOrigin"] = false }));

    private byte[] AuthenticatorData(bool attested)
    {
        // rpIdHash, flags (user present, user verified, attested credential data), sign count, then the credential on creation
        var data = new List<byte>(SHA256.HashData(Encoding.UTF8.GetBytes(_rpId)));
        data.Add((byte)(0x01 | 0x04 | (attested ? 0x40 : 0)));
        var count = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(count, _signCount);
        data.AddRange(count);
        if (!attested) return [.. data];
        data.AddRange(new byte[16]); // AAGUID: none
        var length = new byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(length, (ushort)_credentialId.Length);
        data.AddRange(length);
        data.AddRange(_credentialId);
        data.AddRange(CosePublicKey());
        return [.. data];
    }

    private byte[] CosePublicKey()
    {
        var p = _key.ExportParameters(includePrivateParameters: false).Q;
        var cose = new CborWriter(CborConformanceMode.Ctap2Canonical);
        cose.WriteStartMap(5);
        cose.WriteInt32(1); cose.WriteInt32(2);    // kty: EC2
        cose.WriteInt32(3); cose.WriteInt32(-7);   // alg: ES256
        cose.WriteInt32(-1); cose.WriteInt32(1);   // crv: P-256
        cose.WriteInt32(-2); cose.WriteByteString(p.X!);
        cose.WriteInt32(-3); cose.WriteByteString(p.Y!);
        cose.WriteEndMap();
        return cose.Encode();
    }

    public void Dispose() => _key.Dispose();
}
