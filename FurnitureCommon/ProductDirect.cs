using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{
    public class ProductDirectWithJson
    {
        public ProductDirect Product { get; set; }
        public string Json { get; set; }
    }

    //public class ProductDirect
    //{
    //    [JsonIgnore]
    //    public int Cnt { get; set; }

    //    [JsonIgnore]
    //    public string DateAvail
    //    {
    //        get
    //        {
    //            if (this.productAvailabilityInfo != null)
    //            {
    //                var availInfo = this.productAvailabilityInfo.FirstOrDefault();
    //                if (availInfo != null)
    //                {
    //                    if (availInfo.firstDate != null)
    //                    {
    //                        return availInfo.firstDate?.ToShortDateString();
    //                    }
    //                }
    //            }

    //            return "";
    //        }
    //    }

    //    [JsonIgnore]
    //    public int ProductAvail
    //    {
    //        get
    //        {
    //            if (this.productAvailabilityInfo != null)
    //            {
    //                var availInfo = this.productAvailabilityInfo.FirstOrDefault();
    //                if (availInfo != null)
    //                {
    //                    return availInfo.firstDateQty;
    //                }
    //            }

    //            return 0;
    //        }
    //    }

    //    public string sku { get; set; }
    //    public string seriesID { get; set; }
    //    public bool isDead { get; set; }
    //    public string divisionCode { get; set; }
    //    public string divisionName { get; set; }
    //    public DateTime itemStatusChangedDate { get; set; }
    //    public string statusCode { get; set; }
    //    public string statusDescription { get; set; }
    //    public string friendlyDescription { get; set; }
    //    public string[] lifestyles { get; set; }
    //    public string image { get; set; }
    //    public string color { get; set; }
    //    public object[] colorSet { get; set; }
    //    public string[] publishFlags { get; set; }
    //    public bool isCommodity { get; set; }
    //    public bool isExclusive { get; set; }
    //    public bool isExpressShip { get; set; }
    //    public string itemDescription { get; set; }
    //    public string features { get; set; }
    //    public string[] productDetails { get; set; }
    //    public string groupingID { get; set; }
    //    public string groupDescription { get; set; }
    //    public string style { get; set; }
    //    public string customStyle { get; set; }
    //    public CoverDirect[] covers { get; set; }
    //    public string upc { get; set; }
    //    public float numberOfSeats { get; set; }
    //    public bool isDiningChair { get; set; }
    //    public int diningChairCartonQty { get; set; }
    //    public int qtyPerBox { get; set; }
    //    public string unitOfMeasure { get; set; }
    //    public bool isDimensionsConfirmed { get; set; }
    //    public float standardDepth { get; set; }
    //    public float standardWidth { get; set; }
    //    public float standardHeight { get; set; }
    //    public float metricDepth { get; set; }
    //    public float metricWidth { get; set; }
    //    public float metricHeight { get; set; }
    //    public float standardCartonDepth { get; set; }
    //    public float standardCartonWidth { get; set; }
    //    public float standardCartonHeight { get; set; }
    //    public float metricCartonDepth { get; set; }
    //    public float metricCartonWidth { get; set; }
    //    public float metricCartonHeight { get; set; }
    //    public float standardShippingDepth { get; set; }
    //    public float standardShippingWidth { get; set; }
    //    public float standardShippingHeight { get; set; }
    //    public float metricShippingDepth { get; set; }
    //    public float metricShippingWidth { get; set; }
    //    public float metricShippingHeight { get; set; }
    //    public float standardCubes { get; set; }
    //    public float metricCubes { get; set; }
    //    public float standardShippingWeight { get; set; }
    //    public float metricShippingWeight { get; set; }
    //    public Extradimension[] extraDimensions { get; set; }
    //    public PartsdrawinglistDirect[] partsDrawingList { get; set; }
    //    public InstructionlistDirect[] instructionList { get; set; }
    //    public MechanismguidelistDirect[] mechanismGuideList { get; set; }
    //    public string[] imageSet { get; set; }
    //    public object[] unavailableByWarehouse { get; set; }
    //    public string itemSupplierDirectShipOnly { get; set; }
    //    public string itemMfgWarranty { get; set; }
    //    public string itemThirdPartyItem { get; set; }
    //    public string itemConsumerAssembly { get; set; }
    //    public string itemAmazonManufacturerName { get; set; }
    //    public string itemATPSeries { get; set; }
    //    public string itemScene7ImageSet { get; set; }
    //    public string itemRollOverimage { get; set; }
    //    public string itemKnockout { get; set; }
    //    public string itemColorSwatch { get; set; }
    //    public string itemAssemblyInstructionsPublic { get; set; }
    //    public string[] itemIntendedRoom { get; set; }
    //    public string itemImportDomestic { get; set; }
    //    public string itemImportDomesticKey { get; set; }
    //    public string itemClass { get; set; }
    //    public string itemClassKey { get; set; }
    //    public bool has360Spin { get; set; }
    //    public string defaultNavigableCategory { get; set; }
    //    public bool isItemConsumerChoice { get; set; }
    //    public string seriesName { get; set; }
    //    public string alternateDescription3 { get; set; }
    //    public PriceinfoDirect[] priceInfo { get; set; }
    //    public ProductavailabilityinfoDirect[] productAvailabilityInfo { get; set; }
    //    public Tagsinfo tagsInfo { get; set; }
    //    public string itemType { get; set; }
    //    public VariantitemDirect[] variantItems { get; set; }
    //    public MasterproductDirect[] masterProducts { get; set; }
    //    public object[] itemComponentQuantities { get; set; }
    //    public string seriesShowroom { get; set; }
    //    public object[] catalogSheets { get; set; }
    //    public Controllediteminformation controlledItemInformation { get; set; }
    //}

    public class Tagsinfo
    {
        public bool hotBuy { get; set; }
        public bool purchasedInPast { get; set; }
        public bool consumerChoice { get; set; }
        public bool newItem { get; set; }
        public bool ashleyExpress { get; set; }
        public float discountedPrice { get; set; }
        public string consumerChoiceRank { get; set; }
    }

    public class Controllediteminformation
    {
        public bool isControlledItem { get; set; }
    }

    public class CoverDirect
    {
        public string name { get; set; }
        public float percentageMakeup { get; set; }
        public string location { get; set; }
        public Cleaningcode cleaningCode { get; set; }
        public Covercontent[] coverContents { get; set; }
    }

    public class Cleaningcode
    {
        public string id { get; set; }
        public string shortDescription { get; set; }
    }

    public class Covercontent
    {
        public string name { get; set; }
        public float percentage { get; set; }
    }

    public class Extradimension
    {
        public string itemNumber { get; set; }
        public string dimensionDescription { get; set; }
        public float standardDepth { get; set; }
        public float standardWidth { get; set; }
        public float standardHeight { get; set; }
        public float standardAlternateDim { get; set; }
        public float metricDepth { get; set; }
        public float metricWidth { get; set; }
        public float metricHeight { get; set; }
        public float metricAlternateDim { get; set; }
    }

    public class PartsdrawinglistDirect
    {
        public string filename { get; set; }
        public string url { get; set; }
    }

    public class InstructionlistDirect
    {
        public string filename { get; set; }
        public string url { get; set; }
    }

    public class MechanismguidelistDirect
    {
        public string filename { get; set; }
        public string url { get; set; }
    }

    public class PriceinfoDirect
    {
        public float itemPrice { get; set; }
        public string itemNumber { get; set; }
        public float itemOldPrice { get; set; }
        public string warehouse { get; set; }
        public string warehouseDescription { get; set; }
        public string originalWarehouse { get; set; }
        public string originalWarehouseDescription { get; set; }
    }

    public class ProductavailabilityinfoDirect
    {
        public DateTime? firstDate { get; set; }
        public int firstDateQty { get; set; }
        public string itemNumber { get; set; }
        public string warehouse { get; set; }
        public bool isOutOfStock { get; set; }
        public bool unavailable { get; set; }
    }

    public class VariantitemDirect
    {
        public string sku { get; set; }
        public string color { get; set; }
        public string itemStatus { get; set; }
        public string itemColorImage { get; set; }
        public string itemScene7ImageSet { get; set; }
        public string itemRollOverimage { get; set; }
        public string itemKnockout { get; set; }
        public string itemColorSwatch { get; set; }
        public bool isItemConsumerChoice { get; set; }
        public string[] variantTypes { get; set; }
        public PriceinfoDirect[] priceInfo { get; set; }
        public string[] masterIdList { get; set; }
        public string[] unavailableByWarehouse { get; set; }
        public object[] itemComponentQuantityList { get; set; }
    }



    public class MasterproductDirect
    {
        public string masterId { get; set; }
        public string masterVariantDefault { get; set; }
        public string[] masterVariantType { get; set; }
    }






    public class ProductDirect
    {
        [JsonIgnore]
        public string CustomBCUrl { 
            get
            {
                string brand = BrandName+"";
                if (brand.Contains("Ashley"))
                {
                    brand = "Ashley";
                }
                
                var ProductTitle = brand + " " + seriesName + " " + ProductName.Replace(seriesName, "")+" "+color; 
                
                return Utils.CustomNameUrlFormed(ProductTitle);
            }
        }

        [JsonIgnore]
        public int Cnt { get; set; }

        [JsonIgnore]
        public string Side { get; set; }

       
        public string ComplexSku { get; set; }

        [JsonIgnore]
        public string BrandName { get; set; }

        [JsonIgnore]
        public string ProductName { get; set; }

        [JsonIgnore]
        public int? Sync2BC { get; set; }

        [JsonIgnore]
        public string SyncError { get; set; }

        [JsonIgnore]
        public DateTime? Sync2BCdate { get; set; }
        [JsonIgnore]
        public DateTime? LastUpdateFull { get; set; }

        [JsonIgnore]
        public string DateAvail
        {
            get
            {
                if (this.productAvailabilityInfo != null)
                {
                    var availInfo = this.productAvailabilityInfo.FirstOrDefault();
                    if (availInfo != null)
                    {
                        if (availInfo.firstDate != null)
                        {
                            return availInfo.firstDate?.ToShortDateString();
                        }
                    }
                }

                return "";
            }
        }

        [JsonIgnore]
        public int ProductAvail
        {
            get
            {
                if (this.productAvailabilityInfo != null)
                {
                    var availInfo = this.productAvailabilityInfo.FirstOrDefault();
                    if (availInfo != null)
                    {
                        return availInfo.firstDateQty;
                    }
                }

                return 0;
            }
        }

        [JsonIgnore]
        public string CategoryWondersign { get; set; }

        [JsonIgnore]
        public string Category { get; set; }

        [JsonIgnore]
        public string Dimensions { get; set; }

        public string sku { get; set; }
        public string seriesID { get; set; }
        public bool isDead { get; set; }
        public string divisionCode { get; set; }
        public string divisionName { get; set; }
        public DateTime itemStatusChangedDate { get; set; }
        public string statusCode { get; set; }
        public string statusDescription { get; set; }
        public string friendlyDescription { get; set; }
        public string[] lifestyles { get; set; }
        public string color { get; set; }
        public object[] colorSet { get; set; }
        public bool isCommodity { get; set; }
        public bool isExclusive { get; set; }
        public bool isExpressShip { get; set; }
        public string itemDescription { get; set; }
        public string[] productDetails { get; set; }
        public string groupingID { get; set; }
        public string groupDescription { get; set; }
        public string style { get; set; }
        public string customStyle { get; set; }
        public CoverDirect[] covers { get; set; }
        public float numberOfSeats { get; set; }
        public bool isDiningChair { get; set; }
        public int diningChairCartonQty { get; set; }
        public int qtyPerBox { get; set; }
        public string unitOfMeasure { get; set; }
        public bool isDimensionsConfirmed { get; set; }
        public float standardDepth { get; set; }
        public float standardWidth { get; set; }
        public float standardHeight { get; set; }
        public float metricDepth { get; set; }
        public float metricWidth { get; set; }
        public float metricHeight { get; set; }
        public float standardCartonDepth { get; set; }
        public float standardCartonWidth { get; set; }
        public float standardCartonHeight { get; set; }
        public float metricCartonDepth { get; set; }
        public float metricCartonWidth { get; set; }
        public float metricCartonHeight { get; set; }
        public float standardShippingDepth { get; set; }
        public float standardShippingWidth { get; set; }
        public float standardShippingHeight { get; set; }
        public float metricShippingDepth { get; set; }
        public float metricShippingWidth { get; set; }
        public float metricShippingHeight { get; set; }
        public float standardCubes { get; set; }
        public float metricCubes { get; set; }
        public float standardShippingWeight { get; set; }
        public float metricShippingWeight { get; set; }
        public Extradimension[] extraDimensions { get; set; }
        public object[] partsDrawingList { get; set; }
        public object[] instructionList { get; set; }
        public object[] mechanismGuideList { get; set; }
        public string[] imageSet { get; set; }
        public object[] unavailableByWarehouse { get; set; }
        public string itemSupplierDirectShipOnly { get; set; }
        public string itemMfgWarranty { get; set; }
        public string itemThirdPartyItem { get; set; }
        public string itemConsumerAssembly { get; set; }
        public string itemScene7ImageSet { get; set; }
        public string itemRollOverimage { get; set; }
        public string itemKnockout { get; set; }
        public string itemColorSwatch { get; set; }
        public string itemDimensionSketch { get; set; }
        public string itemAssemblyInstructionsPublic { get; set; }
        public string[] itemIntendedRoom { get; set; }
        public string itemClass { get; set; }
        public string itemClassKey { get; set; }
        public bool has360Spin { get; set; }
        public string defaultNavigableCategory { get; set; }
        public bool isItemConsumerChoice { get; set; }
        public string seriesName { get; set; }
        public string alternateDescription3 { get; set; }
        public Priceinfo[] priceInfo { get; set; }
        public ProductavailabilityinfoDirect [] productAvailabilityInfo { get; set; }
        public Tagsinfo tagsInfo { get; set; }
        public string itemType { get; set; }
        public Variantitem[] variantItems { get; set; }
        public Masterproduct[] masterProducts { get; set; }
        public Itemcomponentquantity[] itemComponentQuantities { get; set; }
        public string seriesShowroom { get; set; }
        public Catalogsheet[] catalogSheets { get; set; }
        public Controllediteminformation controlledItemInformation { get; set; }
        public string[] publishFlags { get; set; }
        public string features { get; set; }
        public string upc { get; set; }
        public string itemATPSeries { get; set; }
        public string itemImportDomestic { get; set; }
        public string itemImportDomesticKey { get; set; }
        public Constructionlisting constructionListing { get; set; }
        public string image { get; set; }
        public string seriesFeatures { get; set; }
        public string exclusiveComment { get; set; }
        public string itemExclusiveComment { get; set; }
        public string itemAmazonManufacturerName { get; set; }
        public string itemIntroductionImage { get; set; }
        public string itemAssemblyVideoKey2 { get; set; }
        public string itemAssemblyVideoKey1 { get; set; }
        public string itemAssemblyVideoKey3 { get; set; }
    }

    

    

    public class Constructionlisting
    {
        public string environmentCode { get; set; }
        public int looseSeatCushionQty { get; set; }
        public int backCushionCasingQty { get; set; }
        public int otherPillowsQty { get; set; }
        public bool isTightSeat { get; set; }
        public bool isTightBack { get; set; }
    }

     
 

   

    public class Priceinfo
    {
        public float itemPrice { get; set; }
        public string itemNumber { get; set; }
        public float itemOldPrice { get; set; }
        public string warehouse { get; set; }
        public string warehouseDescription { get; set; }
        public string originalWarehouse { get; set; }
        public string originalWarehouseDescription { get; set; }
    }

    public class Productavailabilityinfo
    {
        public DateTime? firstDate { get; set; }

        public int firstDateQty { get; set; }
        public string itemNumber { get; set; }
        public string warehouse { get; set; }
        public bool isOutOfStock { get; set; }
        public bool unavailable { get; set; }
    }

    public class Variantitem
    {
        public string sku { get; set; }
        public string color { get; set; }
        public string itemStatus { get; set; }
        public string itemColorImage { get; set; }
        public string itemScene7ImageSet { get; set; }
        public string itemRollOverimage { get; set; }
        public string itemKnockout { get; set; }
        public string itemColorSwatch { get; set; }
        public bool isItemConsumerChoice { get; set; }
        public string[] variantTypes { get; set; }
        public Priceinfo1[] priceInfo { get; set; }
        public string[] masterIdList { get; set; }
        public string[] unavailableByWarehouse { get; set; }
        public Itemcomponentquantitylist[] itemComponentQuantityList { get; set; }
    }

    public class Priceinfo1
    {
        public float itemPrice { get; set; }
        public string itemNumber { get; set; }
        public float itemOldPrice { get; set; }
        public string warehouse { get; set; }
        public string warehouseDescription { get; set; }
        public string originalWarehouse { get; set; }
        public string originalWarehouseDescription { get; set; }
    }

    public class Itemcomponentquantitylist
    {
        public string sku { get; set; }
        public int quantity { get; set; }
        public string type { get; set; }
    }

    public class Masterproduct
    {
        public string masterId { get; set; }
        public string masterVariantDefault { get; set; }
        public string[] masterVariantType { get; set; }
    }

    public class Itemcomponentquantity
    {
        public string sku { get; set; }
        public string quantity { get; set; }
        public string type { get; set; }
        public string description { get; set; }
        public string status { get; set; }
        public Priceinfo2[] priceInfo { get; set; }
    }

    public class Priceinfo2
    {
        public float itemPrice { get; set; }
        public string itemNumber { get; set; }
        public float itemOldPrice { get; set; }
        public string warehouse { get; set; }
        public string warehouseDescription { get; set; }
        public string originalWarehouse { get; set; }
        public string originalWarehouseDescription { get; set; }
    }

    public class Catalogsheet
    {
        public string series { get; set; }
        public string fileName { get; set; }
        public string sheetName { get; set; }
    }












}












