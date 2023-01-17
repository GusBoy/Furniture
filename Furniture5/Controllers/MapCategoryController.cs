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
        public ActionResult List()
        {
            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

            return View(db.GetListMapCategoryDTOCustomer(Code.SSettings.Customer));
        }

        [HttpPost]
         [Authorize]
        public async Task<ActionResult> UpdateCat(int id, string cat, string rules, string checksize)
        {

            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

            await db.MapCategoryUpdateCustomer(id, cat, rules,Code.SSettings.Customer, checksize=="true");

            return Json("ok");
        }
    }
}