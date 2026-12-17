using Admin.Hosting.Legacy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Furniture5.Code;
using Furniture5.Models;
using FurnitureCommon;
using FurnitureDatabase.Model;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Caching;
using System.Text;
using System.Threading.Tasks;
namespace Furniture5.Controllers
{
    [Authorize]
    public class ManageProductController : LegacyController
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
                 
                    manageProduct = db.GetProductsDirectDateAvailable(SSettings.IgnoreSKUs, null, checkDateAvail: false);// SSettings.IgnoreCategoriesExport

                    manageProduct = new GroupProducts().FillSingleProduct(manageProduct, ready4Export: false, SSettings.IgnoreCategories);

                    Dictionary<string, List<string> > dicProdNames = new Dictionary<string, List<string>>();
                    
                    for (int i = 0; i < manageProduct.Count; i++)
                    {
                        string prodName = String.IsNullOrEmpty(manageProduct[i].Info.ProductNameCustom) ? FurnitureCommon.Utils.CreateProductName4Export(manageProduct[i]) : manageProduct[i].Info.ProductNameCustom;

                        if (dicProdNames.ContainsKey(prodName))
                        {
                           // prodName += (" " + manageProduct[i].Info.ComplexSku);
                           // manageProduct[i].Info.IsDuplicatedName = true;
                            dicProdNames[prodName].Add(manageProduct[i].Info.ComplexSku);
                        }
                        else
                        {
                            dicProdNames.Add(prodName, new List<string>() { manageProduct[i].Info.ComplexSku  }) ;
                        }
                        manageProduct[i].Info.ProductName = prodName;
                    }

                     foreach( var rv in  dicProdNames.Values)
                    {
                        if(rv.Count>1)
                        {
                            var duplicates = manageProduct.FindAll(pr => rv.Contains(pr.Info.ComplexSku));
                                duplicates.ForEach(c => c.Info.IsDuplicatedName = true);
                        }
                    }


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

                //foreach (var m in mainsErrors)
                //{
                //    // m.Info.statusCode = m.Info.ProductName;
                //    m.Info.ProductName = FurnitureCommon.Utils.CreateProductName4Export(m);
                //}

                List<MainProductDirect> mainsWithErrors = mainsErrors.FindAll(f => f.Info.IsDuplicatedName);
                    //mainsErrors.FindAll(f => f.Info.SyncError != null && f.Info.SyncError.StartsWith("HttpStatus:409 The product name is a duplicate"));

                var groupsByName = mainsWithErrors.GroupBy(m => m.Info.ProductName).ToList();

                foreach (var f in groupsByName.OrderByDescending(c=>c.Count()))
                {
                    listGroup.Add(new GroupMainProductDirect() { Description = f.Key, Entities = f.ToList() });
                }


              //  listGroup = listGroup.OrderBy(p => p.Description).ToList();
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
            await db.ProductNameCustomUpdate(id, prodname);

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
                        p.Info.IsDuplicatedName = false;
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
        public async Task<int> UpdateCoasterProductName(string sku, string newName)
        {
            var retVal = await (new FurnitureDatabase.FDatabase()).UpdateCoasterDuplicatedProductName(sku, newName);
            return retVal;
        }

            [Authorize]
        public async Task<ActionResult> CoasterProducts(string mode = "")
        {
            var viewModel = new CoasterProductListViewModel()
            {
                Products = new List<CoasterProductProcessed>(),
                CountOfProductsWithoutImage = 0,
                CountOfProductsOutOfStock = 0,
                CountOfProductsWithoutDescription = 0
            };
            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

            if (mode == "duplicated")
            {
                await db.CoasterMarkDuplicatedNames();
            }

            List<CoasterProductImportedDTO> productsAllAPI = null;
            if (mode == "duplicated")
            {
                productsAllAPI = db.GetCoasterProductDuplicated(SSettings.Customer).ToList();
            }
            else
            {
                productsAllAPI = db.GetCoasterProductAllOrderedBy(SSettings.Customer, "fieldForGrouping").ToList();
            }
            
            viewModel.CountOfAllProducts = productsAllAPI.Count;
            StringBuilder log = new StringBuilder();
            // check description and price and 
            foreach (var prodAPI in productsAllAPI)
            {
                var prodView = db.GetProcessedCoasterProduct(prodAPI, log);

                if (string.IsNullOrEmpty(prodView.MainImageURL))
                {
                    viewModel.CountOfProductsWithoutImage++;
                }
                if (prodView.ProductFromAPI.BoxWeight<=0)
                {
                    viewModel.CountOfProductsWithoutWeight++;
                }
                
                if (prodView.Product.InventoryCount == 0)
                {
                    viewModel.CountOfProductsOutOfStock++;
                }
                switch (mode)
                {
                    case "no_images":
                        if (string.IsNullOrEmpty(prodView.MainImageURL))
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
                    case "no_weight":
                        if (prodView.ProductFromAPI.BoxWeight <= 0)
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
            var productsAllAPI = db.GetCoasterProductAll(SSettings.Customer).ToList();
            StringBuilder log = new StringBuilder();
            foreach (var prodAPI in productsAllAPI)
            {
                var prodView = db.GetProcessedCoasterProduct(prodAPI,  log);
                if(prodView.AdditionalFieldList!=null && prodView.AdditionalFieldList.Count > 0)
                {
                    viewModel.CountOfProductsWith++;
                    foreach (var field in prodView.AdditionalFieldList)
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