using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace OrangeFilters.Analytics.Reports;

/// <summary>
/// A table of a screen, its cells already as the screen shows them. The screen draws it and the CSV export writes it, so the two
/// cannot disagree (design, decision 25). <see cref="Id"/> names the table in the page (data-report) and in the file name.
/// </summary>
public sealed class ReportTable
{
    public ReportTable(string id, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Any(r => r.Count != headers.Count)) throw new ArgumentException("every row needs a cell for every header", nameof(rows));
        Id = id;
        Headers = headers;
        Rows = rows;
    }

    public string Id { get; }

    public IReadOnlyList<string> Headers { get; }

    public IReadOnlyList<IReadOnlyList<string>> Rows { get; }
}

/// <summary>How numbers, shares and times look on every screen.</summary>
public static class Cell
{
    private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

    public static string Number(long n) => n.ToString(CultureInfo.InvariantCulture);

    /// <summary>A share in whole per cent; "—" when there is nothing to divide by.</summary>
    public static string Share(long part, long whole) =>
        whole <= 0 ? "—" : Math.Round(100.0 * part / whole, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture) + "%";

    public static string Day(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>A moment in the store's time zone (or UTC), to the minute.</summary>
    public static string Time(DateTimeOffset? at, TimeZoneInfo? zone = null) =>
        at is not { } t ? "—" : TimeZoneInfo.ConvertTime(t, zone ?? TimeZoneInfo.Utc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public static string Date(DateTimeOffset at) => at.ToString("d MMMM yyyy", Ru);
}

/// <summary>
/// CSV of a screen's table (RFC 4180, CRLF). A cell a spreadsheet would run as a formula gets a leading apostrophe (OWASP, CSV
/// injection): store owners and search terms put text into these tables.
/// </summary>
public static partial class ReportCsv
{
    public static string Write(ReportTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        var sb = new StringBuilder();
        Line(sb, table.Headers);
        foreach (var row in table.Rows) Line(sb, row);
        return sb.ToString();
    }

    /// <summary>The file as it is downloaded: UTF-8 with a BOM, which spreadsheets need to read Cyrillic.</summary>
    public static byte[] ToUtf8(ReportTable table) => [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(Write(table))];

    /// <summary>"filters-shop-com-2027-01-01-2027-01-30.csv": only letters, digits and dashes, whatever the store is called.</summary>
    public static string FileName(string screen, string store, ReportPeriod period)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(store);
        var name = string.Join('-', screen, store, Cell.Day(period.From), Cell.Day(period.To));
        return NotSafe().Replace(name.ToLowerInvariant(), "-").Trim('-') + ".csv";
    }

    private static void Line(StringBuilder sb, IEnumerable<string> cells)
    {
        sb.AppendJoin(',', cells.Select(Escape));
        sb.Append("\r\n");
    }

    private static string Escape(string cell)
    {
        cell ??= "";
        if (cell.Length > 0 && "=+-@\t\r".Contains(cell[0], StringComparison.Ordinal) && !NegativeNumber().IsMatch(cell)) cell = "'" + cell;
        return cell.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? "\"" + cell.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : cell;
    }

    [GeneratedRegex(@"^-\d+([.,]\d+)?$")]
    private static partial Regex NegativeNumber();

    [GeneratedRegex(@"[^a-z0-9]+")]
    private static partial Regex NotSafe();
}
