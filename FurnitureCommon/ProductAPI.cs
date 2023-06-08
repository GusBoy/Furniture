using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{


    public class ReturnExtPriceProductAPI
    {
        public Link[] links { get; set; }
        public Metadata metadata { get; set; }
        public ExtPriceProductAPI[] entities { get; set; }
    }

    public class ExtPriceProductAPI
    {
        public string description { get; set; }
        public string sku { get; set; }
        public float? basePrice { get; set; }
        public string fobPoint { get; set; }
        public float? discount { get; set; }
        public float? dfiDiscount { get; set; }
        public float? netPriceBeforeFreight { get; set; }
        public float? freight { get; set; }
        public float? expressFreight { get; set; }
        public float? totalNetPrice { get; set; }
        public float? containerPrice { get; set; }
    }


    public class ProductAPIWithJson
    {
        public ProductAPI Product { get; set; }
        public string Json { get; set; }
    }

    public class ProductAPI
    {
        public ExtPriceProductAPI AllPrice { get; set; }
        public Additionaldimension[] additionalDimensions { get; set; }
        public string assemblyInstructionsUrl { get; set; }
        public string brandName { get; set; }
        public float cartonDepthInches { get; set; }
        public float cartonDepthMm { get; set; }
        public float cartonHeightInches { get; set; }
        public float cartonHeightMm { get; set; }
        public float cartonVolumeCuFeet { get; set; }
        public float cartonVolumeCuMeters { get; set; }
        public float cartonWidthInches { get; set; }
        public float cartonWidthMm { get; set; }
        public string color { get; set; }
        public string colorSwatch { get; set; }
        public string consumerAssembly { get; set; }
        public Cover [] covers { get; set; }
        public string detailedDescription { get; set; }
        public float fobBasePrice { get; set; }
        public string friendlyDescription { get; set; }
        public string[] generalColor { get; set; }
        public string harmonizationCode { get; set; }
        public Imageset[] imageSet { get; set; }
        public string[] intendedRooms { get; set; }
        public string itemClass { get; set; }
        public string itemCode { get; set; }
        public string itemName { get; set; }
        public int itemsPerCase { get; set; }
        public string itemRoomImage { get; set; }
        public string itemType { get; set; }
        public float itemWeightKg { get; set; }
        public float itemWeightLbs { get; set; }
        public bool isCommodity { get; set; }
        public KitIncluded[] kitIncludes { get; set; }
        public string knockout { get; set; }
        public string largeImageUrl { get; set; }
        public string[] lifestyle { get; set; }
        public Link[] links { get; set; }
        public int manufacturerWarrantyDays { get; set; }
        public string mediumImageUrl { get; set; }
        public string[] productDetails { get; set; }
        public string purchaseUnitOfMeasure { get; set; }
        public float seatCount { get; set; }
        public string seriesId { get; set; }
        public string[] shape { get; set; }
        public float shippingWeightKg { get; set; }
        public float shippingWeightLbs { get; set; }
        public string sku { get; set; }
        public string status { get; set; }
        public string statusDate { get; set; }
        public string[] marketIntroDates { get; set; }
        public float unitDepthInches { get; set; }
        public float unitDepthMm { get; set; }
        public string unitFriendlyDimensionsInches { get; set; }
        public float unitHeightInches { get; set; }
        public float unitHeightMm { get; set; }
        public float unitWidthInches { get; set; }
        public float unitWidthMm { get; set; }
        public string upc { get; set; }
        public string vendorName { get; set; }
        public string retailType { get; set; }
        public string consumerDescription { get; set; }
        public float cartonFreightClass { get; set; }
        public float cartonDensity { get; set; }
        public float cartonVolume { get; set; }
        public bool dimensionsConfirmed { get; set; }
        public string itemCodeKey { get; set; }
        public string itemColorKey { get; set; }
        public string itemSalesCategoryCodeKey { get; set; }
        public string itemRetailTypeKey { get; set; }
        public string seriesRetailSalesCategoryKey { get; set; }
        public string itemStatusKey { get; set; }
        public string itemUomKey { get; set; }
        public string itemARVRReady { get; set; }
        public string itemGeneralLongDescription { get; set; }
        public string itemGeneralDescriptionID { get; set; }
        public string seriesFeatures { get; set; }
        public string seriesShowroom { get; set; }
        public string itemSeriesName { get; set; }
        public string[] publishFlags { get; set; }
        public string itemPurchaseType { get; set; }
        public string[] itemSellingCountries { get; set; }
        public string[] itemSellingCountriesKey { get; set; }
        public string itemDefaultGroupingLookupCode { get; set; }
        public string itemDefaultGroupingLookupCodeKey { get; set; }
        public string totalAssemblyTime { get; set; }
        public string[] microsites { get; set; }
        public string[] navigableCategories { get; set; }
        public string[] lastModifiedFields { get; set; }
        public DateTime lastModifiedDateTime { get; set; }
        public string itemClassKey { get; set; }
        public bool isPalletizable { get; set; }
        public string shippableUOM { get; set; }
        public string partsDrawingsUrl { get; set; }
        public string instructionsUrl { get; set; }
        public string marxentPIDNumber { get; set; }
        public string importDomestic { get; set; }
        public float shippingDepthIn { get; set; }
        public float shippingDepthMm { get; set; }
        public float shippingHeightIn { get; set; }
        public float shippingHeightMm { get; set; }
        public float shippingWidthIn { get; set; }
        public float shippingWidthMm { get; set; }
        public bool isConsumerChoice { get; set; }
        public string ashleyDirectCatalogLink { get; set; }
        public string showroomMarketStatus { get; set; }
        public string friendlyDimensions { get; set; }

        public PackageitemFullquantitylist [] packageItemQuantityList { get; set; }
    }


    public class KitIncluded
    {
        public string sku { get; set; }
        public int quantity { get; set; }
        public string type { get; set; }
    }


    public class Cover
    {
        public string itemNumber { get; set; }
        public string cleaningCode { get; set; }
        public string cleaningCodeDescription { get; set; }
        public Content[] contents { get; set; }
        public string location { get; set; }
        public string name { get; set; }
        public string percentageMakeup { get; set; }
    }

 








}
