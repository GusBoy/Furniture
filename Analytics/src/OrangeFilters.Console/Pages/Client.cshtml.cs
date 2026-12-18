using Microsoft.AspNetCore.Mvc;
using OrangeFilters.Analytics.Reports;
using OrangeFilters.ConsoleApp.Accounts;
using OrangeFilters.ConsoleApp.Clients;

namespace OrangeFilters.ConsoleApp.Pages;

/// <summary>
/// One client's card: stage, health, its whole admin history, and the owner's e-mail read live from the app database. If the app
/// database cannot be read, the card still opens and says "контакт недоступен". Asking for another analytics mode changes what
/// live stores send, so, like a deletion, it needs a sign-in no older than 10 minutes (<see cref="FreshSignIn"/>).
/// </summary>
public sealed partial class ClientModel(ClientQueries clients, IStoreContacts contacts, ClientNotes notes, ModeRequests modes, ClientProfiles profiles,
    TimeProvider time,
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

    public Task<IActionResult> OnPostProfileAsync(string? plan, string? price, string? reason, CancellationToken ct) =>
        ClientProfiles.TryParse(plan, price, reason, out var input)
            ? ChangeAsync(() => profiles.SaveAsync(Id, Actor, input, ct), "Тариф и причина удаления сохранены.", "Клиент не найден.")
            : ChangeAsync(() => Task.FromResult(false), "",
                $"Не сохранено: тариф до {ClientProfiles.MaxPlan} знаков, цена — число от 0, причина до {ClientProfiles.MaxReason} знаков.");

    public async Task<IActionResult> OnPostModeAsync(string? mode, string? sample, CancellationToken ct)
    {
        if (await clients.ClientAsync(Id, time.GetUtcNow(), ct).ConfigureAwait(false) is null) return NotFound();
        if (!await FreshSignIn.IsFreshAsync(HttpContext, time).ConfigureAwait(false))
            return Redirect($"/account/login?ReturnUrl={Uri.EscapeDataString($"/clients/{Id}")}&reason=fresh");
        Message = ModeRequests.TryParseSample(sample, out var rate) && await modes.RequestAsync(Id, Actor, mode, rate, ct).ConfigureAwait(false)
            ? "Запрос режима записан: приложение применит его в течение минуты."
            : "Запрос режима не записан: режим off, counts или full, доля выборки больше 0 и не больше 1.";
        return RedirectToPage(new { id = Id });
    }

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
