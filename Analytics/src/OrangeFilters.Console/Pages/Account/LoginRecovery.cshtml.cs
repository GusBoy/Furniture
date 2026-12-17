using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OrangeFilters.ConsoleApp.Accounts;

namespace OrangeFilters.ConsoleApp.Pages.Account;

/// <summary>A recovery code instead of the phone; each of the 10 works once.</summary>
[AllowAnonymous]
public sealed class LoginRecoveryModel(SignInManager<IdentityUser> signIn, AuditLog audit) : SecondStepModel(signIn, audit)
{
    [BindProperty, Required, StringLength(32)]
    public string RecoveryCode { get; set; } = "";

    public Task<IActionResult> OnPostAsync() => SignInAsync("recovery_code", s =>
        s.TwoFactorRecoveryCodeSignInAsync(RecoveryCode.Replace(" ", "", StringComparison.Ordinal).Trim()));
}
