namespace Shipper.Application.Options;

/// <summary>Where the boxes of a cart come from: the furniture catalog, or the products a merchant imported.</summary>
public enum ShipmentSource
{
    /// <summary>Furniture site: box sizes from FurnitureService / ProductImported (legacy ShipperProvider).</summary>
    CatalogBoxes,

    /// <summary>Boats site: pallets from the products imported on the app page (legacy ShipperProviderIndependence).</summary>
    StoreProducts,
}

/// <summary>Where installs are kept.</summary>
public enum InstallationStorage
{
    /// <summary>Table ShippingAppSettingsBigCommerce (furniture site).</summary>
    Database,

    /// <summary>App_Data/Settings-{store}.bin (boats site).</summary>
    Files,
}

public enum QuoteOrdering
{
    /// <summary>Furniture: the cheapest quote of each service level, in the order of <see cref="QuoteOptions.ServiceLevels"/>.</summary>
    OnePerServiceLevel,

    /// <summary>Boats: every quote that passes the filters, cheapest first.</summary>
    ByCost,
}

/// <summary>
/// The "Shipper" section. Everything that differed between the two legacy sites is a setting here; the per-site values
/// are in appsettings.furniture.json and appsettings.boats.json. Legacy Web.config key names are noted on each property.
/// </summary>
public sealed class ShipperOptions
{
    public const string Section = "Shipper";

    /// <summary>CarrierName. Sent as carrier_info.code; the install registers "carrier_" + this value.</summary>
    public string CarrierCode { get; set; } = string.Empty;

    /// <summary>Was hard-coded: "BB Shipping" (furniture), "Boats Shipping" (boats).</summary>
    public string CarrierDisplayName { get; set; } = string.Empty;

    /// <summary>DispatchDays.</summary>
    public int DispatchDays { get; set; }

    /// <summary>
    /// Time zone of the pickup date and dispatch_date (an IANA or Windows id). Empty: the server's zone, as the legacy
    /// DateTime.Now. Set it when the host's zone differs from the IIS server's (for example a UTC container).
    /// </summary>
    public string? TimeZoneId { get; set; }

    public ShipmentSource Shipment { get; set; }

    public InstallationStorage Installations { get; set; }

    public FreightRequestOptions Freight { get; set; } = new();

    public QuoteOptions Quotes { get; set; } = new();

    public LocalDeliveryOptions LocalDelivery { get; set; } = new();

    public CatalogBoxOptions CatalogBoxes { get; set; } = new();

    public StoreProductOptions StoreProducts { get; set; } = new();
}

/// <summary>What we ask FreightClub for.</summary>
public sealed class FreightRequestOptions
{
    /// <summary>
    /// The ServiceLevel of the FreightClub request. Boats: ServiceLevelGetRate. Furniture was hard-coded:
    /// "None" when RunMethodFCGetRates is 1, otherwise "Threshold".
    /// </summary>
    public string ServiceLevel { get; set; } = string.Empty;

    /// <summary>Accessorials (furniture only). Empty or missing: not sent (legacy sent [""] for an empty key).</summary>
    public List<string>? Accessorials { get; set; }

    /// <summary>
    /// PickupDate format. The legacy code used ToShortDateString(), which depends on the server's culture; FreightClub's own
    /// samples use yyyy-MM-dd. See phase-4 notes, open question Q-12.
    /// </summary>
    public string PickupDateFormat { get; set; } = "yyyy-MM-dd";
}

public sealed class QuoteOptions
{
    /// <summary>ServiceLevel: the service levels to show.</summary>
    public List<string> ServiceLevels { get; set; } = [];

    /// <summary>ServiceLevelNotAssembly (furniture): used instead when no item of the cart needs assembly. Empty: not used.</summary>
    public List<string> ServiceLevelsWithoutAssembly { get; set; } = [];

    /// <summary>ServiceLevelCustomName ("id:name;id:name"): display names by service level.</summary>
    public Dictionary<string, string> ServiceLevelNames { get; set; } = [];

    /// <summary>IgnoreDeliveryService: carrier SCAC codes never shown.</summary>
    public List<string> IgnoredCarriers { get; set; } = [];

    /// <summary>PreferDeliveryService (boats): when set, only these carriers are shown.</summary>
    public List<string> PreferredCarriers { get; set; } = [];

    /// <summary>
    /// When no preferred carrier quoted, show the others. The legacy loop meant to do this but never did (it left the
    /// loop when the list was empty), so the default keeps that behaviour. Open question Q-14.
    /// </summary>
    public bool FallbackToAllCarriers { get; set; }

    /// <summary>CarrierShowName: "Carrier - service level " instead of the service level alone.</summary>
    public bool ShowCarrierName { get; set; }

    /// <summary>DeliveryAddPercent: the cost is multiplied by this factor (1.1 = +10 %). 0: no markup.</summary>
    public float MarkupFactor { get; set; }

    /// <summary>Boats rounded each cost to a whole amount (banker's rounding, as Math.Round). Furniture did not.</summary>
    public bool RoundCost { get; set; }

    public QuoteOrdering Ordering { get; set; }

    /// <summary>MaxCarrierProvidersCount (boats): at most this many quotes, counted in FreightClub's order. 0: no limit.</summary>
    public int MaxQuotes { get; set; }

    public LocalPickupOptions LocalPickup { get; set; } = new();
}

/// <summary>AddLocalPickup / PickupLocal: a free "pick it up yourself" quote.</summary>
public sealed class LocalPickupOptions
{
    public bool Enabled { get; set; }

    public string DisplayName { get; set; } = string.Empty;
}

/// <summary>
/// Furniture: a flat local-delivery quote for destination zips in the zip list, instead of FreightClub.
/// Legacy: on when LocalDeliveryCostBasePayment was 0 or more.
/// </summary>
public sealed class LocalDeliveryOptions
{
    public bool Enabled { get; set; }

    /// <summary>LocalDeliveryCostBasePayment.</summary>
    public float BasePayment { get; set; }

    /// <summary>LocalDeliveryCostBaseLimit: items covered by the base payment.</summary>
    public int BaseLimit { get; set; }

    /// <summary>LocalDeliveryCostForExtraProduct: per item above the limit.</summary>
    public float ForExtraProduct { get; set; }

    /// <summary>The zip list, one zip per line (legacy App_Data/ziprange.txt). Relative paths start at the content root.</summary>
    public string ZipListPath { get; set; } = string.Empty;

    public string DisplayName { get; set; } = "Local(20 mil)";

    public string Currency { get; set; } = "USD";
}

/// <summary>Furniture: declared values of catalog boxes.</summary>
public sealed class CatalogBoxOptions
{
    /// <summary>ExportPriceMultiplier.</summary>
    public float PriceMultiplier { get; set; } = 1;

    /// <summary>ExportCoasterPriceMultiplier, for SKUs that start with <see cref="CoasterSkuPrefix"/>.</summary>
    public float CoasterPriceMultiplier { get; set; } = 1;

    public string CoasterSkuPrefix { get; set; } = "CST-";
}

/// <summary>Boats: pallets from imported products.</summary>
public sealed class StoreProductOptions
{
    /// <summary>IgnoreAdditionalProducts: when on, cart items that are not imported products are sent as boxes.</summary>
    public bool IncludeOtherCartItems { get; set; }

    /// <summary>FreightClub category of pallets and those boxes (347 = Other).</summary>
    public string CategoryId { get; set; } = "347";

    public string FreightClass { get; set; } = "85";
}
