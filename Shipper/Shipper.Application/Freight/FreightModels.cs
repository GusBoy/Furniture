namespace Shipper.Application.Freight;

// The freight-rate request and result in our own terms. The FreightClub adapter maps them to the wire DTOs.

public sealed record FreightLocation(string? Address1, string? Address2, string? City, string? ZipCode, string? Country, string LocationType);

public sealed record FreightDimension(string? Unit, float Length, float Width, float Height)
{
    /// <summary>Computed in float, as the legacy check "Height * Width * Length == 0" did.</summary>
    public float Volume => Height * Width * Length;
}

public sealed record FreightWeight(string? Unit, float Value);

public sealed record FreightMoney(string? Unit, float Value);

/// <summary>A boxed item (furniture site, and the boats site's other cart items).</summary>
public sealed record FreightBox(
    string? Description,
    string Sku,
    int Quantity,
    string CategoryId,
    FreightMoney DeclaredValue,
    FreightDimension Dimension,
    FreightWeight Weight)
{
    public string? UpcCode { get; init; }
}

/// <summary>A palletised item (boats site).</summary>
public sealed record FreightPallet(
    string? Description,
    string Sku,
    int Quantity,
    FreightMoney DeclaredValue,
    FreightDimension Dimension,
    FreightWeight Weight,
    IReadOnlyList<string> Categories,
    string FreightClass,
    string Condition,
    int CartonCount,
    bool DoNotStack)
{
    public string? UpcCode { get; init; }
}

public sealed record FreightRateRequest(
    string OrderReference,
    DateOnly PickupDate,
    FreightLocation Pickup,
    FreightLocation DropOff,
    FreightMoney TotalDeclaredValue,
    string ServiceLevel)
{
    /// <summary>Null: not sent.</summary>
    public IReadOnlyList<string>? Accessorials { get; init; }

    /// <summary>Null: not sent; empty: sent as [].</summary>
    public IReadOnlyList<FreightBox>? Boxes { get; init; }

    public IReadOnlyList<FreightPallet>? Pallets { get; init; }
}

/// <summary>One carrier offer. Quotes without a price or transit time are dropped by the adapter.</summary>
public sealed record FreightQuote(
    string? CarrierScac,
    int? CarrierId,
    string? CarrierName,
    string? ServiceLevel,
    string? ServiceLevelDescription,
    float NetCharge,
    float TransitDays);

public abstract record FreightRateResult
{
    private FreightRateResult()
    {
    }

    /// <summary>FreightClub answered. <paramref name="Quotes"/> is null when it sent no quote set.</summary>
    public sealed record Quoted(string? QuoteId, string? ChargeUnit, IReadOnlyList<FreightQuote>? Quotes) : FreightRateResult;

    /// <summary>FreightClub answered with an error (its "Error Code ..." text or the Error field).</summary>
    public sealed record Refused(string Error) : FreightRateResult;

    /// <summary>FreightClub could not be reached or sent something unreadable (logged by the adapter).</summary>
    public sealed record Unavailable : FreightRateResult;
}

public interface IFreightRateService
{
    Task<FreightRateResult> GetRatesAsync(FreightRateRequest request, CancellationToken cancellationToken);
}
