using Furniture5.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Caching;
using System.Runtime.Caching;
using System.Configuration;

namespace Furniture5.Controllers
{
    public class HomeController : Controller
    {
        public ActionResult Index()
        {

            return View();
        }

        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";

            return View();
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";

            return View();
        }

        public ActionResult EntityList(int id = 0)
        {

            string path = ConfigurationManager.AppSettings["Path"]+""; 

            List<Entity> listEntity = new List<Entity>();

            string[] filePaths = Directory.GetFiles(path, "*.json").OrderBy(c => c).ToArray() ;

           foreach(var file in filePaths)
            {
                using (StreamReader fs = System.IO.File.OpenText(file))
                {
                    string jsdata = fs.ReadToEnd();

                    EntityList elist = JsonConvert.DeserializeObject<EntityList>(jsdata);

                    listEntity.AddRange(elist.entities);
                }
            }

            var sortEntites = listEntity.OrderBy(x => x.itemName).ThenBy(b => b.brandName).ToList();


            List<MainEntity> mains = new List<MainEntity>();

            Entity prev = null;
            foreach(var ent in sortEntites)
            {
                //if (ent.status.Contains("Discontinued")) continue;
                if (ent.brandName == null) { ent.brandName = ""; }

                if (prev==null)
                {
                    var m = new MainEntity();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;
                 
                    continue;
                }
                //
                 if ( prev.itemName.ToLower() == ent.itemName.ToLower() && prev.brandName.ToLower() == ent.brandName.ToLower())
                 {
                    var last = mains.Last();
                    if (last.Entities.FirstOrDefault(s => s.sku == ent.sku) == null)
                    {
                        last.Entities.Add(ent);
                    }

                }else
                {
                    var m = new MainEntity();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;
                }
            }



            var pv = new PageViewModel(mains.Count, id, 99999);

           

            var model = new EntityListViewModel
            {
                EntityList = mains,
                PageViewModel = pv
            };

            Session["prods"] = sortEntites;
            

            return View(model);
        }


        public ActionResult EntityListDetails(string id )
        {

            var prods  = Session["prods"] as List<Entity>;

            var prod = prods.FirstOrDefault(c => c.sku == id);
           

            return View(prod);
        }

    }
}