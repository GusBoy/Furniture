using FreightClubApi.Data;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shipper.Application.Freight;
using Shipper.Application.Options;
using Shipper.Infrastructure.Options;

namespace Shipper.Infrastructure.FreightClub;

/// <summary>
/// FreightClub over a typed HttpClient, sending exactly the JSON the legacy FreightClubApiClient sent (same DTOs, same
/// Newtonsoft settings) and reading its answers the same way.
/// </summary>
public sealed partial class FreightClubRateService(
    HttpClient http,
    IOptions<FreightClubOptions> options,
    IOptions<ShipperOptions> shipper,
    ILogger<FreightClubRateService> logger) : IFreightRateService
{
    public Task<FreightRateResult> GetRatesAsync(FreightRateRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}

/// <summary>Our freight request and result ↔ the legacy wire DTOs.</summary>
public static class FreightClubWire
{
    public static GetRateRequest ToWire(FreightRateRequest request, string pickupDateFormat) => throw new NotImplementedException();

    /// <summary>The legacy FreightClubApiClient.Serialize: Newtonsoft, nulls and defaults left out, indented.</summary>
    public static string Serialize(GetRateRequest request) => throw new NotImplementedException();

    /// <summary>A body that starts with "Error Code is FreightClub's refusal; anything else is a GetRateResponse.</summary>
    public static FreightRateResult Read(string body) => throw new NotImplementedException();
}
