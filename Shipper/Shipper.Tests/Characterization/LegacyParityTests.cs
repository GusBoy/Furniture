using FreightClubApi.Data;
using FreightClubAPI;
using Shipper.Application.Freight;
using Shipper.Application.Shipments;
using Shipper.Infrastructure.FreightClub;

namespace Shipper.Tests.Characterization;

/// <summary>The new code next to the legacy code it replaces, on the same input.</summary>
public sealed class LegacyParityTests
{
    public static TheoryData<double> Prices()
    {
        var data = new TheoryData<double>();
        foreach (var price in new[] { 0, 0.4, 0.99, 1, 1.49, 1.5, 9.99, 50, 50.5, 99.49, 99.5, 99.99, 100, 104.99, 105, 119.999, 120.0000076, 999.5, 1234.5, 15000 })
        {
            data.Add(price);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Prices))]
    public void Price_rounding_matches_the_legacy_helper(double price) =>
        Assert.Equal(FurnitureCommon.Utils.RoundDownToNintyNine(price), PriceRounding.RoundDownToNinetyNine(price));

    [Fact]
    public void A_furniture_request_goes_on_the_wire_exactly_as_the_legacy_client_sent_it()
    {
        var request = new FreightRateRequest(
            "c77",
            new DateOnly(2026, 12, 20),
            new FreightLocation("1 Warehouse Way", null, "Origin City", "45001", "US", "Commercial"),
            new FreightLocation("2 Test Street", "Unit 3", "Test City", "10001", "US", "Residential"),
            new FreightMoney("USD", (float)119.99),
            "Threshold")
        {
            Accessorials = ["LiftGate"],
            Boxes =
            [
                new FreightBox("Bed", "A1[1]", 2, "610", new FreightMoney("USD", (float)119.99), new FreightDimension("Inch", 30, 20, 10), new FreightWeight("LB", 40)),
            ],
        };

        var legacy = new GetRateRequest
        {
            OrderReferenceID = "c77",
            PickupDate = "2026-12-20",
            PickupLocation = new Pickuplocation { City = "Origin City", ZipCode = "45001", Country = "US", Address1 = "1 Warehouse Way", LocationType = "Commercial" },
            DropOffLocation = new Dropofflocation { LocationType = "Residential", ZipCode = "10001", Address1 = "2 Test Street", Address2 = "Unit 3", Country = "US", City = "Test City" },
            Boxes =
            [
                new Box
                {
                    Description = "Bed",
                    Sku = "A1[1]",
                    Quantity = 2,
                    Category = new Category { ID = "610" },
                    DeclaredValue = new Declaredvalue { Unit = "USD", Value = (float)119.99 },
                    Dimension = new Dimension { Unit = "Inch", Height = 10, Width = 20, Length = 30 },
                    Weight = new Weight { Unit = "LB", Value = 40 },
                },
            ],
            ServiceLevel = "Threshold",
            TotalDeclaredValue = new Totaldeclaredvalue { Value = (float)119.99, Unit = "USD" },
            Accessorials = ["LiftGate"],
        };

        Assert.Equal(
            new FreightClubApiClient(string.Empty, string.Empty).Serialize(legacy),
            FreightClubWire.Serialize(FreightClubWire.ToWire(request, "yyyy-MM-dd")));
    }

    [Fact]
    public void A_boats_request_goes_on_the_wire_exactly_as_the_legacy_client_sent_it()
    {
        var request = new FreightRateRequest(
            "10001 2 Test Street",
            new DateOnly(2026, 12, 19),
            new FreightLocation("1 Warehouse Way", null, "Origin City", "45001", "US", "Commercial"),
            new FreightLocation("2 Test Street", null, "Test City", "10001", "US", "Residential"),
            new FreightMoney("USD", 2060),
            "CurbsideLiftGate")
        {
            Pallets =
            [
                new FreightPallet("Bay boat", "B1", 2, new FreightMoney("usd", 1000), new FreightDimension("Inch", 125, 96, 35), new FreightWeight("LB", 500), ["347"], "85", "New", 1, true) { UpcCode = string.Empty },
            ],
            Boxes =
            [
                new FreightBox("Cover", "X9", 3, "347", new FreightMoney("USD", 20), new FreightDimension("Inch", 20, 30, 40), new FreightWeight("LB", 50)) { UpcCode = string.Empty },
            ],
        };

        var legacy = new GetRateRequest
        {
            OrderReferenceID = "10001 2 Test Street",
            PickupDate = "2026-12-19",
            PickupLocation = new Pickuplocation { City = "Origin City", ZipCode = "45001", Country = "US", Address1 = "1 Warehouse Way", LocationType = "Commercial" },
            DropOffLocation = new Dropofflocation { LocationType = "Residential", ZipCode = "10001", Address1 = "2 Test Street", Country = "US", City = "Test City" },
            Pallets =
            [
                new Pallet
                {
                    Quantity = 2,
                    Description = "Bay boat",
                    Sku = "B1",
                    Dimension = new Dimension { Unit = "Inch", Height = 35, Width = 96, Length = 125 },
                    Categories = ["347"],
                    Condition = "New",
                    UPCCode = string.Empty,
                    FreightClass = "85",
                    CartonCount = 1,
                    DoNotStack = true,
                    DeclaredValue = new Declaredvalue { Unit = "usd", Value = 1000 },
                    Weight = new Weight { Unit = "LB", Value = 500 },
                },
            ],
            Boxes =
            [
                new Box
                {
                    Description = "Cover",
                    Sku = "X9",
                    Quantity = 3,
                    UPCCode = string.Empty,
                    Category = new Category { ID = "347" },
                    Dimension = new Dimension { Unit = "Inch", Height = 40, Width = 30, Length = 20 },
                    DeclaredValue = new Declaredvalue { Unit = "USD", Value = 20 },
                    Weight = new Weight { Unit = "LB", Value = 50 },
                },
            ],
            ServiceLevel = "CurbsideLiftGate",
            TotalDeclaredValue = new Totaldeclaredvalue { Value = 2060, Unit = "USD" },
        };

        Assert.Equal(
            new FreightClubApiClient(string.Empty, string.Empty).Serialize(legacy),
            FreightClubWire.Serialize(FreightClubWire.ToWire(request, "yyyy-MM-dd")));
    }
}
