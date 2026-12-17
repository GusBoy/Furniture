using System.Text.Json.Nodes;

namespace OrangeFilters.Analytics.Reports;

/// <summary>A store as the screens name it. <see cref="TimeZone"/> is already checked (an unknown zone reads as UTC).</summary>
public sealed record StoreRef(int Id, string Domain, string Mode, string TimeZone)
{
    public TimeZoneInfo Zone => TimeZoneInfo.TryFindSystemTimeZoneById(TimeZone, out var zone) ? zone : TimeZoneInfo.Utc;

    public bool CollectsPaths => Mode == "full";
}

/// <summary>A screen's data: its store (none for the screens over all stores) and the tables it shows and exports.</summary>
public abstract class Report
{
    public abstract IReadOnlyList<ReportTable> Tables { get; }

    /// <summary>The table the CSV export writes; null if the screen has no such table.</summary>
    public ReportTable? Table(string id) => Tables.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.Ordinal));
}

// ---------- Обзор ----------

public sealed record OverviewDay(DateOnly Day, int ListViews, int SessionsWithFilter, int ZeroResultViews, int LeavesWithoutClick,
    int ProductClicks, int Searches, int ZeroResultSearches);

/// <summary>"Обзор": the store's numbers over the period, and by day (spec analytics-console, "Overview screen").</summary>
public sealed class OverviewReport(StoreRef store, ReportPeriod period, IReadOnlyList<OverviewDay> days) : Report
{
    public static readonly IReadOnlyList<string> Headers =
    [
        "Показы списков", "Сессии с фильтром", "Тупики (ноль товаров)", "Доля тупиков", "Уходы без перехода после фильтра",
        "Переходы в товар", "Поиски", "Поиски без результатов",
    ];

    public StoreRef Store { get; } = store;

    public ReportPeriod Period { get; } = period;

    public IReadOnlyList<OverviewDay> Days { get; } = days;

    public OverviewDay Total { get; } = days.Aggregate(new OverviewDay(period.To, 0, 0, 0, 0, 0, 0, 0), (t, d) => new OverviewDay(period.To,
        t.ListViews + d.ListViews, t.SessionsWithFilter + d.SessionsWithFilter, t.ZeroResultViews + d.ZeroResultViews,
        t.LeavesWithoutClick + d.LeavesWithoutClick, t.ProductClicks + d.ProductClicks, t.Searches + d.Searches,
        t.ZeroResultSearches + d.ZeroResultSearches));

    public ReportTable Totals => new("overview-totals", Headers, [Cells(Total)]);

    public ReportTable ByDay => new("overview-days", ["День", .. Headers], [.. Days.Select(d => (IReadOnlyList<string>)[Cell.Day(d.Day), .. Cells(d)])]);

    public override IReadOnlyList<ReportTable> Tables => [Totals, ByDay];

    private static IReadOnlyList<string> Cells(OverviewDay d) =>
    [
        Cell.Number(d.ListViews), Cell.Number(d.SessionsWithFilter), Cell.Number(d.ZeroResultViews), Cell.Share(d.ZeroResultViews, d.ListViews),
        Cell.Number(d.LeavesWithoutClick), Cell.Number(d.ProductClicks), Cell.Number(d.Searches), Cell.Number(d.ZeroResultSearches),
    ];
}

// ---------- Фильтры ----------

public sealed record FacetRow(string Facet, string Value, int Applies, int Removes, int QuickRemoves, int ZeroResults, int ClicksAfter);

public sealed record CategoryRef(int Id, string Name);

/// <summary>"Фильтры": facet values by use, in one category or all, and the store's facets nobody chose (candidates to hide).</summary>
public sealed class FiltersReport(StoreRef store, ReportPeriod period, CategoryRef? category, IReadOnlyList<CategoryRef> categories,
    IReadOnlyList<FacetRow> rows, IReadOnlyList<string> unused) : Report
{
    public StoreRef Store { get; } = store;

    public ReportPeriod Period { get; } = period;

    /// <summary>The category shown; null for all.</summary>
    public CategoryRef? Category { get; } = category;

    /// <summary>The categories with filter use in the period, for the picker.</summary>
    public IReadOnlyList<CategoryRef> Categories { get; } = categories;

    public IReadOnlyList<FacetRow> Rows { get; } = rows;

    public IReadOnlyList<string> Unused { get; } = unused;

    public ReportTable Facets => new("filters",
        ["Фасет", "Значение", "Выборов", "Снятий", "Быстрых снятий", "Тупиков", "Переходов в товар после выбора"],
        [.. Rows.Select(r => (IReadOnlyList<string>)[r.Facet, r.Value, Cell.Number(r.Applies), Cell.Number(r.Removes),
            Cell.Number(r.QuickRemoves), Cell.Number(r.ZeroResults), Cell.Number(r.ClicksAfter)])]);

    public ReportTable UnusedTable => new("filters-unused", ["Фасет"], [.. Unused.Select(f => (IReadOnlyList<string>)[f])]);

    public override IReadOnlyList<ReportTable> Tables => [Facets, UnusedTable];
}

// ---------- Тупики ----------

public sealed record SelectionCount(string Selection, int Count);

/// <summary>"Тупики": selections that showed no products, and selections shoppers left without opening a product.</summary>
public sealed class DeadEndsReport(StoreRef store, ReportPeriod period, IReadOnlyList<SelectionCount> zero, IReadOnlyList<SelectionCount> leaves)
    : Report
{
    public StoreRef Store { get; } = store;

    public ReportPeriod Period { get; } = period;

    public IReadOnlyList<SelectionCount> Zero { get; } = zero;

    public IReadOnlyList<SelectionCount> Leaves { get; } = leaves;

    public ReportTable ZeroTable => new("dead-ends", ["Сочетание фильтров", "Показов с нулём товаров"],
        [.. Zero.Select(z => (IReadOnlyList<string>)[z.Selection, Cell.Number(z.Count)])]);

    public ReportTable LeavesTable => new("dead-end-leaves", ["Сочетание фильтров", "Уходов без перехода"],
        [.. Leaves.Select(z => (IReadOnlyList<string>)[z.Selection, Cell.Number(z.Count)])]);

    public override IReadOnlyList<ReportTable> Tables => [ZeroTable, LeavesTable];
}

// ---------- Поиск ----------

public sealed record SearchRow(string Term, int Searches, int ZeroResults, int Corrected);

/// <summary>"Поиск": search terms with how often they found nothing or were corrected.</summary>
public sealed class SearchReport(StoreRef store, ReportPeriod period, IReadOnlyList<SearchRow> rows) : Report
{
    private static readonly IReadOnlyList<string> Headers = ["Запрос", "Поисков", "Без результатов", "Исправлено"];

    public StoreRef Store { get; } = store;

    public ReportPeriod Period { get; } = period;

    public IReadOnlyList<SearchRow> Rows { get; } = rows;

    public ReportTable Terms => new("search", Headers, [.. Rows.Select(Cells)]);

    public ReportTable ZeroTerms => new("search-zero", Headers,
        [.. Rows.Where(r => r.ZeroResults > 0).OrderByDescending(r => r.ZeroResults).ThenBy(r => r.Term, StringComparer.Ordinal).Select(Cells)]);

    public override IReadOnlyList<ReportTable> Tables => [Terms, ZeroTerms];

    private static IReadOnlyList<string> Cells(SearchRow r) =>
        [r.Term, Cell.Number(r.Searches), Cell.Number(r.ZeroResults), Cell.Number(r.Corrected)];
}

// ---------- Посетители ----------

/// <summary>Which sessions the "Посетители" list shows.</summary>
public enum VisitorFilter
{
    All,
    DeadEnd,
    NoProduct,
}

public sealed record SessionRow(Guid Id, DateTimeOffset Start, short Device, int Events, bool OpenedProduct, bool DeadEnd);

/// <summary>
/// "Посетители": sessions with a visitor ID (kept only in mode full with the shopper's consent). In another mode the screen says that
/// paths are not collected and offers full.
/// </summary>
public sealed class VisitorsReport(StoreRef store, ReportPeriod period, VisitorFilter filter, IReadOnlyList<SessionRow> sessions) : Report
{
    public StoreRef Store { get; } = store;

    public ReportPeriod Period { get; } = period;

    public VisitorFilter Filter { get; } = filter;

    public IReadOnlyList<SessionRow> Sessions { get; } = sessions;

    public ReportTable SessionsTable => new("visitors",
        ["Начало", "Устройство", "Событий", "Переход в товар", "Тупик", "Сессия"],
        [.. Sessions.Select(s => (IReadOnlyList<string>)[Cell.Time(s.Start, Store.Zone), DeviceName(s.Device), Cell.Number(s.Events),
            s.OpenedProduct ? "да" : "нет", s.DeadEnd ? "да" : "нет", s.Id.ToString("D")])]);

    public override IReadOnlyList<ReportTable> Tables => [SessionsTable];

    public static string DeviceName(short device) => device switch { 1 => "телефон", 2 => "планшет", 3 => "компьютер", _ => "—" };
}

public sealed record SessionStep(DateTimeOffset At, string Text);

/// <summary>One visitor session, step by step.</summary>
public sealed class SessionReport(StoreRef store, Guid session, IReadOnlyList<SessionStep> steps) : Report
{
    public StoreRef Store { get; } = store;

    public Guid Session { get; } = session;

    public IReadOnlyList<SessionStep> Steps { get; } = steps;

    public ReportTable StepsTable => new("session", ["Время", "Шаг"],
        [.. Steps.Select(s => (IReadOnlyList<string>)[Cell.Time(s.At, Store.Zone), s.Text])]);

    public override IReadOnlyList<ReportTable> Tables => [StepsTable];
}

// ---------- Настройка магазинов ----------

public sealed record StoreSetupRow(StoreRef Store, StoreSetupFacts Facts, IReadOnlyList<string> Stuck);

/// <summary>"Настройка магазинов" (console only): the funnel and the stores that are stuck.</summary>
public sealed class SetupReport(DateTimeOffset now, IReadOnlyList<StoreSetupRow> stores) : Report
{
    public DateTimeOffset Now { get; } = now;

    public IReadOnlyList<StoreSetupRow> Stores { get; } = stores;

    public ReportTable Funnel
    {
        get
        {
            var installed = Stores.Where(s => s.Facts.UninstalledAt is null).ToList();
            string[] names = ["Установили", "Открыли", "Сохранили", "Включили фильтры"];
            return new ReportTable("setup-funnel", ["Шаг", "Магазинов", "Доля"], [.. Enum.GetValues<SetupStage>().Select(stage =>
            {
                var n = installed.Count(s => s.Facts.Stage >= stage);
                return (IReadOnlyList<string>)[names[(int)stage], Cell.Number(n), Cell.Share(n, installed.Count)];
            })]);
        }
    }

    public ReportTable StuckTable => new("setup-stuck", ["Магазин", "Установлен", "Причины"],
        [.. Stores.Where(s => s.Stuck.Count > 0).Select(s => (IReadOnlyList<string>)[s.Store.Domain, Cell.Time(s.Facts.InstalledAt),
            string.Join("; ", s.Stuck)])]);

    public override IReadOnlyList<ReportTable> Tables => [Funnel, StuckTable];
}

public sealed record AdminEventRow(DateTimeOffset At, string Name, string? User, JsonObject Props);

public sealed record SettingsChange(DateTimeOffset At, string Field, string Before, string After);

/// <summary>One store's admin actions and settings history, newest first.</summary>
public sealed class StoreSetupReport(StoreRef store, IReadOnlyList<AdminEventRow> events, IReadOnlyList<SettingsChange> changes) : Report
{
    public StoreRef Store { get; } = store;

    public IReadOnlyList<AdminEventRow> Events { get; } = events;

    public IReadOnlyList<SettingsChange> Changes { get; } = changes;

    public ReportTable EventsTable => new("setup-events", ["Время", "Действие", "Пользователь", "Подробности"],
        [.. Events.Select(e => (IReadOnlyList<string>)[Cell.Time(e.At, Store.Zone), e.Name, e.User ?? "—",
            e.Props.Count == 0 ? "" : e.Props.ToJsonString()])]);

    public ReportTable ChangesTable => new("setup-history", ["Время", "Поле", "Было", "Стало"],
        [.. Changes.Select(c => (IReadOnlyList<string>)[Cell.Time(c.At, Store.Zone), c.Field, c.Before, c.After])]);

    public override IReadOnlyList<ReportTable> Tables => [EventsTable, ChangesTable];
}

// ---------- Магазины и Состояние ----------

public sealed record StoreStatusRow(StoreRef Store, int EventsLastDay, DateTimeOffset? LastEvent, string? ClientVersion, int ListViews30,
    int ZeroViews30, bool Silent);

/// <summary>The console's table of stores above the overview (spec analytics-console, "Overview screen").</summary>
public sealed class StoresReport(DateTimeOffset now, IReadOnlyList<StoreStatusRow> stores) : Report
{
    public DateTimeOffset Now { get; } = now;

    public IReadOnlyList<StoreStatusRow> Stores { get; } = stores;

    public ReportTable StoresTable => new("stores",
        ["Магазин", "Режим", "Событий за сутки", "Последнее событие", "Версия клиента", "Доля тупиков за 30 дней", "Состояние"],
        [.. Stores.Select(s => (IReadOnlyList<string>)[s.Store.Domain, s.Store.Mode, Cell.Number(s.EventsLastDay),
            Cell.Time(s.LastEvent, s.Store.Zone), s.ClientVersion ?? "—", Cell.Share(s.ZeroViews30, s.ListViews30), s.Silent ? "нет событий" : "ок"])]);

    public override IReadOnlyList<ReportTable> Tables => [StoresTable];
}

public sealed record JobRunRow(string Job, DateTimeOffset Started, DateTimeOffset? Finished, bool? Ok, string? Details);

/// <summary>"Состояние": the last runs of the jobs and the state of the event store.</summary>
public sealed class HealthReport(DateTimeOffset now, IReadOnlyList<JobRunRow> runs, int partitions, long eventsOutsidePartitions,
    long eventsLastHour, int stores) : Report
{
    public DateTimeOffset Now { get; } = now;

    public IReadOnlyList<JobRunRow> Runs { get; } = runs;

    public ReportTable RunsTable => new("health-jobs", ["Задача", "Начало", "Конец", "Итог", "Подробности"],
        [.. Runs.Select(r => (IReadOnlyList<string>)[r.Job, Cell.Time(r.Started), Cell.Time(r.Finished),
            r.Ok switch { true => "ок", false => "ошибка", null => "идёт" }, r.Details ?? ""])]);

    public ReportTable StorageTable => new("health-storage", ["Показатель", "Значение"],
    [
        ["Магазинов", Cell.Number(stores)],
        ["Месячных разделов событий", Cell.Number(partitions)],
        ["Событий вне месячных разделов", Cell.Number(eventsOutsidePartitions)],
        ["Событий за последний час", Cell.Number(eventsLastHour)],
    ]);

    public override IReadOnlyList<ReportTable> Tables => [RunsTable, StorageTable];
}
