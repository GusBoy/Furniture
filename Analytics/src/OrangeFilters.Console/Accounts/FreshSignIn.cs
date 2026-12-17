using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace OrangeFilters.ConsoleApp.Accounts;

/// <summary>
/// "Deleting data needs a sign-in no older than 10 minutes" (design, decision 27). The sign-in cookie carries the time the password
/// and the second factor were last given: it is stamped once, when the console signs a browser in, and a sliding renewal or a
/// refresh of the security stamp keeps it, since both carry the cookie's properties over. Signing in again makes a new one.
/// </summary>
public static class FreshSignIn
{
    public const string Item = "of.signed_in_at";

    public static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(10);

    /// <summary>The application cookie's <c>OnSigningIn</c>.</summary>
    public static Task StampAsync(CookieSigningInContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var time = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>();
        context.Properties.Items.TryAdd(Item, time.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        return Task.CompletedTask;
    }

    /// <summary>Whether the browser's sign-in is fresh enough for a deletion.</summary>
    public static async Task<bool> IsFreshAsync(HttpContext http, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(time);
        var auth = await http.AuthenticateAsync(IdentityConstants.ApplicationScheme).ConfigureAwait(false);
        return auth.Succeeded && IsFresh(auth.Properties?.GetString(Item), time.GetUtcNow());
    }

    /// <summary>A stamp that is missing or unreadable, older than <see cref="MaxAge"/>, or more than a minute ahead of the clock is not fresh.</summary>
    public static bool IsFresh(string? stamp, DateTimeOffset now)
    {
        if (!long.TryParse(stamp, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)) return false;
        if (seconds > DateTimeOffset.MaxValue.ToUnixTimeSeconds()) return false;
        var age = now - DateTimeOffset.FromUnixTimeSeconds(seconds);
        return age >= TimeSpan.FromMinutes(-1) && age <= MaxAge;
    }
}
