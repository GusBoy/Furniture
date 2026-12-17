using FilterApp.Application;
using FilterApp.Application.Abstractions;
using FilterApp.Application.Install;
using FilterApp.Application.Settings;
using FilterApp.Application.Uninstall;
using FilterApp.Web.Auth;
using FilterApp.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FilterApp.Web.Controllers;

/// <summary>
/// The BigCommerce app callbacks (auth, load, uninstall) and the settings form. The routes match the legacy
/// FilterAppWeb so the app registration in the BigCommerce developer portal does not change.
/// </summary>
public sealed class HomeController(ISignedPayloadVerifier verifier) : Controller
{
    /// <summary>Where install and load land; the legacy app used the same address.</summary>
    internal const string FormPath = "/home/index/";

    private const string TokenMessageKey = "TokenMessage";

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Index([FromServices] OpenSettings open, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(open);
        if (StoreSessionPrincipal.StoreOf(User) is not { } store)
        {
            return Unauthorized();
        }

        var page = await open.HandleAsync(store, StoreSessionPrincipal.UserOf(User), cancellationToken).ConfigureAwait(false);
        var message = page.Message ?? TempData[TokenMessageKey] as string;
        return page.State switch
        {
            SettingsPageState.NotInstalled => MessagePage(StatusCodes.Status404NotFound, AppMessages.NotInstalled),
            _ => View(new SettingsViewModel(page.Settings, message)),
        };
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Index(SettingsInput input, [FromServices] SaveSettings save, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(save);
        if (StoreSessionPrincipal.StoreOf(User) is not { } store)
        {
            return Unauthorized();
        }

        var result = await save.HandleAsync(store, input.ToForm(), StoreSessionPrincipal.UserOf(User), cancellationToken).ConfigureAwait(false);
        return result switch
        {
            SaveSettingsResult.Saved => LocalRedirect(FormPath),
            SaveSettingsResult.NotInstalled => MessagePage(StatusCodes.Status404NotFound, AppMessages.NotInstalled),
            SaveSettingsResult.NotReady => View(new SettingsViewModel(null, AppMessages.NotReady)),
            SaveSettingsResult.Invalid invalid => View(new SettingsViewModel(invalid.Settings, invalid.Message, invalid.SynonymsError)),
            SaveSettingsResult.Failed failed => View(new SettingsViewModel(failed.Settings, failed.Message)),
            _ => throw new InvalidOperationException("Unknown save result."),
        };
    }

    /// <summary>
    /// The form's beacon when its tab closes with unsaved changes (settings_left_unsaved). The form sends its antiforgery
    /// token with it; the store comes from the session.
    /// </summary>
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> LeftUnsaved([FromServices] ReportLeftUnsaved report, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(report);
        if (StoreSessionPrincipal.StoreOf(User) is not { } store)
        {
            return Unauthorized();
        }

        await report.HandleAsync(store, StoreSessionPrincipal.UserOf(User), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    /// <summary>BigCommerce's install callback: exchange the code, save the store, open the form.</summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Auth(string? code, string? scope, string? context, [FromServices] InstallApp install, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(install);
        if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(context))
        {
            return MessagePage(StatusCodes.Status400BadRequest, AppMessages.InstallFailed);
        }

        var result = await install.HandleAsync(new OAuthCallback(code, scope ?? string.Empty, context), cancellationToken).ConfigureAwait(false);
        switch (result)
        {
            case InstallResult.Installed installed:
                await SignInAsync(installed.Session).ConfigureAwait(false);
                if (installed.Message is not null)
                {
                    TempData[TokenMessageKey] = installed.Message;
                }

                return LocalRedirect(FormPath);
            case InstallResult.Failed failed:
                return MessagePage(StatusCodes.Status502BadGateway, failed.Message);
            default:
                throw new InvalidOperationException("Unknown install result.");
        }
    }

    /// <summary>BigCommerce's load callback, each time the merchant opens the app.</summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Load(
        [FromQuery(Name = "signed_payload_jwt")] string? signedPayloadJwt,
        [FromQuery(Name = "signed_payload")] string? signedPayload)
    {
        if (string.IsNullOrEmpty(signedPayloadJwt) && string.IsNullOrEmpty(signedPayload))
        {
            return MessagePage(StatusCodes.Status400BadRequest, AppMessages.PayloadEmpty);
        }

        if (verifier.Verify(signedPayloadJwt, signedPayload) is not { } session)
        {
            return MessagePage(StatusCodes.Status400BadRequest, AppMessages.PayloadInvalid);
        }

        await SignInAsync(session).ConfigureAwait(false);
        return LocalRedirect(FormPath);
    }

    /// <summary>BigCommerce's uninstall callback: remove the page tags and the store record.</summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Uninstall(
        [FromQuery(Name = "signed_payload_jwt")] string? signedPayloadJwt,
        [FromQuery(Name = "signed_payload")] string? signedPayload,
        [FromServices] UninstallApp uninstall,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(uninstall);
        if (verifier.Verify(signedPayloadJwt, signedPayload) is not { } session)
        {
            return BadRequest(AppMessages.PayloadInvalid);
        }

        await uninstall.HandleAsync(session.Store, cancellationToken).ConfigureAwait(false);
        return Ok();
    }

    [AllowAnonymous]
    [ApiExplorerSettings(IgnoreApi = true)]
    [Route("/home/error")]
    public IActionResult Error() => MessagePage(StatusCodes.Status500InternalServerError, AppMessages.OpenFailed);

    private Task SignInAsync(StoreSession session) =>
        HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, StoreSessionPrincipal.Create(session));

    private ViewResult MessagePage(int status, string message)
    {
        Response.StatusCode = status;
        return View("Message", new MessageViewModel(message));
    }
}
