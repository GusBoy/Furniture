using FurnitureDatabase.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace Furniture5.Models
{
    public class InventoryViewModel
    {
        public string CategoryLivel1Id = "0";
        public string SubCategoryListLevel1Id = "0";
        public string SubCategoryListLevel2Id = "0";

        public List<CategoryDTO> Categories = new List<CategoryDTO>();
        public List<Readcrumb> ReadcrumbList = new List<Readcrumb>();
        public List<InventoryModel> ProductInventoryList = new List<InventoryModel>();
        public List<InventoryModel> ProductInventoryListAll = new List<InventoryModel>();
        public List<SelectListItem> CategoryList = new List<SelectListItem>();
        public List<SelectListItem> SubCategoryListLevel1 = new List<SelectListItem>();
        public List<SelectListItem> SubCategoryListLevel2 = new List<SelectListItem>();
    }

    public class Readcrumb
    {
        public string Name = String.Empty;
        public string Link = "/HOME/EntityInventory";
    }
}