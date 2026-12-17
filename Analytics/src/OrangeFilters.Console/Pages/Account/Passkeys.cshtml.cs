using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OrangeFilters.ConsoleApp.Accounts;

namespace OrangeFilters.ConsoleApp.Pages.Account;

/// <summary>
/// "Ключи доступа" (task 5.2.1, design decision 28): the signed-in admin's passkeys. Adding or removing one changes how the account
/// signs in, so, like a deletion, it needs a sign-in no older than 10 minutes (<see cref="FreshSignIn"/>); an older one is sent to sign
/// in again and comes back here.
/// </summary>
public sealed class PasskeysModel(SignInManager<IdentityUser> signIn, AuditLog audit, TimeProvider time) : PageModel
{
    public const string Self = "/account/passkeys";

    [BindProperty, StringLength(50)]
    public string? Name { get; set; }

    [BindProperty]
    public string? CredentialJson { get; set; }

    /// <summary>The passkey to remove, its credential ID in base64url.</summary>
    [BindProperty]
    public string? Id { get; set; }

    [FromQuery]
    public string? Done { get; set; }

    /// <summary>"name" when the name is empty or too long, "failed" when the browser's answer did not check out.</summary>
    public string? Error { get; private set; }

    public IReadOnlyList<UserPasskeyInfo> Keys { get; private set; } = [];

    private UserManager<IdentityUser> Users => signIn.UserManager;

    public async Task<IActionResult> OnGetAsync() => await LoadAsync().ConfigureAwait(false) is null ? Challenge() : Page();

    public async Task<IActionResult> OnPostOptionsAsync()
    {
        var user = await LoadAsync().ConfigureAwait(false);
        if (user is null) return Challenge();
        if (!await FreshSignIn.IsFreshAsync(HttpContext, time).ConfigureAwait(false)) return SignInAgain();
        var id = await Users.GetUserIdAsync(user).ConfigureAwait(false);
        var name = user.UserName!;
        return Content(await signIn.MakePasskeyCreationOptionsAsync(new PasskeyUserEntity { Id = id, Name = name, DisplayName = name })
            .ConfigureAwait(false), "application/json");
    }

    public async Task<IActionResult> OnPostAddAsync()
    {
        var user = await LoadAsync().ConfigureAwait(false);
        if (user is null) return Challenge();
        if (!await FreshSignIn.IsFreshAsync(HttpContext, time).ConfigureAwait(false)) return SignInAgain();
        var name = Name?.Trim();
        if (!ModelState.IsValid || string.IsNullOrEmpty(name)) return Refused("name");
        if (string.IsNullOrEmpty(CredentialJson)) return Refused("failed");
        var attestation = await signIn.PerformPasskeyAttestationAsync(CredentialJson).ConfigureAwait(false);
        // the options were made for this account; an answer for another one is not added to it
        if (!attestation.Succeeded || attestation.UserEntity.Id != await Users.GetUserIdAsync(user).ConfigureAwait(false)) return Refused("failed");
        var passkey = attestation.Passkey;
        passkey.Name = name;
        var added = await Users.AddOrUpdatePasskeyAsync(user, passkey).ConfigureAwait(false);
        if (!added.Succeeded) return Refused("failed");
        await audit.WriteAsync(user.UserName!, "passkey_added", new { name }).ConfigureAwait(false);
        return Redirect(Self + "?done=added");
    }

    public async Task<IActionResult> OnPostRemoveAsync()
    {
        var user = await LoadAsync().ConfigureAwait(false);
        if (user is null) return Challenge();
        if (!await FreshSignIn.IsFreshAsync(HttpContext, time).ConfigureAwait(false)) return SignInAgain();
        var id = PasskeyCredential.FromText(Id);
        var key = id is null ? null : Keys.FirstOrDefault(k => k.CredentialId.AsSpan().SequenceEqual(id));
        if (key is null) return NotFound();
        var removed = await Users.RemovePasskeyAsync(user, key.CredentialId).ConfigureAwait(false);
        if (!removed.Succeeded) return Refused("failed");
        await audit.WriteAsync(user.UserName!, "passkey_removed", new { name = key.Name }).ConfigureAwait(false);
        return Redirect(Self + "?done=removed");
    }

    private async Task<IdentityUser?> LoadAsync()
    {
        var user = await Users.GetUserAsync(User).ConfigureAwait(false);
        if (user is not null) Keys = [.. await Users.GetPasskeysAsync(user).ConfigureAwait(false)];
        return user;
    }

    private PageResult Refused(string error)
    {
        Error = error;
        return Page();
    }

    private RedirectResult SignInAgain() => Redirect($"/account/login?ReturnUrl={Uri.EscapeDataString(Self)}&reason=fresh");
}
