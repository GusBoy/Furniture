namespace OrangeFilters.Analytics.Reports;

/// <summary>
/// The colour of a status cell (design, decision 35): screens draw it as a badge, the CSV keeps the plain text. Only the CRM's status
/// columns have a tone; every other cell has none.
/// </summary>
public static class CellTone
{
    public const string Good = "good";
    public const string Info = "info";
    public const string Warn = "warn";
    public const string Bad = "bad";
    public const string Muted = "muted";

    public static string? Of(string header, string cell)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(cell);
        return header switch
        {
            "Этап" => cell switch
            {
                "работает" => Good,
                "настроил" => Info,
                "установил" or "затих" => Warn,
                "удалил" => Muted,
                _ => null,
            },
            "Здоровье" => cell is "ок" or "" or "—" ? Good : Bad,
            "Риск ухода" => cell == "нет" ? Good : Bad,
            "Тренд" or "Тренд к прошлой неделе" => cell.StartsWith('+') || cell == "новые" ? Good : cell.StartsWith('−') || cell.StartsWith('-') ? Bad : Muted,
            _ => null,
        };
    }
}
