using System.Security.Claims;
using FilterApp.Application.Stores;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace FilterApp.Web.Auth;

/// <summary>
/// The merchant's session after BigCommerce vouched for it (install or a signed load). The store comes only from here,
/// never from the form: the legacy app trusted a posted StoreId and a plain cookie.
/// </summary>
internal static class StoreSessionPrincipal
{
    public const string StoreClaim = "bc_store";

    public static ClaimsPrincipal Create(StoreSession session)
    {
        List<Claim> claims =
        [
            new(StoreClaim, session.Store.Value),
            new(ClaimTypes.NameIdentifier, session.UserId),
        ];
        if (!string.IsNullOrEmpty(session.Email))
        {
            claims.Add(new Claim(ClaimTypes.Email, session.Email));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    /// <summary>The BigCommerce user ID of the session, for the admin events; null when missing.</summary>
    public static string? UserOf(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier) is { Length: > 0 } id ? id : null;

    public static StoreHash? StoreOf(ClaimsPrincipal user) =>
        StoreHash.TryParse(user.FindFirstValue(StoreClaim), out var store) ? store : null;
}
