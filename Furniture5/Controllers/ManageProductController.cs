using Furniture5.Code;
using Furniture5.Models;
using FurnitureCommon;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Caching;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace Furniture5.Controllers
{
    [Authorize]
    public class ManageProductController : Controller
    {
        private string keyDuplicate = "ManageProductDuplicate" + SSettings.Customer;
        private string keyManage = "ManageProduct" + SSettings.Customer;

        private List<FurnitureCommon.MainProductDirect> ManageProducts
        {
            get
            {


                List<FurnitureCommon.MainProductDirect> manageProduct = null;
                object oManageProduct = MemoryCache.Default.Get(keyManage);
                if (oManageProduct == null)
                {
                    var db = new FurnitureDatabase.FDatabase();

                    manageProduct = db.GetProductsDirectDateAvailableCustomer(customer: SSettings.Customer, SSettings.IgnoreSKUs, null, checkDateAvail: false);// SSettings.IgnoreCategoriesExport

                    manageProduct = new GroupProducts().FillSingleProduct(manageProduct, ready4Export: false, SSettings.IgnoreCategories);

                    MemoryCache.Default.AddOrGetExisting(keyManage, manageProduct, DateTime.Now.AddHours(1));
                }
                else
                {
                    manageProduct = oManageProduct as List<FurnitureCommon.MainProductDirect>;
                }

                return manageProduct;
            }

        }

        // GET: ManageProduct
        [Authorize]
        public ActionResult Duplicate()
        {


            object omainsDuplicate = MemoryCache.Default.Get(keyDuplicate);

            List<GroupMainProductDirect> listGroup = new List<GroupMainProductDirect>();

            if (omainsDuplicate == null)
            {

                var mainsErrors = ManageProducts;

                foreach (var m in mainsErrors)
                {
                    // m.Info.statusCode = m.Info.ProductName;
                    m.Info.ProductName = FurnitureCommon.Utils.CreateProductName4Export(m);
                }

                List<MainProductDirect> mainsWithErrors = mainsErrors.FindAll(f => f.Info.SyncError != null && f.Info.SyncError.StartsWith("HttpStatus:409 The product name is a duplicate"));

                var groupsByName = mainsWithErrors.GroupBy(m => m.Info.ProductName).ToList();

                foreach (var f in groupsByName)
                {
                    listGroup.Add(new GroupMainProductDirect() { Description = f.Key, Entities = f.ToList() });
                }


                listGroup = listGroup.OrderBy(p => p.Description).ToList();
                MemoryCache.Default.AddOrGetExisting(keyDuplicate, listGroup, DateTime.Now.AddHours(1));


            }
            else
            {
                listGroup = omainsDuplicate as List<GroupMainProductDirect>;
            }

            var pv = new PageViewModel(listGroup.Count, 0, 99999);

            var model = new GroupMainProductDirectListViewModel
            {
                EntityList = listGroup,
                PageViewModel = pv
            };


            return View(model);
        }



        [HttpPost]
        [Authorize]
        public async Task<ActionResult> UpdateProdName(string id, string prodname)
        {

            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
            await db.ProductNameCustomUpdateCustomer(id, prodname, SSettings.Customer);

            object omains = MemoryCache.Default.Get(keyDuplicate);
            if (omains != null)
            {
                List<GroupMainProductDirect> mains1 = omains as List<GroupMainProductDirect>;


                foreach (var m in mains1)
                {
                    var p = m.Entities.FirstOrDefault(mm => mm.Info.sku == id);
                    if (p != null)
                    {
                        p.Info.ProductNameCustom = prodname;
                        break;
                    }

                }
            }

            var founds = ManageProducts.FindAll(c => (c.Info.ProductName == prodname || c.Info.ProductNameCustom == prodname) && c.Info.sku != id);
            if (founds != null && founds.Count > 0)
            {
                List<string> skus = new List<string>();
                foreach (var f in founds)
                {
                    skus.Add(f.Info.sku);
                }

                return Json(new { Message = "Error", Error = "The products with the same name:" + String.Join(",", skus) });
            }


            return Json(new { Message = "Saved", Error = "" });
        }

        // GET: ManageProduct
        [Authorize]
        public ActionResult DifferentProducts()
        {
            var viewModel = new CompareProductViewModel()
            {
                ProductsWithDifferentPrice = new List<ComparedProductResult>()
            };
            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
            var productsAllAPI = db.GetProductAllApi().ToList();
            var productsAllDirect = db.GetProductAll().ToList();

            foreach (var prodAPI in productsAllAPI)
            {
                if (prodAPI.Status != "Current" && prodAPI.Status != "New")
                {
                    continue;
                }

                var prodDirect = productsAllDirect.FirstOrDefault(x => x.Sku == prodAPI.Sku);
                if (prodDirect != null)
                {
                    double priceAPI = 0;
                    double priceDirect = 0;
                    var jsonProdAPI = Newtonsoft.Json.Linq.JObject.Parse(prodAPI.Data);
                    if (jsonProdAPI["AllPrice"] != null && jsonProdAPI["AllPrice"]["basePrice"] != null)
                    {
                        priceAPI = double.Parse(jsonProdAPI["AllPrice"]["basePrice"].ToString());
                    }
                    var jsonProdDirect = Newtonsoft.Json.Linq.JObject.Parse(prodDirect.FullData);
                    if (jsonProdDirect["priceInfo"] != null && jsonProdDirect["priceInfo"].FirstOrDefault() != null
                        && jsonProdDirect["priceInfo"].FirstOrDefault()["itemPrice"] != null)
                    {

                        priceDirect = double.Parse(jsonProdDirect["priceInfo"].FirstOrDefault()["itemPrice"].ToString());
                    }

                    if (priceDirect != priceAPI)
                    {
                        viewModel.ProductsWithDifferentPrice.Add(
                            new ComparedProductResult() { Sku = prodAPI.Sku, ComplexSku = prodAPI.ComplexSku, PriceAPI = priceAPI, ProductName = jsonProdDirect["friendlyDescription"] + "", PriceDirect = priceDirect }
                            );

                    }

                }
            }

            return View(viewModel);
        }

        [Authorize]
        public ActionResult CoasterProducts(string mode = "")
        {
            var viewModel = new CoasterProductListViewModel()
            {
                Products = new List<CoasterProductView>(),
                CountOfProductsWithoutImage = 0,
                CountOfProductsOutOfStock = 0,
                CountOfProductsWithoutDescription = 0
            };
            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
            var productsAllAPI = db.GetCoasterProductAllOrderedByGroupNumber(SSettings.Customer).ToList();
            viewModel.CountOfAllProducts = productsAllAPI.Count;

            foreach (var prodAPI in productsAllAPI)
            {
                var prodView = new CoasterProductView() { Product = prodAPI, ImageURLs = new List<string>() };
                var prodFromJson = JsonConvert.DeserializeObject<CoasterProductAPI>(prodAPI.FullData);
                prodView.Description = prodFromJson.Description;
                if (!string.IsNullOrEmpty(prodView.Product.Dimensions))
                {                 
                    prodView.Description += "<b>Dimensions:</b> " + prodView.Product.Dimensions;
                }                
                prodView.Description += "<table><tr>";
                if (prodFromJson.MeasurementList != null && prodFromJson.MeasurementList.Count > 0)
                {
                    prodView.Description += "<td><b>Measurement list:</b> <ul>";
                    foreach (var field in prodFromJson.MeasurementList)
                    {
                        prodView.Description += "<li>" + field.PieceName + ": ";
                        if (field.Diameter > 0)
                        {
                            prodView.Description += field.Diameter + "D x ";
                        }
                        prodView.Description += field.Height + "H x "+field.Weight + "lbl";
                        prodView.Description += "</li>";
                    }
                    prodView.Description += "</ul></td>";
                }
                if (prodFromJson.AdditionalFieldList!=null && prodFromJson.AdditionalFieldList.Count > 0)
                {
                    prodView.Description += "<td><b>Additional fields:</b> <ul>";
                    foreach(var field in prodFromJson.AdditionalFieldList)
                    {
                        prodView.Description += "<li>" + field.Field + ": " + field.Value + "</li>";
                    }
                    prodView.Description += "</ul></td>";
                }
                if (prodFromJson.MaterialList != null && prodFromJson.MaterialList.Count > 0)
                {
                    prodView.Description += "<td><b>Materials:</b> <ul>";
                    foreach (var material in prodFromJson.MaterialList)
                    {
                        prodView.Description += "<li>" + material.Field + ": " + material.Value + "</li>";
                    }
                    prodView.Description += "</ul></td>";
                }
                prodView.Description += "</tr></table>";

                prodView.Sku = CoasterProductAPI.SkuPrefix + "-" + prodFromJson.ProductNumber;
                if (!string.IsNullOrEmpty(prodFromJson.PictureFullURLs))
                {
                    foreach (var sImage in prodFromJson.PictureFullURLs.Split(','))
                    {
                        if (string.IsNullOrEmpty(prodView.MainImageURL))
                        {
                            prodView.MainImageURL = sImage;
                        }
                        prodView.ImageURLs.Add(sImage);
                    }
                }
                else
                {
                    viewModel.CountOfProductsWithoutImage++;
                }
                if (prodView.Product.InventoryCount == 0)
                {
                    viewModel.CountOfProductsOutOfStock++;
                }
                if (string.IsNullOrEmpty(prodFromJson.Description))
                {
                    viewModel.CountOfProductsWithoutDescription++;
                }
                switch (mode)
                {
                    case "no_images":
                        if (string.IsNullOrEmpty(prodView.MainImageURL))
                        {
                            viewModel.Products.Add(prodView);
                        }
                        break;
                    case "no_desc":
                        if (string.IsNullOrEmpty(prodFromJson.Description))
                        {
                            viewModel.Products.Add(prodView);
                        }
                        break;
                    case "out_of_stock":
                        if (prodView.Product.InventoryCount == 0)
                        {
                            viewModel.Products.Add(prodView);
                        }
                        break;
                    default: viewModel.Products.Add(prodView); break;
                }

            }

            return View(viewModel);
        }
        [Authorize]
        public ActionResult JsonForCoasterProducts(string productNumber)
        {            
            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                        
            return View(JsonConvert.DeserializeObject<CoasterProductAPI>(db.GetCoasterProductByNumber(productNumber).FullData));                
        }

        [Authorize]
        public ActionResult CoasterAdditionalFieldsList()
        {
            var viewModel = new CoasterAdditionalFieldsListViewModel()
            {
               CountOfProductsWith  = 0,
               List = new Dictionary<string, string>()
            };
            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
            var productsAllAPI = db.GetCoasterProductAllOrderedByGroupNumber(SSettings.Customer).ToList();

            foreach (var prodAPI in productsAllAPI)
            {
                var prodView = new CoasterProductView() { Product = prodAPI, ImageURLs = new List<string>() };
                var prodFromJson = JsonConvert.DeserializeObject<CoasterProductAPI>(prodAPI.FullData);
                if(prodFromJson.AdditionalFieldList!=null && prodFromJson.AdditionalFieldList.Count > 0)
                {
                    viewModel.CountOfProductsWith++;
                    foreach (var field in prodFromJson.AdditionalFieldList)
                    {                        
                        if (!viewModel.List.ContainsKey(field.Field))
                        {
                            viewModel.List.Add(field.Field, field.Value);
                        }
                        else
                        {
                            if (!viewModel.List[field.Field].Contains(field.Value))
                            {
                                viewModel.List[field.Field] += ", " + field.Value;
                            }
                        }
                    }
                }
            }
            viewModel.List = viewModel.List.OrderBy(x => x.Key).ToDictionary(t => t.Key, t => t.Value);
            return View(viewModel);
        }
    }
}