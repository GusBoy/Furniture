using Shipper.Application.Shipments;

namespace Shipper.Tests.Application;

/// <summary>Declared values end in .99 (legacy FurnitureCommon.Utils.RoundDownToNintyNine).</summary>
public sealed class PriceRoundingTests
{
    [Theory]
    [InlineData(0, 0.99)]
    [InlineData(0.5, 0.99)]
    [InlineData(1.2, 0.99)]
    [InlineData(45.3, 44.99)]
    [InlineData(45.7, 45.99)]
    [InlineData(99.99, 99.99)]
    [InlineData(100, 99.99)]
    [InlineData(104, 99.99)]
    [InlineData(105, 109.99)]
    [InlineData(1234.5, 1229.99)]
    public void Rounds_down_to_the_nearest_ninety_nine(double price, double expected) =>
        Assert.Equal(expected, PriceRounding.RoundDownToNinetyNine(price), 10);
}
