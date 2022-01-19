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
using CsvHelper.Configuration;
using System.Globalization;
using CsvHelper;
using Furniture5.Code;
using System.Threading.Tasks;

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
        public ActionResult EntityListDetailsWondersignSerialId(int id)
        {
            object ob = Session["prodswondersignserial"];

            if (ob == null)
            {
                EntityWondersignBySerialId();
                Session["prodswondersignserial"] = ob;
            }

            var prods = ob as List<WondersignData>;


            var prod = prods.FirstOrDefault(c => c.cnt == id);


            return View("~/Views/HOME/EntityListDetailsWondersign.cshtml", prod);
        }
        public ActionResult EntityListDetailsWondersign(string id)
        {
            object ob = Session["prodswondersign"];

            if (ob == null)
            {
                EntityWondersignBySerialIdAndTypeProduct();
                Session["prodswondersign"] = ob;
            }

            var prods = ob as List<WondersignData>;
            id = id.Replace("-", "/");

            var prod = prods.FirstOrDefault(c => c.sku == id);


            return View("~/Views/HOME/EntityListDetailsWondersign.cshtml", prod);
        }
        public ActionResult EntityWondersignBySerialIdAndTypeProduct(string id = "")
        {
            ViewBag.id = id;

            var configCSV = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                PrepareHeaderForMatch = args => args.Header.ToLower(),
            };

            List<WondersignData> wList = new List<WondersignData>();
            #region LoadData
            string appdatafolder = Path.Combine(HttpContext.Request.PhysicalApplicationPath, "App_Data");

            using (var reader = new StreamReader(appdatafolder + @"\Output.csv"))
            using (var csv = new CsvReader(reader, configCSV))
            {
                csv.Context.RegisterClassMap<WondersignDataMap>();

                var records = csv.GetRecords<WondersignData>();

                foreach (var r in records)
                {
                    wList.Add(r);
                }
            }
            #endregion

            List<MainWondersign> mains = new List<MainWondersign>();
            WondersignData prev = null;
            foreach (var ent in wList)
            {
                // 
                //if (ent.status.Contains("Discontinued")) continue;
                if (ent.brand == null) { ent.brand = ""; }

                if (prev == null)
                {
                    var m = new MainWondersign();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;

                    continue;
                }

                bool conditionCheck = false;

              
                conditionCheck = prev.SerialId.ToLower() == ent.SerialId.ToLower() && prev.productType == ent.productType;



                if (conditionCheck)
                {
                    var last = mains.Last();
                    if (last.Entities.FirstOrDefault(s => s.sku == ent.sku) == null)
                    {
                        last.Entities.Add(ent);
                    }

                }
                else
                {
                    var m = new MainWondersign();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;
                }
            }

            var pv = new PageViewModel(mains.Count, 0, 99999);

            var model = new EntityListWondersignViewModel
            {
                EntityList = mains,
                PageViewModel = pv
            };

            Session["prodswondersign"] = wList;

            return View(model);
        }
        public ActionResult EntityWondersignBySerialId(string id = "")
        {
            ViewBag.id = id;

            var configCSV = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                PrepareHeaderForMatch = args => args.Header.ToLower(),
            };

            List<WondersignData> wList = new List<WondersignData>();
            #region LoadData
            string appdatafolder = Path.Combine(HttpContext.Request.PhysicalApplicationPath, "App_Data");

            using (var reader = new StreamReader(appdatafolder + @"\OutputSerialId.csv"))
            using (var csv = new CsvReader(reader, configCSV))
            {
                csv.Context.RegisterClassMap<WondersignDataMap>();

                var records = csv.GetRecords<WondersignData>();
                int i = 0;
                foreach (var r in records)
                {
                    r.cnt = i++;

                    wList.Add(r);
                }
            }
            #endregion

            List<MainWondersign> mains = new List<MainWondersign>();
            WondersignData prev = null;
            foreach (var ent in wList)
            {
                // 
                //if (ent.status.Contains("Discontinued")) continue;
                if (ent.brand == null) { ent.brand = ""; }

                if (prev == null)
                {
                    var m = new MainWondersign();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;

                    continue;
                }

                bool conditionCheck = false;// prev.SerialId.ToLower() == ent.SerialId.ToLower();


                //conditionCheck = prev.SerialId.ToLower() == ent.SerialId.ToLower() && prev.productType == ent.productType;
                conditionCheck = prev.SerialId.ToLower() == ent.SerialId.ToLower();


                if (conditionCheck)
                {
                    var last = mains.Last();
                    if (last.Entities.FirstOrDefault(s => s.sku == ent.sku) == null)
                    {
                        last.Entities.Add(ent);
                    }

                }
                else
                {
                    var m = new MainWondersign();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;
                }
            }

            var pv = new PageViewModel(mains.Count, 0, 99999);

            var model = new EntityListWondersignViewModel
            {
                EntityList = mains,
                PageViewModel = pv
            };

            Session["prodswondersignserial"] = wList;

            return View(model);
        }


        public ActionResult EntityBySerial(string id ="")
        {
            ViewBag.id = id;

            List<AshleyApi.ProductAPI> listEntity = LoadItemsProductAPI();

            listEntity = listEntity.OrderBy(x => x.seriesId).ThenBy(x=>x.itemClass).ToList();

            List<MainEntity> mains = new List<MainEntity>();

            AshleyApi.ProductAPI prev = null;
            foreach (var ent in listEntity)
            {
                
                // 
                //if (ent.status.Contains("Discontinued")) continue;
                if (ent.brandName == null) { ent.brandName = ""; }

                if (prev == null)
                {
                    var m = new MainEntity();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;

                    continue;
                }

                bool conditionCheck = prev.seriesId.ToLower() == ent.seriesId.ToLower();

                if (id == "itemClass")
                {
                    conditionCheck = prev.seriesId.ToLower() == ent.seriesId.ToLower() && prev.itemClass == ent.itemClass;
                }

                if (conditionCheck )
                {
                    var last = mains.Last();
                    if (last.Entities.FirstOrDefault(s => s.sku == ent.sku) == null)
                    {
                        last.Entities.Add(ent);
                    }

                }
                else
                {
                    var m = new MainEntity();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;
                }
            }

            var pv = new PageViewModel(mains.Count, 0, 99999);

            var model = new EntityListViewModel
            {
                EntityList = mains,
                PageViewModel = pv
            };

            Session["prodsSerial"] = listEntity;


            return View(model);
        }


        public ActionResult EntityList(int id = 0)
        {

            //List<Entity> listEntity = LoadItems();

            //var sortEntites = listEntity.OrderBy(x => x.itemName).ThenBy(b => b.brandName).ToList();


            //List<MainEntity> mains = new List<MainEntity>();

            //Entity prev = null;
            //foreach (var ent in sortEntites)
            //{
            //    //if (ent.status.Contains("Discontinued")) continue;
            //    if (ent.brandName == null) { ent.brandName = ""; }

            //    if (prev == null)
            //    {
            //        var m = new MainEntity();
            //        m.Info = ent;
            //        m.Entities.Add(ent);
            //        mains.Add(m);
            //        prev = ent;

            //        continue;
            //    }
            //    //
            //    if (prev.itemName.ToLower() == ent.itemName.ToLower() && prev.brandName.ToLower() == ent.brandName.ToLower())
            //    {
            //        var last = mains.Last();
            //        if (last.Entities.FirstOrDefault(s => s.sku == ent.sku) == null)
            //        {
            //            last.Entities.Add(ent);
            //        }

            //    }
            //    else
            //    {
            //        var m = new MainEntity();
            //        m.Info = ent;
            //        m.Entities.Add(ent);
            //        mains.Add(m);
            //        prev = ent;
            //    }
            //}

            //var pv = new PageViewModel(mains.Count, id, 99999);

            //var model = new EntityListViewModel
            //{
            //    EntityList = mains,
            //    PageViewModel = pv
            //};

            //Session["prods"] = sortEntites;


            //return View(model);
            return View();
        }

        private List<AshleyApi.ProductDirect> LoadItemsProductDirect()
        {
             
            List<AshleyApi.ProductDirect> listSaved = null;
            object olistSaved = MemoryCache.Default.Get("LoadItemsProductDirect");
            if (olistSaved == null)
            {
                List<AshleyApi.ProductDirect> prodDetailList = new List<AshleyApi.ProductDirect>();

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

                var prodsDTO = db.GetProductFullDataAllDirect();
                int cnt = 0;
                foreach (var prod in prodsDTO)
                {
                    if (prod.FullData != null)
                    {
                        var prodFull = AshleyApi.AshleyApiClient.Deserialize<AshleyApi.ProductDirect>(prod.FullData);
                        
                        if (prodFull.statusCode == "N" || prodFull.statusCode == "C")
                        {
                            prodFull.Cnt = cnt;
                            prodDetailList.Add(prodFull);
                            cnt++;
                        }

                    }
                }

                MemoryCache.Default.AddOrGetExisting("LoadItemsProductDirect", prodDetailList, DateTime.Now.AddMinutes(60));
                listSaved = prodDetailList;
            }
            else
            {
                listSaved = olistSaved as List<AshleyApi.ProductDirect>;
            }


            return listSaved;
        }

        private List<AshleyApi.ProductAPI> LoadItemsProductAPI()
        {

            
           

            List<AshleyApi.ProductAPI> listSaved = null;
            object olistSaved = MemoryCache.Default.Get("LoadItemsProductAPI");
            if (olistSaved == null)
            {
                List<AshleyApi.ProductAPI> prodDetailList = new List<AshleyApi.ProductAPI>();

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

                var prodsDTO = db.GetProductAllApi();

                foreach (var prod in prodsDTO)
                {
                    if (prod.FullData != null)
                    {
                        var prodFull = AshleyApi.AshleyApiClient.Deserialize<AshleyApi.ProductAPI>(prod.FullData);
                        if (prodFull.status == "New" || prodFull.status == "Current")
                        {
                            prodDetailList.Add(prodFull);
                        }

                    }
                }

                MemoryCache.Default.AddOrGetExisting("LoadItemsProductAPI", prodDetailList, DateTime.Now.AddMinutes(60));
                listSaved = prodDetailList;
            }
            else
            {
                listSaved = olistSaved as List<AshleyApi.ProductAPI>;
            }


            return listSaved;
        }
        private  List<Entity> LoadItems()
        {
       
           
            List<Entity> listEntity = new List<Entity>();
            string path = SSettings.Path;


            string[] filePaths = Directory.GetFiles(path, "*.json").OrderBy(c => c).ToArray();

            foreach (var file in filePaths)
            {
                using (StreamReader fs = System.IO.File.OpenText(file))
                {
                    string jsdata = fs.ReadToEnd();

                    EntityList elist = JsonConvert.DeserializeObject<EntityList>(jsdata);

                    listEntity.AddRange(elist.entities);
                }
            }

            return listEntity;
        }

        public ActionResult EntityListDetailsSerial(int id)
        {
            var prods = LoadItemsProductAPI();

            
            return View("~/Views/HOME/EntityProductsApiDetails.cshtml", prods[id]);
        }

        public ActionResult EntityListDetails(string id )
        {
            object ob = Session["prods"];

            if(ob==null)
            {
                ob = LoadItems();
                Session["prods"] = ob;
            }

            var prods  = ob as List<Entity>;

            var prod = prods.FirstOrDefault(c => c.sku == id);
           

            return View(prod);
        }

        public async Task<ActionResult> EntitySeriesAsync(string id = "")
        {
            List<AshleyApi.SeriesEntity> listSaved = null;
            object olistSaved = MemoryCache.Default.Get("EntitySeriesAsync");
            if (olistSaved == null)
            {
                List<AshleyApi.SeriesEntity> seriesList = new List<AshleyApi.SeriesEntity>();
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.BaseUrl, SSettings.Customer, SSettings.ClientId, SSettings.UserPassword, SSettings.DirectApiClientId, SSettings.DirectApiKey))
                {
                    AshleyApi.SeriesList series = await api.GetSeriesAllAsync(1, 100);
                    if (series != null && series.entities != null)
                    {
                        seriesList.AddRange(series.entities);
                        int pageCount = Convert.ToInt32(Math.Ceiling(series.metadata.totalRecords / 100.0));
                         
                        for (int i = 2; i <=pageCount;i++)
                        {
                            series = await api.GetSeriesAllAsync(i, 100);
                            seriesList.AddRange(series.entities);
                        }
                    }
                }
                MemoryCache.Default.AddOrGetExisting("EntitySeriesAsync", seriesList, DateTime.Now.AddMinutes(60));
                listSaved = seriesList;
            }
            else
            {
                listSaved = olistSaved as List<AshleyApi.SeriesEntity>;
            }

             
             
            return View(listSaved);
        }

        public ActionResult EntityDirect(string id)
        {
            AshleyApi.ProductDirect prod = null;
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.BaseUrl,SSettings.Customer,SSettings.ClientId,SSettings.UserPassword,SSettings.DirectApiClientId,SSettings.DirectApiKey))
            {

                prod = api.GetProductDetailsDirect(id);


            }

            return View(prod);
        }

        public ActionResult EntityProductDirectDetails(int id)
        {
            List<AshleyApi.ProductDirect> listSaved = LoadItemsProductDirect();

            return View(listSaved[id]);
        }



        public  ActionResult EntityProductDirect(string id  )
        {
            
            List<AshleyApi.ProductDirect> listSaved = LoadItemsProductDirect();


            List<MainProductDirect> mains = new List<MainProductDirect>();
            AshleyApi.ProductDirect prev = null;
            foreach (var ent in listSaved)
            {
                if (prev == null)
                {
                   
                    var m = new MainProductDirect();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;

                    continue;
                }

                bool conditionCheck = false;
                if (id == "by3outstock")  //sdelati parameter bez Outstock
                {
                    if( ent.productAvailabilityInfo!=null )
                    {
                        var Avai = ent.productAvailabilityInfo.FirstOrDefault();
                        if(Avai.isOutOfStock==true )
                        {
                            continue;
                        }
                        if (Avai.unavailable == true)
                        {
                            continue;
                        }
                    }

                    if(ent.statusCode!="C")
                    {
                        continue;
                    }

                    var shortPrevSeriaId = prev.seriesID.ToLower().Substring(0, 3);
                    var shorSeriaId = ent.seriesID.ToLower().Substring(0, 3);
                    conditionCheck = shortPrevSeriaId == shorSeriaId; //&& prev.itemClass == ent.itemClass;


                }
                else
                    if (id == "by3")  //sdelati parameter bez Outstock
                {
                    var shortPrevSeriaId = prev.seriesID.ToLower().Substring(0, 3);
                    var shorSeriaId = ent.seriesID.ToLower().Substring(0, 3);

                    conditionCheck = shortPrevSeriaId == shorSeriaId; //&& prev.itemClass == ent.itemClass;
                }
                else
                {
                    conditionCheck = prev.seriesID.ToLower() == ent.seriesID.ToLower() && prev.itemClass == ent.itemClass;
                }


                if (conditionCheck)
                {
                    var last = mains.Last();
                    if (last.Entities.FirstOrDefault(s => s.sku == ent.sku) == null)
                    {
                        last.Entities.Add(ent);
                    }

                }
                else
                {
                    var m = new MainProductDirect();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;
                }
            }

            var pv = new PageViewModel(mains.Count, 0, 99999);

            var model = new ProductDirectListViewModel
            {
                EntityList = mains,
                PageViewModel = pv
            };




            return View(model);
        }


        public ActionResult EntityProductsApi(string id = "")
        {
            List<AshleyApi.ProductAPI> listSaved = LoadItemsProductAPI();


            return View(listSaved);
        }

        public ActionResult EntityProductsApiDetails(int id )
        {
            
             
            var listSaved = LoadItemsProductAPI();

            return View(listSaved[id]);
        }

    }
}