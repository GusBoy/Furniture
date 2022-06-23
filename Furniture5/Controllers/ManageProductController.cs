using Furniture5.Code;
using Furniture5.Models;
using FurnitureCommon;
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

        private List<FurnitureCommon.MainProductDirect> ManageProducts
        {
            get
            {
                List<FurnitureCommon.MainProductDirect> manageProduct = null;
                object oManageProduct = MemoryCache.Default.Get("ManageProduct");
                if (oManageProduct == null)
                {
                    var db = new FurnitureDatabase.FDatabase();
                    manageProduct = db.GetProductsDirectDateAvailable(SSettings.IgnoreSKUs, null, checkDateAvail: false);// SSettings.IgnoreCategoriesExport
                    manageProduct = new GroupProducts().FillSingleProduct(manageProduct, ready4Export: false, SSettings.IgnoreCategories);
                    MemoryCache.Default.AddOrGetExisting("ManageProduct", manageProduct, DateTime.Now.AddHours(1));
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
            
            List<FurnitureCommon.MainProductDirect> mainsErrors = null;
            object omainsDuplicate = MemoryCache.Default.Get("ManageProductDuplicate");
         

            if (omainsDuplicate == null)
            {

                mainsErrors = ManageProducts;
                
                foreach(var m in mainsErrors)
                {
                    //temp long name
                    m.Info.statusCode = m.Info.ProductName;
                    m.Info.ProductName =FurnitureCommon.Utils.CreateProductName4Export(m);
                        
                }

                List<FurnitureCommon.MainProductDirect> mainsWithErrors = mainsErrors.FindAll(f =>f.Info.SyncError!=null && f.Info.SyncError.StartsWith("HttpStatus:409 The product name is a duplicate"));


                foreach (var mainError in mainsWithErrors)
                {
                    var founds = mainsErrors.FindAll(m => m.Info.ProductName == mainError.Info.ProductName && m.Info.sku != mainError.Info.sku);
                    if (founds != null && founds.Count > 0)
                    {
                        mainError.Entities = new List<ProductDirect>();

                        foreach (var f in founds)
                        {
                            mainError.Entities.Add(f.Info);
                        }
                    }
                }

                mainsErrors =  mainsWithErrors.OrderBy(p=>p.Info.ProductName).ToList();
                MemoryCache.Default.AddOrGetExisting("ManageProductDuplicate", mainsErrors, DateTime.Now.AddHours(1));
                
                
            }
            else
            {
                mainsErrors = omainsDuplicate as List<FurnitureCommon.MainProductDirect>;
            }

             var pv = new PageViewModel(mainsErrors.Count, 0, 99999);

            var model = new ProductDirectListViewModel
            {
                EntityList = mainsErrors,
                PageViewModel = pv
            };
             

            return View(model);
        }



         [HttpPost][Authorize]
        public async Task<ActionResult> UpdateProdName(string id, string prodname)
        {
            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
            await db.ProductNameCustomUpdate(id, prodname);

            object omains = MemoryCache.Default.Get("ManageProductDuplicate");
            if (omains != null)
            {
                List<FurnitureCommon.MainProductDirect> mains1  = omains as List<FurnitureCommon.MainProductDirect>;
                var prod = mains1.FirstOrDefault(m => m.Info.sku == id);
                if(prod!=null)
                {
                    prod.Info.ProductNameCustom = prodname;
                }

            }

            var founds = ManageProducts.FindAll(c => (c.Info.ProductName == prodname || c.Info.ProductNameCustom == prodname) && c.Info.sku!=id);
            if(founds!=null && founds.Count>0)
            {
                List<string> skus = new List<string>();
                foreach(var f in founds)
                {
                  
                        skus.Add(f.Info.sku);
                  
                }
                
                return Json(new { Message = "Error", Error = "The products with the same name:"+ String.Join(",", skus) });
            }


            return Json(new { Message="Saved",Error="" });
        }
    }
}