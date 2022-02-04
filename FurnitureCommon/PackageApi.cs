using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{
 
    public class PackageApi
    {
        public string sku { get; set; }
        public string itemStatus { get; set; }
        public string color { get; set; }
        public string itemKnockout { get; set; }
        public string itemScene7ImageSet { get; set; }
        public string itemRollOverimage { get; set; }
        public bool isMainVariant { get; set; }
        public object[] masterVariantTypes { get; set; }
        public object[] variantItems { get; set; }
        public PriceinfoDirect [] priceInfo { get; set; }
        public ProductavailabilityinfoDirect[] productAvailabilityInfo { get; set; }
        public string seriesName { get; set; }
        public string alternateDescription3 { get; set; }
        public bool isItemConsumerChoice { get; set; }
        public bool isExpressShip { get; set; }
        public Tagsinfo tagsInfo { get; set; }
        public string itemType { get; set; }
        public bool is3DView { get; set; }
        public int diningChairCartonQty { get; set; }
        public string packageHero { get; set; }
        public string packageItemQuantity { get; set; }
        public bool isCommodity { get; set; }
        public bool isExclusive { get; set; }
        public Packageitemquantitylist[] packageItemQuantityList { get; set; }
        public object[] itemComponentQuantityList { get; set; }
        public Controllediteminformation controlledItemInformation { get; set; }
    }

     
    
 
}
