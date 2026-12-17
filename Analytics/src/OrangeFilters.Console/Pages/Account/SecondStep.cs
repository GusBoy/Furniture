using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OrangeFilters.ConsoleApp.Accounts;

namespace OrangeFilters.ConsoleApp.Pages.Account;

/// <summary>
/// The second step, after the right password: a code from the authenticator app or a recovery code. Only a browser that passed the
/// password step in the last 5 minutes gets here (Identity's two-factor cookie); any other is sent back to the password.
/// </summary>
public abstract class SecondStepModel(SignInManager<IdentityUser> signIn, AuditLog audit) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public string? Error { get; private set; }

    public string ReturnQuery => ReturnUrl is null ? "" : "?ReturnUrl=" + Uri.EscapeDataString(ReturnUrl);

    public async Task<IActionResult> OnGetAsync() =>
        await signIn.GetTwoFactorAuthenticationUserAsync().ConfigureAwait(false) is null ? Redirect("/account/login" + ReturnQuery) : Page();

    protected async Task<IActionResult> SignInAsync(string method, Func<SignInManager<IdentityUser>, Task<Microsoft.AspNetCore.Identity.SignInResult>> attempt)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        var user = await signIn.GetTwoFactorAuthenticationUserAsync().ConfigureAwait(false);
        if (user is null) return Redirect("/account/login" + ReturnQuery);
        var name = user.UserName!;
        if (!ModelState.IsValid)
        {
            Error = "failed";
            return Page();
        }
        var result = await attempt(signIn).ConfigureAwait(false);
        if (result.Succeeded)
        {
            await audit.WriteAsync(name, "sign_in", new { method }).ConfigureAwait(false);
            return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : "/stores");
        }
        await audit.WriteAsync(name, result.IsLockedOut ? "sign_in_locked" : "sign_in_failed", new { step = method }).ConfigureAwait(false);
        Error = result.IsLockedOut ? "locked" : "failed";
        return Page();
    }
}
