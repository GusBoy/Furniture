using System.Security.Claims;
using Admin.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Admin.Hosting.Account;

/// <summary>
/// Sign-in and sign-out of both admin sites, at the old addresses (/Account/Login, /Account/Logout). The users are the
/// legacy Web.config credentials (see <see cref="AdminLogin"/>). The old /Account/Register is gone on purpose: in
/// Furniture5 it signed in anyone who typed a customer number that was not in the database.
/// </summary>
public sealed partial class AccountController(AdminLogin login, TimeProvider time, ILogger<AccountController> logger) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginInput());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginInput model, string? returnUrl)
    {
        ArgumentNullException.ThrowIfNull(model);
        ViewBag.ReturnUrl = returnUrl;
        switch (login.Check(model.Login, model.Pwd))
        {
            case LoginOutcome.SignedIn:
                var name = model.Login!;
                var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, name)], CookieAuthenticationDefaults.AuthenticationScheme);
                var now = time.GetUtcNow();
                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(identity),
                    new AuthenticationProperties { IsPersistent = true, IssuedUtc = now, ExpiresUtc = now + login.SessionLength })
                    .ConfigureAwait(false);
                LogSignedIn(name);
                return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home");

            case LoginOutcome.LockedOut:
                LogLockedOut(model.Login ?? string.Empty);
                ModelState.AddModelError(string.Empty, AdminLogin.LockedOutMessage);
                break;

            default:
                LogFailed(model.Login ?? string.Empty);
                ModelState.AddModelError(string.Empty, AdminLogin.InvalidMessage);
                break;
        }

        model.Pwd = null;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        HttpContext.Session.Clear();
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme).ConfigureAwait(false);
        return RedirectToAction("Login", "Account");
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{User} signed in")]
    private partial void LogSignedIn(string user);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sign-in failed for {User}")]
    private partial void LogFailed(string user);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sign-in refused for {User}: locked out after repeated failures")]
    private partial void LogLockedOut(string user);
}
