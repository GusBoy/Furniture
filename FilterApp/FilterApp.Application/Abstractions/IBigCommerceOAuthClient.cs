namespace FilterApp.Application.Abstractions;

/// <summary>The query BigCommerce sends to the auth callback.</summary>
public sealed record OAuthCallback(string Code, string Scope, string Context);

/// <summary>What the token exchange returns. <see cref="ClientId"/> is the app's own id, used for later API calls.</summary>
public sealed record OAuthGrant(string ClientId, string AccessToken, string Context, string UserId, string? UserEmail);

public interface IBigCommerceOAuthClient
{
    /// <summary>Exchanges the code for a store token. Returns null when BigCommerce refuses or cannot be reached (logged).</summary>
    Task<OAuthGrant?> ExchangeCodeAsync(OAuthCallback callback, CancellationToken cancellationToken);
}
