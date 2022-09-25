using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{

    public class GroupPackageList
    {
        public string SeriesId { get; set; }
        public PackageApiFull[] entities { get; set; }
    }

    public class PackageList
    {
        public Link[] links { get; set; }
        public Metadata metadata { get; set; }
        public PackageApiPaged[] entities { get; set; }
    }


    public class PackageApiPaged
    {
        public string detailedDescription { get; set; }

        /// <summary>
        /// sku
        /// </summary>
        public string id { get; set; }
        public bool isExpressShip { get; set; }
        public string[] packageDetails { get; set; }
        public string packageKnockout { get; set; }
        public string packageCode { get; set; }
        public string packageColor { get; set; }
        public string packageItemQuantity { get; set; }
        public Packageitemquantitylist[] packageItemQuantityList { get; set; }
        public string packageName { get; set; }
        public string alternatePackageName { get; set; }
        public string packageSeries { get; set; }
        public string packageUOM { get; set; }
        public string retailType { get; set; }
        public string rolloverImage { get; set; }
        public string salesCategoryCode { get; set; }
        public Scene7imageset[] scene7ImageSet { get; set; }
        public string status { get; set; }
        public string wholesaleId { get; set; }
        public string[] lastModifiedFields { get; set; }
        public DateTime lastModifiedDateTime { get; set; }
        public string[] navigableCategories { get; set; }
        public string alternateDescription1 { get; set; }
        public string totalAssemblyTime { get; set; }
        public bool isConsumerChoice { get; set; }
        public string[] unavailableByWarehouse { get; set; }

        public ExtPriceProductAPI AllPrice { get; set; }

    }
    public class Scene7imageset
    {
        public string href { get; set; }
    }


   


}
