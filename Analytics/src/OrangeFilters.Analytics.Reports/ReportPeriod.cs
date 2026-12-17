namespace OrangeFilters.Analytics.Reports;

/// <summary>Days of a report, both ends included, in the store's time zone (the rollups are kept per store day).</summary>
public readonly record struct ReportPeriod(DateOnly From, DateOnly To)
{
    public const int MaxDays = 366;

    public int Days => To.DayNumber - From.DayNumber + 1;

    /// <summary>The last <paramref name="days"/> days up to and including <paramref name="today"/>; screens open on 30.</summary>
    public static ReportPeriod Last(int days, DateOnly today) => Create(today.AddDays(1 - days), today);

    /// <summary>A period from a form or an address: refused when backwards or longer than a year.</summary>
    public static ReportPeriod Create(DateOnly from, DateOnly to)
    {
        if (to < from) throw new ArgumentOutOfRangeException(nameof(to), "the period ends before it starts");
        if (to.DayNumber - from.DayNumber + 1 > MaxDays) throw new ArgumentOutOfRangeException(nameof(to), "the period is longer than a year");
        return new ReportPeriod(from, to);
    }
}
