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
using FurnitureDatabase.Model;
using FurnitureCommon;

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


        public ActionResult EntityBySerial(string id = "")
        {
            ViewBag.id = id;

            List<FurnitureCommon.ProductAPI> listEntity = LoadItemsProductAPI();

            listEntity = listEntity.OrderBy(x => x.seriesId).ThenBy(x => x.itemClass).ToList();

            List<MainEntity> mains = new List<MainEntity>();

            FurnitureCommon.ProductAPI prev = null;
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

        private List<FurnitureCommon.ProductDirect> LoadItemsProductDirect()
        {

            List<FurnitureCommon.ProductDirect> listSaved = null;
            object olistSaved = MemoryCache.Default.Get("LoadItemsProductDirect");
            if (olistSaved == null)
            {
                List<FurnitureCommon.ProductDirect> prodDetailList = new List<FurnitureCommon.ProductDirect>();

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

                var prodsDTO = db.GetProductFullDataAllDirect();
                int cnt = 0;
                foreach (var prod in prodsDTO)
                {
                    if (prod.FullData != null)
                    {
                        var prodFull = AshleyApi.AshleyApiClient.Deserialize<FurnitureCommon.ProductDirect>(prod.FullData);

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
                listSaved = olistSaved as List<FurnitureCommon.ProductDirect>;
            }


            return listSaved;
        }

        private List<FurnitureCommon.ProductAPI> LoadItemsProductAPI()
        {

            List<FurnitureCommon.ProductAPI> listSaved = null;
            object olistSaved = MemoryCache.Default.Get("LoadItemsProductAPI");
            if (olistSaved == null)
            {
                List<FurnitureCommon.ProductAPI> prodDetailList = new List<FurnitureCommon.ProductAPI>();

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

                var prodsDTO = db.GetProductAllApi();

                foreach (var prod in prodsDTO)
                {
                    if (prod.FullData != null)
                    {
                        var prodFull = AshleyApi.AshleyApiClient.Deserialize<FurnitureCommon.ProductAPI>(prod.FullData);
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
                listSaved = olistSaved as List<FurnitureCommon.ProductAPI>;
            }


            return listSaved;
        }
        private List<Entity> LoadItems()
        {


            List<Entity> listEntity = new List<Entity>();
            string path = SSettings.Path;


            string[] filePaths = Directory.GetFiles(path, "*.json").OrderBy(c => c).ToArray();

            foreach (var file in filePaths)
            {
                using (StreamReader fs = System.IO.File.OpenText(file))
                {
                    string jsdata = fs.ReadToEnd();

                    Models.EntityList elist = JsonConvert.DeserializeObject<Models.EntityList>(jsdata);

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

        public ActionResult EntityListDetails(string id)
        {
            object ob = Session["prods"];

            if (ob == null)
            {
                ob = LoadItems();
                Session["prods"] = ob;
            }

            var prods = ob as List<Entity>;

            var prod = prods.FirstOrDefault(c => c.sku == id);


            return View(prod);
        }

        public async Task<ActionResult> EntitySeriesAsync(string id = "")
        {
            List<FurnitureCommon.SeriesEntity> listSaved = null;
            object olistSaved = MemoryCache.Default.Get("EntitySeriesAsync");
            if (olistSaved == null)
            {
                List<FurnitureCommon.SeriesEntity> seriesList = new List<FurnitureCommon.SeriesEntity>();
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.BaseUrl, SSettings.Customer, SSettings.ClientId, SSettings.UserPassword, SSettings.DirectApiClientId, SSettings.DirectApiKey))
                {
                    FurnitureCommon.SeriesList series = await api.GetSeriesAllAsync(1, 100);
                    if (series != null && series.entities != null)
                    {
                        seriesList.AddRange(series.entities);
                        int pageCount = Convert.ToInt32(Math.Ceiling(series.metadata.totalRecords / 100.0));

                        for (int i = 2; i <= pageCount; i++)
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
                listSaved = olistSaved as List<FurnitureCommon.SeriesEntity>;
            }



            return View(listSaved);
        }

        public ActionResult EntityDirect(string id)
        {
            FurnitureCommon.ProductDirect prod = null;
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.BaseUrl, SSettings.Customer, SSettings.ClientId, SSettings.UserPassword, SSettings.DirectApiClientId, SSettings.DirectApiKey))
            {

                prod = api.GetProductDetailsDirect(id);


            }

            return View(prod);
        }

        public ActionResult EntityProductDirectDetails(string id)
        {
            List<FurnitureCommon.MainProductDirect> mains = null;
            object omains = MemoryCache.Default.Get("EntityProductDirectby3");
            if (omains == null)
            {
                omains = MemoryCache.Default.Get("EntityProductDirectby3outstock");
            }

            if (omains == null)
            {
                mains = new FurnitureDatabase.FDatabase().GetGroupedProductsDirect(id);
            }
            else
            {
                mains = omains as List<FurnitureCommon.MainProductDirect>;
            }
            FurnitureCommon.ProductDirect prod = null;
            foreach (var m in mains)
            {
                prod = m.Entities.FirstOrDefault(p => p.sku == id);
                if (prod != null)
                {
                    break;
                }
            }

            return View(prod);
        }


        private bool? ConditionCheck(string id, FurnitureCommon.ProductDirect ent, FurnitureCommon.ProductDirect prev)
        {
            bool conditionCheck = false;
            if (id == "by3outstock")  //sdelati parameter bez Outstock
            {
                if (ent.productAvailabilityInfo != null)
                {
                    var Avai = ent.productAvailabilityInfo.FirstOrDefault();
                    if (Avai.isOutOfStock == true)
                    {
                        return null;
                    }
                    if (Avai.unavailable == true)
                    {
                        return null;
                    }
                }

                if (ent.statusCode != "C")
                {
                    return null;
                }

                if (prev == null) return true;

                var shortPrevSeriaId = prev.seriesID.ToLower().Substring(0, 3);
                var shorSeriaId = ent.seriesID.ToLower().Substring(0, 3);
                conditionCheck = shortPrevSeriaId == shorSeriaId; //&& prev.itemClass == ent.itemClass;
            }
            else
                if (id == "by3")  //sdelati parameter bez Outstock
            {
                if (prev == null) return true;

                var shortPrevSeriaId = prev.seriesID.ToLower().Substring(0, 3);
                var shorSeriaId = ent.seriesID.ToLower().Substring(0, 3);

                conditionCheck = shortPrevSeriaId == shorSeriaId; //&& prev.itemClass == ent.itemClass;
            }
            else
            {
                if (prev == null) return true;

                conditionCheck = prev.seriesID.ToLower() == ent.seriesID.ToLower() && prev.itemClass == ent.itemClass;
            }

            return conditionCheck;
        }

        public ActionResult EntityProductDirect(string id)
        {
            ViewData["id"] = id;

            List<FurnitureCommon.MainProductDirect> mains = null;
            object omains = MemoryCache.Default.Get("EntityProductDirect" + id);

            if (omains == null)
            {
                mains = new FurnitureDatabase.FDatabase().GetGroupedProductsDirect(id);

                MemoryCache.Default.AddOrGetExisting("EntityProductDirect" + id, mains, DateTime.Now.AddMinutes(60));
            }
            else
            {
                mains = omains as List<FurnitureCommon.MainProductDirect>;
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
            List<FurnitureCommon.ProductAPI> listSaved = LoadItemsProductAPI();


            return View(listSaved);
        }

        public ActionResult EntityProductsApiDetails(int id)
        {


            var listSaved = LoadItemsProductAPI();

            return View(listSaved[id]);
        }

 

          public ActionResult CategoryHierarchyV2( )
        {


            var listCats = new FurnitureDatabase.FDatabase().GetHierarchyCategoriesDirectVer2();



            return View(listCats);
        }


        public ActionResult CategoryHierarchy()
        {
            var model = new Furniture5.Models.CategoryWithChildrenViewModel();
            var listCats = new FurnitureDatabase.FDatabase().GetHierarchyCategoriesDirectVer1();
            model.FillData(listCats);

            return View(model);
        }

        public ActionResult EntityInventory()
        {
            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
            List<InventoryModel> InventoryModel = new List<InventoryModel>();

            var avalableList = new FurnitureDatabase.FDatabase().GetProductsAvailable();
            var prodsDTO = db.GetProductAll();

            foreach (var prod in prodsDTO)
            {
                var prodFull = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(prod.FullData);
                var avalableItem = avalableList.Where(x => x.Sku == prod.Sku).First();


                InventoryModel.Add(
                    new Models.InventoryModel
                    {
                        Name = prodFull.alternateDescription3,
                        Sku = prod.Sku,
                        Image = prodFull.image,
                        Avalable = avalableItem.Quantity
                    });

            }


            List<InventoryModel> sortedList = InventoryModel.OrderByDescending(o => o.Avalable).ToList();

            foreach (var item in sortedList)
            {
                if (String.IsNullOrEmpty(item.Image))
                {
                    item.Image = @"/Content/noimage.jpg";
                }
            }
            return View(sortedList);
        }

    }
}