using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using FurnitureWebApp.Models;
using FurnitureWebApp.Code;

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

            var api = new FurnitureAPI();

            EntityList elist = null;



           
               var list = api.GetList(0,300);
                
             




            var pv = new PageViewModel(list.metadata.totalRecords,id ,100);


            var model = new EntityListViewModel
            {
                EntityList = list,
                PageViewModel = pv
            };


            return View(model);
        }

    }
}
