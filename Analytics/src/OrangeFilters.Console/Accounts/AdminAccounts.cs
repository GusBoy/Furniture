using Microsoft.AspNetCore.Identity;

namespace OrangeFilters.ConsoleApp.Accounts;

/// <summary>A new administrator: the key for the authenticator app, as text and as the otpauth link a QR code carries.</summary>
public sealed record NewAdmin(string UserName, string AuthenticatorKey, Uri AuthenticatorUri);

/// <summary>Why an account could not be made: a name that is taken, or a password the policy does not take.</summary>
public sealed class AccountException(string message) : Exception(message);

/// <summary>
/// Administrators of the console (design, decisions 13 and 26). There is no sign-up page: the command <c>create-admin</c> makes one.
/// The account gets a password and an authenticator key; the second factor is turned on, and the 10 recovery codes are issued, only
/// once the first code from the phone is right. Until then the account cannot sign in at all.
/// </summary>
public sealed class AdminAccounts(UserManager<IdentityUser> users, RoleManager<IdentityRole> roles)
{
    public const string AdminRole = "admin";
    public const string Issuer = "OrangeFilters Console";
    public const int RecoveryCodeCount = 10;

    public async Task<NewAdmin> CreateAsync(string userName, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        ArgumentNullException.ThrowIfNull(password);
        if (!await roles.RoleExistsAsync(AdminRole).ConfigureAwait(false))
            Check(await roles.CreateAsync(new IdentityRole(AdminRole)).ConfigureAwait(false));
        if (await users.FindByNameAsync(userName).ConfigureAwait(false) is not null)
            throw new AccountException($"Пользователь «{userName}» уже есть.");
        var user = new IdentityUser(userName);
        Check(await users.CreateAsync(user, password).ConfigureAwait(false));
        Check(await users.AddToRoleAsync(user, AdminRole).ConfigureAwait(false));
        Check(await users.ResetAuthenticatorKeyAsync(user).ConfigureAwait(false));
        var key = await users.GetAuthenticatorKeyAsync(user).ConfigureAwait(false) ?? throw new AccountException("Ключ приложения не создан.");
        return new NewAdmin(userName, key, AuthenticatorUri(userName, key));
    }

    /// <summary>The first code from the authenticator app: if it is right, the second factor is on and the recovery codes are
    /// answered (shown once, never again); if not, null and nothing changes.</summary>
    public async Task<IReadOnlyList<string>?> ConfirmTwoFactorAsync(string userName, string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        var user = await users.FindByNameAsync(userName).ConfigureAwait(false) ?? throw new AccountException($"Пользователя «{userName}» нет.");
        var digits = code.Replace(" ", "", StringComparison.Ordinal);
        if (!await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, digits).ConfigureAwait(false))
            return null;
        Check(await users.SetTwoFactorEnabledAsync(user, true).ConfigureAwait(false));
        var codes = await users.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount).ConfigureAwait(false);
        return codes is null ? null : [.. codes];
    }

    /// <summary>The link authenticator apps read from a QR code (Key Uri Format): issuer, account, key, SHA-1, 6 digits, 30 seconds.</summary>
    public static Uri AuthenticatorUri(string userName, string key)
    {
        var issuer = Uri.EscapeDataString(Issuer);
        return new Uri($"otpauth://totp/{issuer}:{Uri.EscapeDataString(userName)}?secret={key}&issuer={issuer}&digits=6&period=30");
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw new AccountException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
