namespace Shipper.Application.Rates;

/// <summary>The destination zips the furniture store delivers to itself.</summary>
public interface ILocalDeliveryZones
{
    bool Contains(string zip);
}
