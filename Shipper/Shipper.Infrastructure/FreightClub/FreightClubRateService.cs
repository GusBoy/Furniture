using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using FreightClubApi.Data;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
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
    public async Task<FreightRateResult> GetRatesAsync(FreightRateRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var settings = options.Value;
        var method = settings.UseGetRates ? "GetRates" : "GetRate";
        var uri = new Uri(
            settings.BaseUrl.TrimEnd('/') + "/Rate/" + method + "?maxTime=" + settings.MaxTimeSeconds.ToString(CultureInfo.InvariantCulture),
            UriKind.Absolute);

        var json = FreightClubWire.Serialize(FreightClubWire.ToWire(request, shipper.Value.Freight.PickupDateFormat));
        using var message = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        message.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue("en"));
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        string body;
        int status;
        try
        {
            using var response = await http.SendAsync(message, cancellationToken).ConfigureAwait(false);
            status = (int)response.StatusCode;
            body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            LogUnreachable(logger, method, ex);
            return new FreightRateResult.Unavailable();
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            LogUnreachable(logger, method, ex);
            return new FreightRateResult.Unavailable();
        }

        var result = FreightClubWire.Read(body);
        switch (result)
        {
            case FreightRateResult.Refused refused:
                LogRefused(logger, method, status, refused.Error);
                break;
            case FreightRateResult.Unavailable:
                LogUnreadable(logger, method, status, body.Length);
                break;
        }

        return result;
    }

    [LoggerMessage(EventId = 4101, Level = LogLevel.Warning, Message = "FreightClub {Method} could not be reached")]
    private static partial void LogUnreachable(ILogger logger, string method, Exception exception);

    [LoggerMessage(EventId = 4102, Level = LogLevel.Information, Message = "FreightClub {Method} refused the request (HTTP {Status}): {Error}")]
    private static partial void LogRefused(ILogger logger, string method, int status, string error);

    [LoggerMessage(EventId = 4103, Level = LogLevel.Warning, Message = "FreightClub {Method} sent an unreadable answer (HTTP {Status}, {Length} chars)")]
    private static partial void LogUnreadable(ILogger logger, string method, int status, int length);
}

/// <summary>Our freight request and result ↔ the legacy wire DTOs.</summary>
public static class FreightClubWire
{
    public static GetRateRequest ToWire(FreightRateRequest request, string pickupDateFormat)
    {
        ArgumentNullException.ThrowIfNull(request);
        return new GetRateRequest
        {
            OrderReferenceID = request.OrderReference,
            PickupDate = request.PickupDate.ToString(pickupDateFormat, CultureInfo.InvariantCulture),
            PickupLocation = new Pickuplocation
            {
                Address1 = request.Pickup.Address1,
                Address2 = request.Pickup.Address2,
                City = request.Pickup.City,
                ZipCode = request.Pickup.ZipCode,
                Country = request.Pickup.Country,
                LocationType = request.Pickup.LocationType,
            },
            DropOffLocation = new Dropofflocation
            {
                Address1 = request.DropOff.Address1,
                Address2 = request.DropOff.Address2,
                City = request.DropOff.City,
                ZipCode = request.DropOff.ZipCode,
                Country = request.DropOff.Country,
                LocationType = request.DropOff.LocationType,
            },
            TotalDeclaredValue = new Totaldeclaredvalue { Value = request.TotalDeclaredValue.Value, Unit = request.TotalDeclaredValue.Unit },
            Accessorials = request.Accessorials?.ToArray(),
            Boxes = request.Boxes?.Select(ToWire).ToArray(),
            Pallets = request.Pallets?.Select(ToWire).ToArray(),
            ServiceLevel = request.ServiceLevel,
        };
    }

    private static Box ToWire(FreightBox box) => new()
    {
        Description = box.Description,
        Sku = box.Sku,
        Quantity = box.Quantity,
        UPCCode = box.UpcCode,
        Category = new Category { ID = box.CategoryId },
        DeclaredValue = new Declaredvalue { Unit = box.DeclaredValue.Unit, Value = box.DeclaredValue.Value },
        Dimension = ToWire(box.Dimension),
        Weight = new Weight { Unit = box.Weight.Unit, Value = box.Weight.Value },
    };

    private static Pallet ToWire(FreightPallet pallet) => new()
    {
        Description = pallet.Description,
        Sku = pallet.Sku,
        Quantity = pallet.Quantity,
        UPCCode = pallet.UpcCode,
        FreightClass = pallet.FreightClass,
        Condition = pallet.Condition,
        CartonCount = pallet.CartonCount,
        DoNotStack = pallet.DoNotStack,
        Categories = [.. pallet.Categories],
        DeclaredValue = new Declaredvalue { Unit = pallet.DeclaredValue.Unit, Value = pallet.DeclaredValue.Value },
        Dimension = ToWire(pallet.Dimension),
        Weight = new Weight { Unit = pallet.Weight.Unit, Value = pallet.Weight.Value },
    };

    private static Dimension ToWire(FreightDimension dimension) => new()
    {
        Unit = dimension.Unit,
        Length = dimension.Length,
        Width = dimension.Width,
        Height = dimension.Height,
    };

    /// <summary>The legacy FreightClubApiClient.Serialize: Newtonsoft, nulls and defaults left out, indented.</summary>
    public static string Serialize(GetRateRequest request)
    {
        var serializer = new JsonSerializer
        {
            NullValueHandling = NullValueHandling.Ignore,
            DefaultValueHandling = DefaultValueHandling.Ignore,
            Formatting = Formatting.Indented,
        };
        serializer.Converters.Add(new IsoDateTimeConverter { DateTimeFormat = "yyyy-MM-ddTHH:mm:ss" });

        var text = new StringBuilder();
        using (var writer = new StringWriter(text, CultureInfo.InvariantCulture))
        using (var json = new JsonTextWriter(writer))
        {
            serializer.Serialize(json, request);
        }

        return text.ToString();
    }

    /// <summary>A body that starts with "Error Code is FreightClub's refusal; anything else is a GetRateResponse.</summary>
    public static FreightRateResult Read(string body)
    {
        ArgumentNullException.ThrowIfNull(body);
        if (body.StartsWith("\"Error Code", StringComparison.Ordinal))
        {
            return new FreightRateResult.Refused(body.Trim('"'));
        }

        GetRateResponse? response;
        try
        {
            response = JsonConvert.DeserializeObject<GetRateResponse>(body);
        }
        catch (JsonException)
        {
            return new FreightRateResult.Unavailable();
        }

        if (response is null)
        {
            return new FreightRateResult.Unavailable();
        }

        if (!string.IsNullOrEmpty(response.Error))
        {
            return new FreightRateResult.Refused(response.Error);
        }

        if (response.CompositeRateQuote is null)
        {
            return new FreightRateResult.Unavailable();
        }

        var quotes = response.CompositeRateQuote.FirstOrDefault()?.Quotes?
            .Where(q => q.NetCharge.HasValue && q.TransitDays.HasValue)
            .Select(q => new FreightQuote(
                q.CarrierScacCode,
                q.CarrierId,
                q.CarrierName,
                q.ServiceLevel,
                q.ServiceLevelDescription,
                q.NetCharge!.Value,
                q.TransitDays!.Value))
            .ToList();

        return new FreightRateResult.Quoted(response.Quote, response.TotalNetCharge?.Unit, quotes);
    }
}
