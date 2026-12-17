using Microsoft.Extensions.Options;

namespace Shipper.Application.Options;

/// <summary>Checked at start-up, so a missing per-site value stops the app instead of a checkout.</summary>
public sealed class ShipperOptionsValidator : IValidateOptions<ShipperOptions>
{
    public ValidateOptionsResult Validate(string? name, ShipperOptions options) => throw new NotImplementedException();
}
