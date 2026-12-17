using Admin.Hosting.Legacy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace Furniture5.Controllers
{
    [Authorize]
    public class MapCategoryController : LegacyController
    {
        // GET: MapCategory
        public ActionResult Index()
        {

            return View();
        }
         [Authorize]
        public ActionResult List(string mode = "")
        {
            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
            if (mode == "coaster")
            {
                return View(db.GetListMapCategoryCoasterDTOCustomer(Code.SSettings.Customer));
            }
            else
            { 
                return View(db.GetListMapCategoryDTO());
               
            }
        }      

        [HttpPost]
         [Authorize]
        public async Task<ActionResult> UpdateCat(int id, string cat, string rules, string checksize, string mode = "")
        {

            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
            if (mode == "coaster")
            {
                await db.MapCategoryUpdateCustomerCoaster(id, cat, rules, Code.SSettings.Customer, checksize == "true");
            }
            else
            {
                await db.MapCategoryUpdate(id, cat, rules, checksize == "true");
            }
            

            return Json("ok");
        }
    }
}