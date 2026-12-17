using System.Globalization;

namespace FurnitureWorker.Application.Scheduling;

/// <summary>
/// A job's time setting as the legacy service read it (SSettings): an empty value means the job never runs on a timer,
/// anything else is a TimeSpan whose hours and minutes are the time of day (or, for long-period jobs, whose minutes are
/// the delay). A day part ("1.02:00") is accepted and ignored, as before.
/// </summary>
public readonly record struct JobTime(TimeSpan? Value)
{
    public static JobTime Never { get; }

    public bool IsNever => Value is null;

    /// <summary>Parses a setting value. Empty or blank is <see cref="Never"/>; anything else must be a TimeSpan.</summary>
    /// <exception cref="FormatException">The value is not a TimeSpan (the legacy service crashed on the first read).</exception>
    public static JobTime Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Never;
        }

        try
        {
            return new JobTime(TimeSpan.Parse(text.Trim(), CultureInfo.InvariantCulture));
        }
        catch (OverflowException ex)
        {
            throw new FormatException($"'{text}' is not a valid time.", ex);
        }
    }

    /// <summary>Parses without throwing, for the options validator.</summary>
    public static bool TryParse(string? text, out JobTime time)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            time = Never;
            return true;
        }

        if (TimeSpan.TryParse(text.Trim(), CultureInfo.InvariantCulture, out var value))
        {
            time = new JobTime(value);
            return true;
        }

        time = Never;
        return false;
    }

    public override string ToString() => Value is { } v ? v.ToString(@"hh\:mm", CultureInfo.InvariantCulture) : "never";
}
