using FilterApp.Web.Analytics;
using OrangeFilters.Analytics.Reports;

namespace FilterApp.Tests.Fakes;

/// <summary>The owner tab's analytics source (task 5.4) in memory: records what the tab asked for and answers a fixed page.</summary>
public sealed class FakeOwnerAnalytics : IOwnerAnalytics
{
    public static readonly ReportPeriod Period = new(new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 30));

    public bool IsConnected { get; set; } = true;

    /// <summary>The page to answer; null reads as "the analytics has no such store".</summary>
    public Func<string, OwnerPage?> Answer { get; set; } = screen => new OwnerPage(Overview(), Period);

    public Exception? Failure { get; set; }

    public List<(StoreHash Store, string Screen, DateOnly? From, DateOnly? To, int? Category)> Asked { get; } = [];

    public Task<OwnerPage?> PageAsync(StoreHash store, string screen, DateOnly? fromDay, DateOnly? toDay, int? category, CancellationToken ct)
    {
        Asked.Add((store, screen, fromDay, toDay, category));
        if (Failure is not null) throw Failure;
        if (fromDay is { } f && toDay is { } t && t < f) throw new ArgumentOutOfRangeException(nameof(toDay));
        return Task.FromResult(Answer(screen));
    }

    public static OverviewReport Overview() =>
        new(new StoreRef(1, "https://abc123.example.com", "counts", "UTC"), Period, [new OverviewDay(Period.From, 12, 5, 2, 1, 3, 4, 1)]);
}
