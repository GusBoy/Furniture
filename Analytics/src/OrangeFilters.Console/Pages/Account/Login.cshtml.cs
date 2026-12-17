using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OrangeFilters.ConsoleApp.Accounts;

namespace OrangeFilters.ConsoleApp.Pages.Account;

/// <summary>
/// The first step: the password (design, decisions 13 and 26). The console never signs in on a password alone: an account without a
/// second factor is refused like a wrong password, though its password is still checked so guesses count towards the lock.
/// </summary>
[AllowAnonymous]
public sealed class LoginModel(SignInManager<IdentityUser> signIn, AuditLog audit) : PageModel
{
    [BindProperty, Required, StringLength(256)]
    public string UserName { get; set; } = "";

    [BindProperty, Required, StringLength(512), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    /// <summary>"fresh" when a deletion sent the browser here because its sign-in was more than 10 minutes old.</summary>
    [FromQuery]
    public string? Reason { get; set; }

    /// <summary>"failed" or "locked"; the page says no more than that, whichever part was wrong.</summary>
    public string? Error { get; private set; }

    public string ReturnQuery => ReturnUrl is null ? "" : "?ReturnUrl=" + Uri.EscapeDataString(ReturnUrl);

    public string Action => "/account/login" + ReturnQuery;

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Refused("failed");
        var users = signIn.UserManager;
        var user = await users.FindByNameAsync(UserName.Trim()).ConfigureAwait(false);
        if (user is null)
        {
            // as long as for a real account, so the answer time does not tell which names exist
            users.PasswordHasher.HashPassword(new IdentityUser(), Password);
            await audit.WriteAsync(AuditLog.UnknownActor, "sign_in_failed").ConfigureAwait(false);
            return Refused("failed");
        }
        var name = user.UserName!;
        if (!await users.GetTwoFactorEnabledAsync(user).ConfigureAwait(false))
        {
            var check = await signIn.CheckPasswordSignInAsync(user, Password, lockoutOnFailure: true).ConfigureAwait(false);
            return await RefuseAsync(name, check.IsLockedOut, reason: "no_second_factor").ConfigureAwait(false);
        }
        var result = await signIn.PasswordSignInAsync(user, Password, isPersistent: false, lockoutOnFailure: true).ConfigureAwait(false);
        if (result.RequiresTwoFactor) return Redirect("/account/login-2fa" + ReturnQuery);
        if (result.Succeeded)
        {
            // only a remembered browser skips the second factor, and the console never remembers one
            await signIn.SignOutAsync().ConfigureAwait(false);
        }
        return await RefuseAsync(name, result.IsLockedOut, reason: "password").ConfigureAwait(false);
    }

    private async Task<IActionResult> RefuseAsync(string name, bool lockedOut, string reason)
    {
        await audit.WriteAsync(name, lockedOut ? "sign_in_locked" : "sign_in_failed", new { step = reason }).ConfigureAwait(false);
        return Refused(lockedOut ? "locked" : "failed");
    }

    private PageResult Refused(string error)
    {
        Error = error;
        Password = "";
        return Page();
    }
}
