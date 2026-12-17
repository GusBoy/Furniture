using Microsoft.Extensions.Options;

namespace Shipper.Application.Options;

/// <summary>Checked at start-up, so a missing per-site value stops the app instead of a checkout.</summary>
public sealed class ShipperOptionsValidator : IValidateOptions<ShipperOptions>
{
    public ValidateOptionsResult Validate(string? name, ShipperOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var failures = new List<string>();
        if (string.IsNullOrWhiteSpace(options.CarrierCode))
        {
            failures.Add("Shipper:CarrierCode is required (the carrier id registered in the store).");
        }

        if (string.IsNullOrWhiteSpace(options.CarrierDisplayName))
        {
            failures.Add("Shipper:CarrierDisplayName is required.");
        }

        if (options.DispatchDays < 0)
        {
            failures.Add("Shipper:DispatchDays cannot be negative.");
        }

        if (!string.IsNullOrWhiteSpace(options.TimeZoneId) && !TimeZoneInfo.TryFindSystemTimeZoneById(options.TimeZoneId, out _))
        {
            failures.Add($"Shipper:TimeZoneId '{options.TimeZoneId}' is not a known time zone.");
        }

        if (options.Quotes.ServiceLevels.Count == 0)
        {
            failures.Add("Shipper:Quotes:ServiceLevels needs at least one service level.");
        }

        if (string.IsNullOrWhiteSpace(options.Freight.ServiceLevel))
        {
            failures.Add("Shipper:Freight:ServiceLevel is required.");
        }

        if (options.LocalDelivery.Enabled && string.IsNullOrWhiteSpace(options.LocalDelivery.ZipListPath))
        {
            failures.Add("Shipper:LocalDelivery:ZipListPath is required when local delivery is on.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
