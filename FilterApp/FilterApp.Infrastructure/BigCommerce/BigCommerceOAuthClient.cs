using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FilterApp.Application.Abstractions;
using FilterApp.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FilterApp.Infrastructure.BigCommerce;

/// <summary>
/// The OAuth code exchange (POST to login.bigcommerce.com/oauth2/token). No retries: a code can be used once, and a retry
/// after a timeout could fail on an already used code. The response body is never logged (it holds the token).
/// </summary>
public sealed partial class BigCommerceOAuthClient(HttpClient http, IOptions<BigCommerceOptions> options, ILogger<BigCommerceOAuthClient> logger)
    : IBigCommerceOAuthClient
{
    public async Task<OAuthGrant?> ExchangeCodeAsync(OAuthCallback callback, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var o = options.Value;
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = o.ClientId,
            ["client_secret"] = o.ClientSecret,
            ["redirect_uri"] = o.RedirectUri,
            ["grant_type"] = "authorization_code",
            ["code"] = callback.Code,
            ["scope"] = callback.Scope,
            ["context"] = callback.Context,
        });

        try
        {
            using var response = await http.PostAsync(new Uri(o.TokenEndpoint), form, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                LogRefused(logger, (int)response.StatusCode);
                return null;
            }

            var token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken).ConfigureAwait(false);
            if (token?.AccessToken is not { Length: > 0 } accessToken || token.Context is not { Length: > 0 } context || token.User is null)
            {
                LogRefused(logger, (int)response.StatusCode);
                return null;
            }

            return new OAuthGrant(o.ClientId, accessToken, context,
                token.User.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), token.User.Email);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            LogUnreachable(logger, e);
            return null;
        }
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("context")] string? Context,
        [property: JsonPropertyName("user")] TokenUser? User);

    private sealed record TokenUser(
        [property: JsonPropertyName("id")] long Id,
        [property: JsonPropertyName("email")] string? Email);

    [LoggerMessage(Level = LogLevel.Warning, Message = "BigCommerce refused the install code (HTTP {Status})")]
    private static partial void LogRefused(ILogger logger, int status);

    [LoggerMessage(Level = LogLevel.Error, Message = "The BigCommerce token exchange failed")]
    private static partial void LogUnreachable(ILogger logger, Exception exception);
}
