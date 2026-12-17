using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OrangeFilters.ConsoleApp.Accounts;

namespace OrangeFilters.ConsoleApp.Pages.Account;

/// <summary>
/// Sign-in by passkey (task 5.2.1, design decision 28). The sign-in page's script posts here for options, has the browser sign them
/// with a passkey and posts the answer back. Identity checks the signature, the challenge it gave, the console's own address and that
/// the user was verified (Touch ID, Windows Hello, a PIN), so a passkey stands for both the password and the code. The page shows
/// nothing itself: it answers with JSON or sends the browser on.
/// </summary>
[AllowAnonymous]
public sealed class LoginPasskeyModel(SignInManager<IdentityUser> signIn, AuditLog audit) : PageModel
{
    [BindProperty]
    public string? CredentialJson { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public IActionResult OnGet() => Redirect("/account/login" + ReturnQuery);

    /// <summary>Options with no account in them: the browser offers whichever of its passkeys is for the console.</summary>
    public async Task<IActionResult> OnPostOptionsAsync() =>
        Content(await signIn.MakePasskeyRequestOptionsAsync(user: null).ConfigureAwait(false), "application/json");

    public async Task<IActionResult> OnPostAsync()
    {
        var json = CredentialJson ?? "";
        var id = PasskeyCredential.Id(json);
        var user = id is null ? null : await signIn.UserManager.FindByPasskeyIdAsync(id).ConfigureAwait(false);
        var name = user?.UserName ?? AuditLog.UnknownActor;
        var result = id is null ? Microsoft.AspNetCore.Identity.SignInResult.Failed : await signIn.PasskeySignInAsync(json).ConfigureAwait(false);
        if (result.Succeeded)
        {
            await audit.WriteAsync(name, "sign_in", new { method = "passkey" }).ConfigureAwait(false);
            return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : "/stores");
        }
        await audit.WriteAsync(name, result.IsLockedOut ? "sign_in_locked" : "sign_in_failed", new { step = "passkey" }).ConfigureAwait(false);
        var to = "/account/login?reason=" + (result.IsLockedOut ? "locked" : "passkey");
        return Redirect(ReturnUrl is null ? to : to + "&ReturnUrl=" + Uri.EscapeDataString(ReturnUrl));
    }

    private string ReturnQuery => ReturnUrl is null ? "" : "?ReturnUrl=" + Uri.EscapeDataString(ReturnUrl);
}
