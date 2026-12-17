using Shipper.Application.Options;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Application;

public sealed class ShipperOptionsValidatorTests
{
    private static bool Valid(ShipperOptions options) => new ShipperOptionsValidator().Validate(null, options).Succeeded;

    [Fact]
    public void Both_sites_are_valid()
    {
        Assert.True(Valid(Sites.Furniture()));
        Assert.True(Valid(Sites.Boats()));
    }

    [Theory]
    [InlineData("carrier")]
    [InlineData("display")]
    [InlineData("timezone")]
    [InlineData("levels")]
    [InlineData("freight-level")]
    [InlineData("zip-list")]
    [InlineData("dispatch")]
    public void A_missing_or_wrong_value_stops_the_start(string broken)
    {
        var options = Sites.Furniture();
        switch (broken)
        {
            case "carrier": options.CarrierCode = ""; break;
            case "display": options.CarrierDisplayName = " "; break;
            case "timezone": options.TimeZoneId = "Mars/Olympus"; break;
            case "levels": options.Quotes.ServiceLevels = []; break;
            case "freight-level": options.Freight.ServiceLevel = ""; break;
            case "zip-list": options.LocalDelivery.ZipListPath = ""; break;
            case "dispatch": options.DispatchDays = -1; break;
        }

        Assert.False(Valid(options));
    }
}
