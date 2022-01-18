using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;


namespace Furniture5.Models
{
    public class EntityListViewModel
    {
        public List<MainEntity> EntityList { get; set; }
        public PageViewModel PageViewModel { get; set; }
    }
    public class MainEntity
    {
        public MainEntity()
        {
            Entities = new List<AshleyApi.ProductAPI>();
        }
      public AshleyApi.ProductAPI Info { get; set; }
      public  List<AshleyApi.ProductAPI> Entities { get; set; }
    }

    public class EntityList
    {
        public Link[] links { get; set; }
        public Metadata metadata { get; set; }
        public Entity[] entities { get; set; }

        public string JsonData { get; set; }
    }

    public class Metadata
    {
        public int totalRecords { get; set; }
        public int currentPageRecords { get; set; }
    }

    public class Link
    {
        public string rel { get; set; }
        public string href { get; set; }
    }


    public class Entity
    {


        public Additionaldimension[] additionalDimensions { get; set; }
        public string brandName { get; set; }
        public float cartonDepthInches { get; set; }
        public float cartonDepthMm { get; set; }
        public float cartonHeightInches { get; set; }
        public float cartonHeightMm { get; set; }
        public float cartonVolumeCuFeet { get; set; }
        public float cartonVolumeCuMeters { get; set; }
        public float cartonWidthInches { get; set; }
        public float cartonWidthMm { get; set; }
        public int chairQtyPerCarton { get; set; }
        public string color { get; set; }
        public string consumerAssembly { get; set; }
        public Cover[] covers { get; set; }
        public string detailedDescription { get; set; }
        public float fobBasePrice { get; set; }
        public string friendlyDescription { get; set; }
        public string[] generalColor { get; set; }
        public string harmonizationCode { get; set; }
        public bool isExpressShipEligible { get; set; }
        public bool isSupplierDirectShipOnly { get; set; }
        public string itemClass { get; set; }
        public string itemCode { get; set; }
        public string itemName { get; set; }
        public int itemsPerCase { get; set; }
        public string itemRoomImage { get; set; }
        public string itemType { get; set; }
        public float itemWeightKg { get; set; }
        public float itemWeightLbs { get; set; }
        public bool isCommodity { get; set; }
        public object[] kitIncludes { get; set; }
        public string knockout { get; set; }
        public string largeImageUrl { get; set; }
        public string[] lifestyle { get; set; }
        public Link1[] links { get; set; }
        public int manufacturerWarrantyDays { get; set; }
        public string[] material { get; set; }
        public string mediumImageUrl { get; set; }
        public string numberofPieces { get; set; }
        public string[] pattern { get; set; }
        public string[] productDetails { get; set; }
        public float seatCount { get; set; }
        public string seriesId { get; set; }
        public string[] shade { get; set; }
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
        public float unitFriendlyDimensionsMm { get; set; }
        public float unitHeightInches { get; set; }
        public float unitHeightMm { get; set; }
        public float unitWidthInches { get; set; }
        public float unitWidthMm { get; set; }
        public string upc { get; set; }
        public string vendorName { get; set; }
        public bool isExclusive { get; set; }
        public string retailType { get; set; }
        public string consumerDescription { get; set; }
        public string assemblyInstructionsUrl { get; set; }
        public Imageset[] imageSet { get; set; }
        public string lampHeight { get; set; }
        public string[] lampType { get; set; }
        public string[] unavailableByWarehouse { get; set; }
        public string bedSize { get; set; }
        public string[] bedStyle { get; set; }
        public string colorSwatch { get; set; }
        public string[] intendedRooms { get; set; }
        public string[] marketingTheme { get; set; }
        public string dimensionSketch { get; set; }
        public string numberofDrawers { get; set; }
        public string assemblyVideo1 { get; set; }
        public string numberofDoors { get; set; }
        public string numberofShelves { get; set; }
        public string pillowSize { get; set; }
        public string[] specialFeature { get; set; }
        public string[] fabric { get; set; }
        public string[] upholsteryFeature { get; set; }
        public string[] mirrorType { get; set; }
        public string[] bedSpecialFeature { get; set; }
    }

    public class Additionaldimension
    {
        public string description { get; set; }
        public float alternateDimensionMm { get; set; }
        public float alternateDimensionInches { get; set; }
        public float widthMm { get; set; }
        public float widthInches { get; set; }
        public float heightMm { get; set; }
        public float heightInches { get; set; }
        public float depthMm { get; set; }
        public float depthInches { get; set; }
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

    public class Content
    {
        public string contentTypeDescription { get; set; }
        public string percentage { get; set; }
    }

    public class Link1
    {
        public string rel { get; set; }
        public string href { get; set; }
    }

    public class Imageset
    {
        public string href { get; set; }
    }

}
