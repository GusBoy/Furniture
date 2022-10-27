using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{
    public class PackageApiFull
    {
        public string sku { get; set; }
        public string id { get; set; }
        public string detailedDescription { get; set; }
        public bool isExpressShip { get; set; }
        public string[] packageDetails { get; set; }
        public string packageKnockout { get; set; }
        public string packageCode { get; set; }
        public string packageColor { get; set; }
        public string packageItemQuantity { get; set; }
        public PackageitemFullquantitylist[] packageItemQuantityList { get; set; }
        public string packageName { get; set; }
        public string alternatePackageName { get; set; }
        public string packageSeries { get; set; }
        public string packageUOM { get; set; }
        public string retailType { get; set; }
        public string rolloverImage { get; set; }
        public string salesCategoryCode { get; set; }
        public string status { get; set; }
        public string wholesaleId { get; set; }
        public string[] lastModifiedFields { get; set; }
        public DateTime lastModifiedDateTime { get; set; }
        public string[] navigableCategories { get; set; }
        public string alternateDescription1 { get; set; }
        public string totalAssemblyTime { get; set; }

        private ExtPriceProductAPI AllPrice{ get; set; }
 
       
        public void SetAllPrice(ExtPriceProductAPI value)
        {
            AllPrice = value;
        }

        
        public   List<string> GetAllSku(PackageitemFullquantitylist[] items, List<string> list)
        {
            foreach(var it in items.OrderBy(c=>c.sku))
            {
                if (it.type != "Kit")
                {
                    list.Add(it.sku);
                }
             
              if(it.includes!=null)
              {
               list = GetAllSku(it.includes,list);
              }
            }
            return list;
        }

    }

    //public class ExtPriceProductAPI
    //{
    //    public string description { get; set; }
    //    public string sku { get; set; }
    //    public string basePrice { get; set; }
    //    public string fobPoint { get; set; }
    //    public string discount { get; set; }
    //    public string dfiDiscount { get; set; }
    //    public string netPriceBeforeFreight { get; set; }
    //    public string freight { get; set; }
    //    public string expressFreight { get; set; }
    //    public string totalNetPrice { get; set; }
    //    public string containerPrice { get; set; }
    //}


    public class PackageitemFullquantitylist
    {
        public PackageitemFullquantitylist[] includes{ get; set; }
        public string sku { get; set; }
        public int quantity { get; set; }
        public string type { get; set; }
    }
}
