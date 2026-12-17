namespace OrangeFilters.Analytics.Reports;

/// <summary>Where a client is with the app (CRM, task 5.5): computed from the events, never typed in by hand.</summary>
public enum ClientStage
{
    /// <summary>Installed, filters not yet saved and turned on.</summary>
    Installed,

    /// <summary>Saved settings with the filters on, no shopper events yet.</summary>
    Configured,

    /// <summary>Shoppers used the filter in the last <see cref="ClientFacts.LiveWindow"/>.</summary>
    Live,

    /// <summary>Was live, no shopper events for <see cref="ClientFacts.LiveWindow"/> or longer.</summary>
    Quiet,

    Uninstalled,
}

/// <summary>
/// What the events say about one client: its setup (the same facts as "Настройка магазинов"), its mode, the last shopper
/// event, save, save error and token problem, and its shopper events this week and the week before. <see cref="Stage"/> and <see cref="Health"/> are what the CRM shows.
/// </summary>
public sealed record ClientFacts(StoreSetupFacts Setup, string Mode, DateTimeOffset? LastShopperEvent, DateTimeOffset? LastSaved,
    DateTimeOffset? LastAdminAction, DateTimeOffset? LastTokenProblem, DateTimeOffset? LastSaveFailed, long Events7 = 0, long EventsPrev7 = 0)
{
    /// <summary>Shopper events of the last 7 days against the 7 before: "+25%", "−40%", "новые" when the week before had none.</summary>
    public string Trend => EventsPrev7 == 0
        ? (Events7 > 0 ? "новые" : "—")
        : FormatChange(Math.Round(100.0 * (Events7 - EventsPrev7) / EventsPrev7, MidpointRounding.AwayFromZero));

    private static string FormatChange(double percent) =>
        (percent > 0 ? "+" : percent < 0 ? "−" : "") + Math.Abs(percent).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "%";

    public static readonly TimeSpan LiveWindow = TimeSpan.FromDays(7);

    public static readonly TimeSpan SilentAfter = TimeSpan.FromDays(1);

    public static readonly TimeSpan ProblemWindow = TimeSpan.FromDays(7);

    public ClientStage StageAt(DateTimeOffset now) =>
        Setup.UninstalledAt is not null ? ClientStage.Uninstalled
        : LastShopperEvent is { } last ? (now - last < LiveWindow ? ClientStage.Live : ClientStage.Quiet)
        : Setup.FiltersOn == true ? ClientStage.Configured
        : ClientStage.Installed;

    /// <summary>
    /// The health flags, most urgent first: no shopper events for over a day while the mode collects them (only for a store whose
    /// filters are on, counted from its last event or, before the first, from its last save), a token problem or a save error in the
    /// last week, and the setup's stuck reasons. None for an uninstalled client.
    /// </summary>
    public IReadOnlyList<string> Health(DateTimeOffset now)
    {
        var stage = StageAt(now);
        if (stage == ClientStage.Uninstalled) return [];
        var flags = new List<string>();
        if (Mode != "off" && stage != ClientStage.Installed && (LastShopperEvent ?? LastSaved) is { } since && now - since > SilentAfter)
            flags.Add("нет событий больше суток");
        if (LastTokenProblem is { } token && now - token < ProblemWindow) flags.Add("проблема с токеном");
        if (LastSaveFailed is { } failed && now - failed < ProblemWindow) flags.Add("ошибка сохранения");
        flags.AddRange(StuckReasons.Of(Setup, now).Where(r => !flags.Contains(r)));
        return flags;
    }

    public static string StageName(ClientStage stage) => stage switch
    {
        ClientStage.Installed => "установил",
        ClientStage.Configured => "настроил",
        ClientStage.Live => "работает",
        ClientStage.Quiet => "затих",
        ClientStage.Uninstalled => "удалил",
        _ => throw new ArgumentOutOfRangeException(nameof(stage)),
    };
}

/// <summary>
/// The owner's contact as the app database has it (FilterAppSettingsBigCommerce.UserEmail), read live by the console for the card
/// only. It is never stored in the analytics database or written to a CSV (Gus's decision, 2026-12-17). Null e-mail: unknown.
/// </summary>
public sealed record StoreContact(string? Email)
{
    public static readonly StoreContact Unknown = new((string?)null);
}
