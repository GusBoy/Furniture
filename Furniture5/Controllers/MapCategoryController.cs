using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace Furniture5.Controllers
{
    [Authorize]
    public class MapCategoryController : Controller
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
                return View(db.GetListMapCategoryDTOCustomer(Code.SSettings.Customer));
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