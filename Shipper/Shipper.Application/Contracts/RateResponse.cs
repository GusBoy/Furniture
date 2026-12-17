using System.Text.Json.Serialization;

namespace Shipper.Application.Contracts;

// The rate response BigCommerce expects. Property order and null handling follow the legacy output
// (Newtonsoft with NullValueHandling.Include), so a PV-5 diff of parsed JSON shows no difference.

public sealed class RateResponse
{
    [JsonPropertyName("quote_id")]
    public string? QuoteId { get; init; }

    [JsonPropertyName("messages")]
    public IReadOnlyList<RateMessage> Messages { get; init; } = [];

    /// <summary>Null when FreightClub returned no quote set (the legacy code left it null too).</summary>
    [JsonPropertyName("carrier_quotes")]
    public IReadOnlyList<CarrierQuotes>? CarrierQuotes { get; init; }
}

public sealed record RateMessage(
    [property: JsonPropertyName("text")] string Text,
    [property: JsonPropertyName("type")] string Type)
{
    public static RateMessage Info(string text) => new(text, "INFO");

    public static RateMessage Error(string text) => new(text, "ERROR");
}

public sealed class CarrierQuotes
{
    [JsonPropertyName("carrier_info")]
    public required CarrierInfo CarrierInfo { get; init; }

    [JsonPropertyName("quotes")]
    public IReadOnlyList<RateQuote> Quotes { get; init; } = [];
}

public sealed record CarrierInfo(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("display_name")] string DisplayName);

public sealed class RateQuote
{
    [JsonPropertyName("code")]
    public string? Code { get; init; }

    [JsonPropertyName("rate_id")]
    public string? RateId { get; init; }

    [JsonPropertyName("display_name")]
    public string? DisplayName { get; init; }

    [JsonPropertyName("cost")]
    public required RateCost Cost { get; init; }

    [JsonPropertyName("transit_time")]
    public required TransitTime TransitTime { get; init; }

    [JsonPropertyName("dispatch_date")]
    public string? DispatchDate { get; init; }

    /// <summary>FreightClub's service level; used to order the quotes, never sent to BigCommerce.</summary>
    [JsonIgnore]
    public string? ServiceLevel { get; init; }
}

/// <summary>The amount stays float, as in the legacy code, so markups and rounding give the same numbers.</summary>
public sealed record RateCost(
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("amount")] float Amount);

public sealed record TransitTime(
    [property: JsonPropertyName("units")] string Units,
    [property: JsonPropertyName("duration")] int Duration)
{
    public static TransitTime BusinessDays(int days) => new("BUSINESS_DAYS", days);
}
