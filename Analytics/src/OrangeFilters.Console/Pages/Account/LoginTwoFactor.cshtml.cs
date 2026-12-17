using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OrangeFilters.ConsoleApp.Accounts;

namespace OrangeFilters.ConsoleApp.Pages.Account;

[AllowAnonymous]
public sealed class LoginTwoFactorModel(SignInManager<IdentityUser> signIn, AuditLog audit) : SecondStepModel(signIn, audit)
{
    [BindProperty, Required, RegularExpression(@"^\s*\d{3}\s?\d{3}\s*$")]
    public string Code { get; set; } = "";

    public Task<IActionResult> OnPostAsync() => SignInAsync("totp", s =>
        s.TwoFactorAuthenticatorSignInAsync(Code.Replace(" ", "", StringComparison.Ordinal).Trim(), isPersistent: false, rememberClient: false));
}
