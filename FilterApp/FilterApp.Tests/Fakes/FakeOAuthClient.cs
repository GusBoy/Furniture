using FilterApp.Application.Abstractions;

namespace FilterApp.Tests.Fakes;

public sealed class FakeOAuthClient : IBigCommerceOAuthClient
{
    public const string ClientId = "test-client";

    /// <summary>The grant to return; null makes the exchange fail.</summary>
    public Func<OAuthCallback, OAuthGrant?> Respond { get; set; } =
        callback => new OAuthGrant(ClientId, "token-" + callback.Code, callback.Context, "42", "owner@example.com");

    public List<OAuthCallback> Received { get; } = [];

    public Task<OAuthGrant?> ExchangeCodeAsync(OAuthCallback callback, CancellationToken cancellationToken)
    {
        Received.Add(callback);
        return Task.FromResult(Respond(callback));
    }
}
