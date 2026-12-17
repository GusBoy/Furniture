using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OrangeFilters.Analytics.Reports;
using OrangeFilters.ConsoleApp.Accounts;
using OrangeFilters.ConsoleApp.Data;

namespace OrangeFilters.ConsoleApp.Pages;

/// <summary>
/// A store's "Данные" page (task 5.3): delete a visitor's events by ID, or everything the store has. Both need a sign-in no older
/// than 10 minutes (<see cref="FreshSignIn"/>); an older one is sent to sign in again and comes back here. Deleting a store's data
/// also needs its address typed in. After a deletion the page is shown again with what went (post, redirect, get).
/// </summary>
public sealed class StoreDataModel(ReportQueries queries, StoreData data, TimeProvider time) : PageModel
{
    [FromRoute]
    public int Id { get; set; }

    [BindProperty]
    public string? VisitorId { get; set; }

    [BindProperty]
    public string? Confirm { get; set; }

    /// <summary>"visitor" or "store" after a deletion, with how many events went.</summary>
    [FromQuery]
    public string? Deleted { get; set; }

    [FromQuery]
    public int? Events { get; set; }

    public StoreRef? Store { get; private set; }

    /// <summary>"visitor" when the ID is not one, "confirm" when the address typed is not the store's.</summary>
    public string? Error { get; private set; }

    public string Self => $"/stores/{Id}/data";

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        Store = await queries.StoreAsync(Id, ct).ConfigureAwait(false);
        return Store is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostVisitorAsync(CancellationToken ct)
    {
        Store = await queries.StoreAsync(Id, ct).ConfigureAwait(false);
        if (Store is null) return NotFound();
        if (!await FreshSignIn.IsFreshAsync(HttpContext, time).ConfigureAwait(false)) return SignInAgain();
        if (!Guid.TryParse(VisitorId?.Trim(), out var visitor))
        {
            Error = "visitor";
            return Page();
        }
        var events = await data.DeleteVisitorAsync(Id, visitor, Actor, ct).ConfigureAwait(false);
        return events is { } n ? Redirect($"{Self}?deleted=visitor&events={n.ToString(CultureInfo.InvariantCulture)}") : NotFound();
    }

    public async Task<IActionResult> OnPostStoreAsync(CancellationToken ct)
    {
        Store = await queries.StoreAsync(Id, ct).ConfigureAwait(false);
        if (Store is null) return NotFound();
        if (!await FreshSignIn.IsFreshAsync(HttpContext, time).ConfigureAwait(false)) return SignInAgain();
        if (!string.Equals(Confirm?.Trim(), Store.Domain, StringComparison.OrdinalIgnoreCase))
        {
            Error = "confirm";
            return Page();
        }
        var deleted = await data.DeleteStoreAsync(Id, Actor, ct).ConfigureAwait(false);
        return deleted is null ? NotFound() : Redirect($"{Self}?deleted=store&events={deleted.Events.ToString(CultureInfo.InvariantCulture)}");
    }

    private string Actor => User.Identity?.Name ?? AuditLog.UnknownActor;

    /// <summary>To the sign-in page, which says why, and back here after it.</summary>
    private RedirectResult SignInAgain() => Redirect($"/account/login?ReturnUrl={Uri.EscapeDataString(Self)}&reason=fresh");
}
