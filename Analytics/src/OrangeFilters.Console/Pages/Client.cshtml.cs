using Microsoft.AspNetCore.Mvc;
using OrangeFilters.Analytics.Reports;
using OrangeFilters.ConsoleApp.Clients;

namespace OrangeFilters.ConsoleApp.Pages;

/// <summary>
/// One client's card: stage, health, its whole admin history, and the owner's e-mail read live from the app database. If the app
/// database cannot be read, the card still opens and says "контакт недоступен".
/// </summary>
public sealed partial class ClientModel(ClientQueries clients, IStoreContacts contacts, ClientNotes notes, TimeProvider time,
    ILogger<ClientModel> log) : ReportPage
{
    [FromRoute]
    public int Id { get; set; }

    public StoreContact Contact { get; private set; } = StoreContact.Unknown;

    /// <summary>What the last change did, shown once after the redirect.</summary>
    [TempData]
    public string? Message { get; set; }

    public Task<IActionResult> OnPostNoteAsync(string? text, CancellationToken ct) =>
        ChangeAsync(() => notes.AddNoteAsync(Id, Actor, text, ct), "Заметка добавлена.",
            $"Заметка не добавлена: она пустая или длиннее {ClientNotes.MaxNote} знаков.");

    public Task<IActionResult> OnPostTagAsync(string? tag, CancellationToken ct) =>
        ChangeAsync(() => notes.AddTagAsync(Id, Actor, tag, ct), "Метка добавлена.",
            $"Метка не добавлена: она пустая, длиннее {ClientNotes.MaxTag} знаков или уже есть.");

    public Task<IActionResult> OnPostUntagAsync(string? tag, CancellationToken ct) =>
        ChangeAsync(() => notes.RemoveTagAsync(Id, Actor, tag, ct), "Метка снята.", "Такой метки у клиента нет.");

    private string Actor => User.Identity?.Name ?? throw new InvalidOperationException("the console page has no signed-in user");

    private async Task<IActionResult> ChangeAsync(Func<Task<bool>> change, string done, string notDone)
    {
        if (await clients.ClientAsync(Id, time.GetUtcNow(), HttpContext.RequestAborted).ConfigureAwait(false) is null) return NotFound();
        Message = await change().ConfigureAwait(false) ? done : notDone;
        return RedirectToPage(new { id = Id });
    }

    protected override string ExportStore => (Report as ClientCardReport)?.Store.Domain ?? "client";

    protected override async Task<Report?> LoadAsync(CancellationToken ct)
    {
        var card = await clients.ClientAsync(Id, time.GetUtcNow(), ct).ConfigureAwait(false);
        if (card is null) return null;
        try
        {
            Contact = await contacts.ContactAsync(card.StoreHash, ct).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // the contact is a nice-to-have: any failure of the app database leaves the card without it
        catch (Exception e) when (e is not OperationCanceledException)
#pragma warning restore CA1031
        {
            ContactFailed(log, e);
        }
        return card;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The owner's contact could not be read from the app database")]
    private static partial void ContactFailed(ILogger log, Exception e);
}
