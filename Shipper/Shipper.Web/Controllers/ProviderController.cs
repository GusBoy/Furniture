using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Shipper.Application;
using Shipper.Application.Install;
using Shipper.Application.Options;
using Shipper.Application.Products;
using Shipper.Web.Auth;
using Shipper.Web.Models;

namespace Shipper.Web.Controllers;

/// <summary>
/// The BigCommerce app callbacks (auth, load, uninstall) and the app page. The routes match the legacy sites, so the app
/// registrations in the BigCommerce developer portal do not change.
/// </summary>
[Route("provider")]
public sealed class ProviderController(ISignedPayloadVerifier verifier, IOptions<ShipperOptions> options) : Controller
{
    /// <summary>Where load lands; the legacy sites used the same address.</summary>
    internal const string PagePath = "/provider/index/";

    private bool SkuForm => options.Value.Shipment == ShipmentSource.StoreProducts;

    /// <summary>BigCommerce's install callback: exchange the code, save the store, register the carrier.</summary>
    [AllowAnonymous]
    [HttpGet("auth")]
    public async Task<IActionResult> Auth(string? code, string? scope, string? context, [FromServices] InstallShipper install, CancellationToken cancellationToken)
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
                return MessagePage(StatusCodes.Status200OK, AppMessages.Installed);
            case InstallResult.CarrierNotConnected partly:
                // Saved, but the store has no carrier; the legacy sites showed "installed" here and rates never came.
                await SignInAsync(partly.Session).ConfigureAwait(false);
                return MessagePage(StatusCodes.Status502BadGateway, AppMessages.CarrierNotConnected);
            case InstallResult.Refused:
                return MessagePage(StatusCodes.Status502BadGateway, AppMessages.InstallFailed);
            default:
                throw new InvalidOperationException("Unknown install result.");
        }
    }

    /// <summary>BigCommerce's load callback, each time the merchant opens the app.</summary>
    [AllowAnonymous]
    [HttpGet("load")]
    public async Task<IActionResult> Load(
        [FromQuery(Name = "signed_payload_jwt")] string? signedPayloadJwt,
        [FromQuery(Name = "signed_payload")] string? signedPayload)
    {
        if (verifier.Verify(signedPayloadJwt, signedPayload) is not { } session)
        {
            return MessagePage(StatusCodes.Status400BadRequest, AppMessages.InvalidSignedPayload);
        }

        await SignInAsync(session).ConfigureAwait(false);
        return LocalRedirect(PagePath);
    }

    /// <summary>The app page: the install status (furniture) or the SKU form (boats).</summary>
    [Authorize]
    [HttpGet("index")]
    public async Task<IActionResult> Index([FromServices] ImportStoreProducts products, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(products);
        if (StoreSessionPrincipal.StoreOf(User) is not { } store)
        {
            return Unauthorized();
        }

        var email = StoreSessionPrincipal.EmailOf(User);
        if (!SkuForm)
        {
            return View("Status", new StatusViewModel(email));
        }

        var saved = await products.ListAsync(store, cancellationToken).ConfigureAwait(false);
        return View("Skus", new SkusViewModel(email, saved, []));
    }

    /// <summary>Boats: the merchant lists the SKUs that ship on pallets (legacy Load POST).</summary>
    [Authorize]
    [HttpPost("index")]
    public async Task<IActionResult> Index(SkusForm form, [FromServices] ImportStoreProducts import, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(import);
        if (!SkuForm)
        {
            return NotFound();
        }

        if (StoreSessionPrincipal.StoreOf(User) is not { } store)
        {
            return Unauthorized();
        }

        var email = StoreSessionPrincipal.EmailOf(User);
        var result = await import.HandleAsync(store, form.SkusInput, cancellationToken).ConfigureAwait(false);
        return result switch
        {
            ImportResult.Imported imported => View(
                "Skus",
                new SkusViewModel(email, imported.Products, [.. imported.NotFound.Select(sku => $"Product with SKU {sku} not found.")])),
            ImportResult.NoSkus none => View("Skus", new SkusViewModel(email, none.Products, [AppMessages.NoSkus])),
            ImportResult.NotInstalled => MessagePage(StatusCodes.Status404NotFound, AppMessages.NotInstalled),
            _ => throw new InvalidOperationException("Unknown import result."),
        };
    }

    /// <summary>BigCommerce's uninstall callback: forget the store.</summary>
    [AllowAnonymous]
    [HttpGet("uninstall")]
    public async Task<IActionResult> Uninstall(
        [FromQuery(Name = "signed_payload_jwt")] string? signedPayloadJwt,
        [FromQuery(Name = "signed_payload")] string? signedPayload,
        [FromServices] UninstallShipper uninstall,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(uninstall);
        if (verifier.Verify(signedPayloadJwt, signedPayload) is not { } session)
        {
            return BadRequest(AppMessages.InvalidSignedPayload);
        }

        await uninstall.HandleAsync(session, cancellationToken).ConfigureAwait(false);
        return Ok(AppMessages.Uninstalled);
    }

    [AllowAnonymous]
    [ApiExplorerSettings(IgnoreApi = true)]
    [Route("error")]
    [IgnoreAntiforgeryToken]
    public IActionResult Error() => MessagePage(StatusCodes.Status500InternalServerError, "Something went wrong. Please try again.");

    private Task SignInAsync(StoreSession session) =>
        HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, StoreSessionPrincipal.Create(session));

    private ViewResult MessagePage(int status, string message)
    {
        Response.StatusCode = status;
        return View("Message", new MessageViewModel(message));
    }
}
