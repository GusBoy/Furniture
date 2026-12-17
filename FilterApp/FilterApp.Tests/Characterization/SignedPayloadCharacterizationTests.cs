using FilterApp.Infrastructure.Security;
using FilterApp.Tests.Fakes;
using FilterAppWeb.Helper;
using Microsoft.Extensions.Logging.Abstractions;

namespace FilterApp.Tests.Characterization;

/// <summary>
/// The legacy signed_payload check (FilterAppWeb CryptoHelper, compiled unchanged) next to the new verifier: for every
/// payload the old code accepted, the new code accepts the same store and user; what it refused, the new code refuses.
/// </summary>
public sealed class SignedPayloadCharacterizationTests
{
    private readonly SignedPayloadVerifier verifier = new(
        Microsoft.Extensions.Options.Options.Create(Payloads.Options()), TimeProvider.System, NullLogger<SignedPayloadVerifier>.Instance);

    public static TheoryData<string> AcceptedJson => new()
    {
        Payloads.LegacyJson(),
        Payloads.LegacyJson(context: "stores/Z9y8", userId: 1, email: "a@b.c"),
        Payloads.LegacyJson(context: "abc123"),
    };

    [Theory]
    [MemberData(nameof(AcceptedJson))]
    public void Accepts_what_the_legacy_code_accepted_with_the_same_store_and_user(string json)
    {
        var payload = Payloads.Legacy(json);

        var legacy = CryptoHelper.VerifySignedRequest(payload, Payloads.Secret);
        var session = verifier.Verify(null, payload);

        Assert.NotNull(legacy);
        Assert.NotNull(session);
        Assert.Equal(legacy.context.Replace("stores/", "", StringComparison.Ordinal), session.Store.Value);
        Assert.Equal(legacy.user.id.ToString(System.Globalization.CultureInfo.InvariantCulture), session.UserId);
        Assert.Equal(legacy.user.email, session.Email);
    }

    [Fact]
    public void Refuses_what_the_legacy_code_refused_a_payload_signed_with_another_secret()
    {
        var payload = Payloads.Legacy(Payloads.LegacyJson(), secret: "another-secret-0123456789-0123456789-0123456789");

        Assert.Null(CryptoHelper.VerifySignedRequest(payload, Payloads.Secret));
        Assert.Null(verifier.Verify(null, payload));
    }

    [Fact]
    public void Refuses_what_the_legacy_code_refused_a_changed_body()
    {
        var good = Payloads.Legacy(Payloads.LegacyJson());
        var signature = good.Split('.')[1];
        var tampered = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(Payloads.LegacyJson(context: "stores/other1"))) + "." + signature;

        Assert.Null(CryptoHelper.VerifySignedRequest(tampered, Payloads.Secret));
        Assert.Null(verifier.Verify(null, tampered));
    }

    [Theory]
    [InlineData("no-dot-at-all")]
    [InlineData("!!!.???")]
    public void Difference_a_malformed_payload_threw_in_the_legacy_code_and_is_refused_now(string payload)
    {
        Assert.ThrowsAny<Exception>(() => CryptoHelper.VerifySignedRequest(payload, Payloads.Secret));
        Assert.Null(verifier.Verify(null, payload));
    }

    [Fact]
    public void Difference_a_store_hash_with_unsafe_characters_was_accepted_and_is_refused_now()
    {
        var payload = Payloads.Legacy(Payloads.LegacyJson(context: "stores/../../x"));

        Assert.NotNull(CryptoHelper.VerifySignedRequest(payload, Payloads.Secret));
        Assert.Null(verifier.Verify(null, payload));
    }
}
