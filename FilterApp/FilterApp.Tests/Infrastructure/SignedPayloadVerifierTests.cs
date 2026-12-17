using FilterApp.Application.Stores;
using FilterApp.Infrastructure.Security;
using FilterApp.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace FilterApp.Tests.Infrastructure;

public sealed class SignedPayloadVerifierTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);
    private readonly ManualTimeProvider clock = new(Now);

    private SignedPayloadVerifier Verifier() => new(
        Microsoft.Extensions.Options.Options.Create(Payloads.Options()), clock, NullLogger<SignedPayloadVerifier>.Instance);

    [Fact]
    public void A_valid_jwt_gives_the_store_and_the_user()
    {
        var session = Verifier().Verify(Payloads.Jwt(Now), null);
        Assert.Equal(new StoreSession(StoreHash.Parse("abc123"), "42", "owner@example.com"), session);
    }

    [Fact]
    public void The_jwt_wins_over_the_legacy_payload()
    {
        var session = Verifier().Verify(Payloads.Jwt(Now, sub: "stores/fromjwt"), Payloads.Legacy(Payloads.LegacyJson()));
        Assert.Equal("fromjwt", session!.Store.Value);
    }

    [Fact]
    public void A_jwt_for_another_app_is_refused() =>
        Assert.Null(Verifier().Verify(Payloads.Jwt(Now, audience: "other-app"), null));

    [Fact]
    public void A_jwt_from_another_issuer_is_refused() =>
        Assert.Null(Verifier().Verify(Payloads.Jwt(Now, issuer: "evil"), null));

    [Fact]
    public void A_jwt_signed_with_another_secret_is_refused() =>
        Assert.Null(Verifier().Verify(Payloads.Jwt(Now, secret: "another-secret-0123456789-0123456789-0123456789"), null));

    [Fact]
    public void An_expired_jwt_is_refused()
    {
        var token = Payloads.Jwt(Now, lifetime: TimeSpan.FromMinutes(5));
        clock.Advance(TimeSpan.FromMinutes(15));
        Assert.Null(Verifier().Verify(token, null));
    }

    [Fact]
    public void A_jwt_with_an_unsafe_store_is_refused() =>
        Assert.Null(Verifier().Verify(Payloads.Jwt(Now, sub: "stores/../x"), null));

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("not.a.jwt", null)]
    public void Nothing_usable_is_refused(string? jwt, string? legacy) => Assert.Null(Verifier().Verify(jwt, legacy));
}
