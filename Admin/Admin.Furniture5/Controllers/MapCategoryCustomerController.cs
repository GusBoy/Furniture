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
    public class MapCategoryCustomerController : LegacyController
    {
        // GET: MapCategory
        public ActionResult Index()
        {

            return View("~/Views/MapCategory/Index");
        }
         [Authorize]
        public ActionResult List(string mode = "")
        {
            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
            if (mode == "coaster")
            {
                return View("~/Views/MapCategory/List",db.GetListMapCategoryCoasterDTOCustomer(Code.SSettings.Customer));
            }
            else
            {
                return View("List",db.GetListMapCategoryDTOCustomer(Code.SSettings.Customer));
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
                await db.MapCategoryUpdateCustomer(id, cat, rules, Code.SSettings.Customer, checksize == "true");
            }
            

            return Json("ok");
        }
    }
}