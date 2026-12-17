using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Shipper.Web.Auth;

/// <summary>
/// The merchant's session after BigCommerce vouched for it (install or a signed load). The store comes only from here,
/// never from the form. The legacy boats site kept it in the ASP.NET session.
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

    public static StoreHash? StoreOf(ClaimsPrincipal user) =>
        StoreHash.TryParse(user.FindFirstValue(StoreClaim), out var store) ? store : null;

    public static string? EmailOf(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Email);
}
