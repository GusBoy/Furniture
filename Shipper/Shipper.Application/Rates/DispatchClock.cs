using System.Globalization;
using Microsoft.Extensions.Options;
using Shipper.Application.Options;

namespace Shipper.Application.Rates;

/// <summary>"Now + DispatchDays" in the configured time zone: the FreightClub pickup date and the quotes' dispatch_date.</summary>
public sealed class DispatchClock(TimeProvider time, IOptions<ShipperOptions> options)
{
    /// <summary>The moment the goods leave, in the shop's zone.</summary>
    public DateTimeOffset DispatchMoment() => throw new NotImplementedException();

    /// <summary>dispatch_date as the legacy code wrote it: yyyy-MM-ddTHH:mm:sszzz.</summary>
    public static string Format(DateTimeOffset moment) => moment.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture);
}
