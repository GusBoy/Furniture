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
        // GET: ManageProduct
        [Authorize]
        public ActionResult Duplicate()
        {
            
            List<FurnitureCommon.MainProductDirect> mains1 = null;
            object omains = MemoryCache.Default.Get("ManageProduct");

            if (omains == null)
            {
                var db = new FurnitureDatabase.FDatabase();

                mains1 = db.GetProductsDirectDateAvailable(SSettings.IgnoreSKUs, null, checkDateAvail: false);// SSettings.IgnoreCategoriesExport

                mains1 = new GroupProducts().FillSingleProduct(mains1, ready4Export: false, SSettings.IgnoreCategories);
                
                foreach(var m in mains1)
                {
                    //temp long name
                    m.Info.statusCode = m.Info.ProductName;
                    m.Info.ProductName =FurnitureCommon.Utils.CreateProductName4Export(m);
                        
                }

                List<FurnitureCommon.MainProductDirect> mainsWithErrors = mains1.FindAll(f =>f.Info.SyncError!=null && f.Info.SyncError.StartsWith("HttpStatus:409 The product name is a duplicate"));


                foreach (var mainError in mainsWithErrors)
                {
                    var founds = mains1.FindAll(m => m.Info.ProductName == mainError.Info.ProductName && m.Info.sku != mainError.Info.sku);
                    if (founds != null && founds.Count > 0)
                    {
                        mainError.Entities = new List<ProductDirect>();

                        foreach (var f in founds)
                        {
                            mainError.Entities.Add(f.Info);
                        }
                    }
                }
                mains1 =  mainsWithErrors.OrderBy(p=>p.Info.ProductName).ToList();
                MemoryCache.Default.AddOrGetExisting("ManageProduct", mains1, DateTime.Now.AddHours(1));
                
                
            }
            else
            {
                mains1 = omains as List<FurnitureCommon.MainProductDirect>;
            }

             var pv = new PageViewModel(mains1.Count, 0, 99999);

            var model = new ProductDirectListViewModel
            {
                EntityList = mains1,
                PageViewModel = pv
            };
             

            return View(model);
        }



         [HttpPost][Authorize]
        public async Task<ActionResult> UpdateProdName(string id, string prodname)
        {
            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
            await db.ProductNameCustomUpdate(id, prodname);
            return Json("ok");
        }
    }
}