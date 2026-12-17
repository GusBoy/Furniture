using Shipper.Application.Contracts;
using Shipper.Application.Options;

namespace Shipper.Tests.Fakes;

/// <summary>The two sites' settings as the tests use them (made-up values, the same shape as appsettings.{site}.json).</summary>
public static class Sites
{
    public const string FurnitureCarrier = "101";
    public const string BoatsCarrier = "202";

    public static ShipperOptions Furniture() => new()
    {
        CarrierCode = FurnitureCarrier,
        CarrierDisplayName = "BB Shipping",
        DispatchDays = 3,
        TimeZoneId = "America/New_York",
        Shipment = ShipmentSource.CatalogBoxes,
        Installations = InstallationStorage.Database,
        Freight = new FreightRequestOptions { ServiceLevel = "Threshold", Accessorials = ["LiftGate"] },
        Quotes = new QuoteOptions
        {
            ServiceLevels = ["WhiteGlove", "Threshold"],
            ServiceLevelsWithoutAssembly = ["Threshold"],
            ServiceLevelNames = new Dictionary<string, string> { ["WhiteGlove"] = "White glove delivery" },
            Ordering = QuoteOrdering.OnePerServiceLevel,
        },
        LocalDelivery = new LocalDeliveryOptions
        {
            Enabled = true,
            BasePayment = 99,
            BaseLimit = 3,
            ForExtraProduct = 25,
            ZipListPath = "SiteData/furniture/ziprange.txt",
        },
        CatalogBoxes = new CatalogBoxOptions { PriceMultiplier = 1.2f, CoasterPriceMultiplier = 1.5f },
    };

    public static ShipperOptions Boats() => new()
    {
        CarrierCode = BoatsCarrier,
        CarrierDisplayName = "Boats Shipping",
        DispatchDays = 2,
        TimeZoneId = "America/New_York",
        Shipment = ShipmentSource.StoreProducts,
        Installations = InstallationStorage.Files,
        Freight = new FreightRequestOptions { ServiceLevel = "CurbsideLiftGate" },
        Quotes = new QuoteOptions
        {
            ServiceLevels = ["CurbsideLiftGate", "Curbside"],
            IgnoredCarriers = ["BADX"],
            ShowCarrierName = true,
            MarkupFactor = 1.1f,
            RoundCost = true,
            Ordering = QuoteOrdering.ByCost,
            MaxQuotes = 3,
        },
        StoreProducts = new StoreProductOptions { IncludeOtherCartItems = true },
    };
}

/// <summary>Rate requests as BigCommerce sends them, with made-up addresses.</summary>
public static class Carts
{
    public static RateRequest Request(params CartItem[] items) => Request("10001", items);

    public static RateRequest Request(string destinationZip, params CartItem[] items) => new()
    {
        BaseOptions = new BaseOptions
        {
            Origin = new RateAddress
            {
                Street1 = "1 Warehouse Way",
                Zip = "45001",
                City = "Origin City",
                StateIso2 = "OH",
                CountryIso2 = "US",
                AddressType = "commercial",
            },
            Destination = new RateAddress
            {
                Street1 = " 2 Test Street ",
                Street2 = " Unit 3 ",
                Zip = destinationZip,
                City = "Test City",
                StateIso2 = "NY",
                CountryIso2 = "US",
                AddressType = "residential",
            },
            Items = items,
            Customer = new RateCustomer { CustomerId = 77 },
            StoreId = "1000001",
        },
    };

    public static CartItem Item(
        string sku,
        int quantity = 1,
        float length = 20,
        float width = 30,
        float height = 40,
        float weight = 50,
        float amount = 100,
        string currency = "usd",
        string dimensionUnits = "in",
        string weightUnits = "lb",
        string? name = null) => new()
    {
        Sku = sku,
        Name = name ?? "Item " + sku,
        Length = new Measure { Units = dimensionUnits, Value = length },
        Width = new Measure { Units = dimensionUnits, Value = width },
        Height = new Measure { Units = dimensionUnits, Value = height },
        Weight = new Measure { Units = weightUnits, Value = weight },
        DeclaredValue = new Money { Currency = currency, Amount = amount },
        Quantity = quantity,
    };
}
