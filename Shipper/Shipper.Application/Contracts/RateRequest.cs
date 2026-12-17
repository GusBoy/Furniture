using System.Text.Json.Serialization;

namespace Shipper.Application.Contracts;

// BigCommerce's Shipping Provider API: the rate request BigCommerce posts to /provider/rate.
// Numbers may come as JSON numbers or as strings ("26.0000"), so every class reads numbers from strings too.
// Only the fields the quote uses are modelled; the rest is ignored.

[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
public sealed class RateRequest
{
    [JsonPropertyName("base_options")]
    public BaseOptions? BaseOptions { get; init; }
}

[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
public sealed class BaseOptions
{
    [JsonPropertyName("origin")]
    public RateAddress? Origin { get; init; }

    [JsonPropertyName("destination")]
    public RateAddress? Destination { get; init; }

    [JsonPropertyName("items")]
    public IReadOnlyList<CartItem>? Items { get; init; }

    [JsonPropertyName("customer")]
    public RateCustomer? Customer { get; init; }

    [JsonPropertyName("store_id")]
    public string? StoreId { get; init; }
}

public sealed class RateAddress
{
    [JsonPropertyName("street_1")]
    public string? Street1 { get; init; }

    [JsonPropertyName("street_2")]
    public string? Street2 { get; init; }

    [JsonPropertyName("zip")]
    public string? Zip { get; init; }

    [JsonPropertyName("city")]
    public string? City { get; init; }

    [JsonPropertyName("state_iso2")]
    public string? StateIso2 { get; init; }

    [JsonPropertyName("country_iso2")]
    public string? CountryIso2 { get; init; }

    /// <summary>"residential" or "commercial".</summary>
    [JsonPropertyName("address_type")]
    public string? AddressType { get; init; }
}

[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
public sealed class CartItem
{
    [JsonPropertyName("sku")]
    public string? Sku { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("length")]
    public Measure? Length { get; init; }

    [JsonPropertyName("width")]
    public Measure? Width { get; init; }

    [JsonPropertyName("height")]
    public Measure? Height { get; init; }

    [JsonPropertyName("weight")]
    public Measure? Weight { get; init; }

    [JsonPropertyName("declared_value")]
    public Money? DeclaredValue { get; init; }

    [JsonPropertyName("quantity")]
    public int Quantity { get; init; }
}

/// <summary>A length or weight. <see cref="Value"/> is float, like the legacy float.Parse, so totals match to the bit.</summary>
[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
public sealed class Measure
{
    [JsonPropertyName("units")]
    public string? Units { get; init; }

    [JsonPropertyName("value")]
    public float Value { get; init; }
}

[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
public sealed class Money
{
    [JsonPropertyName("currency")]
    public string? Currency { get; init; }

    [JsonPropertyName("amount")]
    public float Amount { get; init; }
}

[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
public sealed class RateCustomer
{
    [JsonPropertyName("customer_id")]
    public long CustomerId { get; init; }
}
