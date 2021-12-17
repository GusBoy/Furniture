using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using FurnitureWebApp.Models;
using FurnitureWebApp.Code;
using Newtonsoft.Json;

namespace FurnitureWebApp.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult EntityList(int id=0)
        {

            //var api = new FurnitureAPI();

            //EntityList elist = null;

            // var list = api.GetList(0,300);
            string path = @"C:\Projects\orange5\Furniture\Load\bin\Files\";

            List<Entity> list = new List<Entity>();

            for (int i=0;i<34;i++)
            {
                using (StreamReader fs = System.IO.File.OpenText(path + i + ".json"))
                {
                   string jsdata =  fs.ReadToEnd();

                    EntityList elist = JsonConvert.DeserializeObject<EntityList>(jsdata);

                    list.AddRange(elist.entities);
                }
            } 

            var pv = new PageViewModel(list.Count,id ,99999);

            var grouped = list.OrderBy(x=>x.itemName ).ThenBy(b=>b.brandName).ToList();

            var model = new EntityListViewModel
            {
                EntityList = grouped,
                PageViewModel = pv
            };


          

            return View(model);
        }
        

        public IActionResult EntityListDetails(string id = 0)
        {


            return 
        }

    }
}
