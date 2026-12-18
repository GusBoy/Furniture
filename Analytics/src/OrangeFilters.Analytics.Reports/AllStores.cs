using System.Globalization;

namespace OrangeFilters.Analytics.Reports;

/// <summary>What only Gus knows of a client, typed in the console (task 5.7) until billing data and an uninstall survey exist.</summary>
public sealed record ClientProfile(string? Plan, decimal? MonthlyPrice, string? UninstallReason, string UpdatedBy, DateTimeOffset UpdatedAt)
{
    public string PriceText => MonthlyPrice is { } p ? p.ToString("0.##", CultureInfo.InvariantCulture) : "—";
}

/// <summary>The store's catalog as the feed generator last counted it.</summary>
public sealed record CatalogSize(int Products, int Categories, DateTimeOffset ReportedAt);

/// <summary>One category of the store's catalog with its visible products.</summary>
public sealed record CategorySize(int Id, string Name, int Products);

/// <summary>
/// One client on its way through the funnel: installed, first shopper on the filter, live, uninstalled; with the owner's last visit
/// to the admin, what Gus typed about the client and the catalog size.
/// </summary>
public sealed record FunnelRow(ClientRow Client, DateOnly? FirstShopperDay, DateTimeOffset? LastOwnerVisit, ClientProfile? Profile, CatalogSize? Catalog)
{
    /// <summary>An owner who has not opened the app for this long may be about to leave.</summary>
    public static readonly TimeSpan OwnerAway = TimeSpan.FromDays(30);

    /// <summary>An installed store that has not turned the filter on in this time is stuck.</summary>
    public static readonly TimeSpan SetupWindow = TimeSpan.FromDays(7);

    /// <summary>Days from the installation (UTC day) to the first day with shoppers on the filter; never below 0.</summary>
    public int? DaysToFirstShopper => FirstShopperDay is { } first
        ? Math.Max(0, first.DayNumber - DateOnly.FromDateTime(Client.Facts.Setup.InstalledAt.UtcDateTime).DayNumber)
        : null;

    /// <summary>Why the client may leave; empty when nothing says so, and for a client that already left.</summary>
    public IReadOnlyList<string> Risk(DateTimeOffset now)
    {
        if (Client.Stage == ClientStage.Uninstalled) return [];
        var reasons = new List<string>();
        var visit = LastOwnerVisit ?? Client.Facts.Setup.InstalledAt;
        if (now - visit >= OwnerAway) reasons.Add($"{(int)(now - visit).TotalDays} дн. без входа владельца");
        if (Client.Stage == ClientStage.Quiet) reasons.Add("покупатели перестали пользоваться фильтром");
        if (Client.Stage == ClientStage.Installed && now - Client.Facts.Setup.InstalledAt >= SetupWindow) reasons.Add("не настроил фильтр за неделю");
        return reasons;
    }

    public string RiskText(DateTimeOffset now) => Risk(now) is { Count: > 0 } r ? string.Join("; ", r) : "нет";
}

/// <summary>All stores together on one day.</summary>
public sealed record DayTotal(DateOnly Day, long ListViews, long ProductClicks, long Searches);

public sealed record AllStoreRow(StoreRef Store, long ListViews, long SessionsWithFilter, long ProductClicks, long Searches,
    long ZeroResultSearches, long ZeroResultViews);

/// <summary>A filter by its name across stores (names are compared without case and outer spaces).</summary>
public sealed record AllFacetRow(string Facet, long Applies, int Stores, long ZeroResults);

public sealed record AllTermRow(string Term, long ZeroResultSearches, int Stores);

public sealed record AllDeadEndRow(string Domain, string Selection, long Views);

/// <summary>
/// The CRM summary over all stores (task 5.7; Gus, 2026-12-17: "сводка по всем магазинам"): the funnel of every client with its
/// risk of leaving, plan and catalog size, then for the period the totals, activity per store, the filters used most, searches that
/// found nothing and the selections that showed no products. The period part is read from the nightly daily_* tables, by UTC day,
/// like the CSV export; a store's own screens stay the place for its details.
/// </summary>
public sealed class AllStoresReport(ReportPeriod period, DateTimeOffset now, IReadOnlyList<FunnelRow> funnel, IReadOnlyList<AllStoreRow> stores,
    IReadOnlyList<AllFacetRow> facets, IReadOnlyList<AllTermRow> zeroTerms, IReadOnlyList<AllDeadEndRow> deadEnds,
    IReadOnlyList<DayTotal>? byDay = null) : Report
{
    public const int Top = 20;

    public ReportPeriod Period { get; } = period;

    public DateTimeOffset Now { get; } = now;

    /// <summary>Every client, whatever the period: the funnel is their whole way so far.</summary>
    public IReadOnlyList<FunnelRow> Funnel { get; } = funnel;

    /// <summary>Stores with any activity in the period, the busiest first.</summary>
    public IReadOnlyList<AllStoreRow> Stores { get; } = stores;

    public IReadOnlyList<AllFacetRow> Facets { get; } = facets;

    public IReadOnlyList<AllTermRow> ZeroTerms { get; } = zeroTerms;

    public IReadOnlyList<AllDeadEndRow> DeadEnds { get; } = deadEnds;

    /// <summary>Every day of the period, all stores together; days without activity are 0.</summary>
    public IReadOnlyList<DayTotal> ByDay { get; } = Fill(period, byDay ?? []);

    private static List<DayTotal> Fill(ReportPeriod period, IReadOnlyList<DayTotal> days)
    {
        var known = days.ToDictionary(d => d.Day);
        return [.. Enumerable.Range(0, period.Days).Select(i => period.From.AddDays(i))
            .Select(d => known.TryGetValue(d, out var t) ? t : new DayTotal(d, 0, 0, 0))];
    }

    /// <summary>The funnel's steps as the chart draws them: each with its share of all installations.</summary>
    public IReadOnlyList<(string Step, int Count, string Share)> FunnelSteps
    {
        get
        {
            var total = Funnel.Count;
            (string, int, string) Step(string name, int count) => (name, count, Cell.Share(count, total));
            return
            [
                Step("Установили", total),
                Step("Дошли до первого клика", Funnel.Count(f => f.FirstShopperDay is not null)),
                Step("Работают сейчас", Funnel.Count(f => f.Client.Stage == ClientStage.Live)),
                Step("Удалили", Funnel.Count(f => f.Client.Stage == ClientStage.Uninstalled)),
                Step("Под риском ухода", Funnel.Count(f => f.Risk(Now).Count > 0)),
            ];
        }
    }

    public ReportTable Totals
    {
        get
        {
            long Sum(Func<AllStoreRow, long> f) => Stores.Sum(f);
            return new("all-totals", ["Показатель", "Значение"],
            [
                ["Магазинов с активностью", Cell.Number(Stores.Count)],
                ["Показов списка", Cell.Number(Sum(s => s.ListViews))],
                ["Сессий с фильтром", Cell.Number(Sum(s => s.SessionsWithFilter))],
                ["Кликов по товарам", Cell.Number(Sum(s => s.ProductClicks))],
                ["Показов без товаров", Cell.Number(Sum(s => s.ZeroResultViews))],
                ["Поисков", Cell.Number(Sum(s => s.Searches))],
                ["Поисков без результата", Cell.Share(Sum(s => s.ZeroResultSearches), Sum(s => s.Searches))],
            ]);
        }
    }

    public ReportTable FunnelTable => new("all-funnel", ["Этап", "Магазинов"],
        [.. FunnelSteps.Select(s => (IReadOnlyList<string>)[s.Step, Cell.Number(s.Count)])]);

    public ReportTable ClientsTable => new("all-clients",
        ["Магазин", "Этап", "Установлен", "Первый день с покупателями", "Дней до первого клика", "Последний вход владельца", "Риск ухода",
            "Тариф", "В месяц", "Причина удаления", "Товаров", "Категорий"],
        [.. Funnel.Select(f => (IReadOnlyList<string>)[f.Client.Store.Domain, f.Client.StageName,
            Cell.Time(f.Client.Facts.Setup.InstalledAt, f.Client.Store.Zone),
            f.FirstShopperDay is { } d ? Cell.Day(d) : "—", f.DaysToFirstShopper is { } n ? Cell.Number(n) : "—",
            Cell.Time(f.LastOwnerVisit, f.Client.Store.Zone), f.RiskText(Now),
            f.Profile?.Plan ?? "—", f.Profile?.PriceText ?? "—", f.Profile?.UninstallReason ?? "—",
            f.Catalog is { } c ? Cell.Number(c.Products) : "—", f.Catalog is { } k ? Cell.Number(k.Categories) : "—"])]);

    public ReportTable StoresTable => new("all-stores",
        ["Магазин", "Показов списка", "Сессий с фильтром", "Кликов по товарам", "Показов без товаров", "Поисков", "Без результата"],
        [.. Stores.Select(s => (IReadOnlyList<string>)[s.Store.Domain, Cell.Number(s.ListViews), Cell.Number(s.SessionsWithFilter),
            Cell.Number(s.ProductClicks), Cell.Number(s.ZeroResultViews), Cell.Number(s.Searches), Cell.Share(s.ZeroResultSearches, s.Searches)])]);

    public ReportTable FacetsTable => new("all-facets", ["Фильтр", "Применений", "Магазинов", "Без товаров после выбора"],
        [.. Facets.Select(f => (IReadOnlyList<string>)[f.Facet, Cell.Number(f.Applies), Cell.Number(f.Stores), Cell.Number(f.ZeroResults)])]);

    public ReportTable ZeroTermsTable => new("all-zero-search", ["Запрос", "Поисков без результата", "Магазинов"],
        [.. ZeroTerms.Select(t => (IReadOnlyList<string>)[t.Term, Cell.Number(t.ZeroResultSearches), Cell.Number(t.Stores)])]);

    public ReportTable DeadEndsTable => new("all-dead-ends", ["Магазин", "Выбор", "Показов без товаров"],
        [.. DeadEnds.Select(d => (IReadOnlyList<string>)[d.Domain, d.Selection, Cell.Number(d.Views)])]);

    public override IReadOnlyList<ReportTable> Tables => [Totals, FunnelTable, ClientsTable, StoresTable, FacetsTable, ZeroTermsTable, DeadEndsTable];
}
