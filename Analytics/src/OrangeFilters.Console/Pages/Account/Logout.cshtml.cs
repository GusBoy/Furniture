using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OrangeFilters.ConsoleApp.Accounts;

namespace OrangeFilters.ConsoleApp.Pages.Account;

/// <summary>Sign-out is a form (POST with the anti-forgery token), so a link on another site cannot sign Gus out.</summary>
public sealed class LogoutModel(SignInManager<IdentityUser> signIn, AuditLog audit) : PageModel
{
    public IActionResult OnGet() => Redirect("/stores");

    public async Task<IActionResult> OnPostAsync()
    {
        await audit.WriteAsync(User.Identity?.Name ?? AuditLog.UnknownActor, "sign_out").ConfigureAwait(false);
        await signIn.SignOutAsync().ConfigureAwait(false);
        return Redirect("/account/login");
    }
}
