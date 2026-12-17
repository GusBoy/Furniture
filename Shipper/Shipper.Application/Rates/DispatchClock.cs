using System.Globalization;
using Microsoft.Extensions.Options;
using Shipper.Application.Options;

namespace Shipper.Application.Rates;

/// <summary>"Now + DispatchDays" in the configured time zone: the FreightClub pickup date and the quotes' dispatch_date.</summary>
public sealed class DispatchClock(TimeProvider time, IOptions<ShipperOptions> options)
{
    /// <summary>The moment the goods leave, in the shop's zone.</summary>
    public DateTimeOffset DispatchMoment()
    {
        var settings = options.Value;

        // The legacy code used the server's clock (DateTime.Now); the zone is now a setting, so moving servers changes nothing.
        var zone = string.IsNullOrWhiteSpace(settings.TimeZoneId)
            ? time.LocalTimeZone
            : TimeZoneInfo.FindSystemTimeZoneById(settings.TimeZoneId);
        var now = TimeZoneInfo.ConvertTime(time.GetUtcNow(), zone);
        var dispatch = now.AddDays(settings.DispatchDays);

        // The offset can change across a daylight-saving switch within those days.
        return TimeZoneInfo.ConvertTime(dispatch, zone);
    }

    /// <summary>dispatch_date as the legacy code wrote it: yyyy-MM-ddTHH:mm:sszzz.</summary>
    public static string Format(DateTimeOffset moment) => moment.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture);
}
