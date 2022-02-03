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
using AvalableModel;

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


        #region Category

       

        public ActionResult CategoryLevel1()
        {
            var inventoryViewModel = new InventoryViewModel();

            var categories = new FurnitureDatabase.FDatabase().GetHierarchyCategoriesDirectVer2();
            int i = 0;

            List<SelectListItem> items = new List<SelectListItem>();

            foreach (var category in categories)
            {
                items.Add(new SelectListItem { Text = category.CategoryName, Value = category.CategoryId.ToString(), Selected = true });
            }

            ViewBag.CategoryType = items;

            return View(inventoryViewModel);
        }

        public JsonResult SubCategoryLivel1(string id)
        {
            var categories = new FurnitureDatabase.FDatabase().GetHierarchyCategoriesDirectVer2();
            List<SelectListItem> selectedCategoryLevel2 = new List<SelectListItem>();
            selectedCategoryLevel2.Add(new SelectListItem { Text = "All", Value = "0", Selected = true });

            if (id != "-1")
            {
                var categoryLevel2 = categories.FirstOrDefault(c => c.CategoryId.ToString() == id).Childs;


                //  selectedCategoryLevel2.Add(new SelectListItem { Text = "All", Value = "0" });

                foreach (var category in categoryLevel2)
                {
                    selectedCategoryLevel2.Add(new SelectListItem { Text = category.CategoryName, Value = category.CategoryId.ToString() });
                }
            }

            return Json(new SelectList(selectedCategoryLevel2, "Value", "Text"));
        }

        public JsonResult SubCategoryLivel2(string id)
        {
            var categories = new FurnitureDatabase.FDatabase().GetHierarchyCategoriesDirectVer2();
            var categoryLevel3 = new List<CategoryDTO>();

            foreach (var categoryLivel1 in categories)
            {
                foreach (var categoryLivel2 in categoryLivel1.Childs)
                {
                    if (categoryLivel2.CategoryId.ToString() == id)
                    {
                        categoryLevel3 = categoryLivel2.Childs;
                        break;
                    }
                }
            }
        
            List<SelectListItem> selectedCategoryLevel2 = new List<SelectListItem>();
            //  selectedCategoryLevel2.Add(new SelectListItem { Text = "All", Value = "0" });


            selectedCategoryLevel2.Add(new SelectListItem { Text = "All", Value = "0", Selected = true });
            foreach (var category in categoryLevel3)
            {
                selectedCategoryLevel2.Add(new SelectListItem { Text = category.CategoryName, Value = category.CategoryId.ToString()});
            }

            return Json(new SelectList(selectedCategoryLevel2, "Value", "Text"));
        }

        public ActionResult CategoryHierarchy()
        {
            var model = new Furniture5.Models.CategoryWithChildrenViewModel();
            var listCats = new FurnitureDatabase.FDatabase().GetHierarchyCategoriesDirectVer1();
            model.FillData(listCats);

            return View(model);
        }

        public ActionResult CategoryHierarchyV2()
        {
            var listCats = new FurnitureDatabase.FDatabase().GetHierarchyCategoriesDirectVer2();
            return View(listCats);
        }
        #endregion

        public ActionResult EntityInventory(string id)
        {

            bool isAll = id == "All - All - All";

            if (String.IsNullOrEmpty(id)) id = "Bedding - Comforter Sets - All";
            InventoryViewModel inventoryViewModel;

            if (ViewBag.CategoryType != null)
            {
                inventoryViewModel = ViewBag.CategoryType;
            }
            else
            {
                inventoryViewModel = new InventoryViewModel();
            }

            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

            var avalableList = new List<ProductAvailableDTO>();

            if (MemoryCache.Default.Get("avalableList") == null)
            {
                avalableList = (List<ProductAvailableDTO>)new FurnitureDatabase.FDatabase().GetProductsAvailable();
                MemoryCache.Default.AddOrGetExisting("avalableList", avalableList, DateTime.Now.AddMinutes(60));
            }
            else
            {
                avalableList = (List<ProductAvailableDTO>)MemoryCache.Default.Get("avalableList");
            }

            var prodsDTO = new List<ProductImportedDTO>();

            if (MemoryCache.Default.Get("prodsDTO") == null)
            {
                prodsDTO = (List<ProductImportedDTO>)db.GetProductAll();
                MemoryCache.Default.AddOrGetExisting("prodsDTO", prodsDTO, DateTime.Now.AddMinutes(60));
            }
            else
            {
                prodsDTO = (List<ProductImportedDTO>) MemoryCache.Default.Get("prodsDTO");
            }

            var categories = new List<CategoryDTO>();

            if (MemoryCache.Default.Get("categories") == null)
            {
                categories = new FurnitureDatabase.FDatabase().GetHierarchyCategoriesDirectVer2();
                MemoryCache.Default.AddOrGetExisting("categories", categories, DateTime.Now.AddMinutes(60));
            }
            else 
            {
                categories = (List<CategoryDTO>)MemoryCache.Default.Get("categories");
            }

            var search = "";
            if (!String.IsNullOrEmpty(id))
            {
                search = id.Replace(" - All", "").Replace("All -", "").Replace("All", "");
                if (!string.IsNullOrEmpty(search))
                {
                    prodsDTO = prodsDTO.Where(x => x.Category.StartsWith(search)).ToList();
                }
            }

            if (String.IsNullOrEmpty(search))
            {
                bool isSelected = false;

                int k = 0;

                foreach (var category in categories)
                {
                    isSelected = k == 0 && !isAll ; k++;
                    inventoryViewModel.CategoryList.Add(new SelectListItem { Text = category.CategoryName, Value = category.CategoryId.ToString(), Selected = isSelected });
                }

                if (inventoryViewModel.CategoryList.Count > 0)
                {
                    inventoryViewModel.SubCategoryListLevel1.Add(new SelectListItem { Text = "All", Value = "0", Selected = isAll });

                    for (int i = 0; i < categories[0].Childs.Count; i++)
                    {
                        isSelected = i == 0 && !isAll;
                        var subCategoryLevel1 = categories[0].Childs[i];
                        inventoryViewModel.SubCategoryListLevel1.Add(new SelectListItem { Text = subCategoryLevel1.CategoryName, Value = subCategoryLevel1.CategoryId.ToString(), Selected = isSelected });


                        if (subCategoryLevel1.Childs.Count > 0 && i == 0)
                        {
                            inventoryViewModel.SubCategoryListLevel2.Add(new SelectListItem { Text = "All", Value = "0", Selected = isAll });
                            for (int j = 0; j < subCategoryLevel1.Childs.Count; j++)
                            {
                                isSelected = j == 0 && !isAll;
                                var subCategoryLevel2 = subCategoryLevel1.Childs[j];
                                inventoryViewModel.SubCategoryListLevel1.Add(new SelectListItem { Text = subCategoryLevel2.CategoryName, Value = subCategoryLevel2.CategoryId.ToString(), Selected = isSelected });

                            }
                        }
                    }
                }
            }
            

            foreach (var prod in prodsDTO)
            {
                var prodFull = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(prod.FullData);
                var avalableItem = avalableList.Where(x => x.Sku == prod.Sku).First();

                inventoryViewModel.ProductInventoryList.Add(
                    new InventoryModel
                    {
                        Name = prodFull.alternateDescription3,
                        Sku = prod.Sku,
                        Image = prodFull.image,
                        Avalable = avalableItem.Quantity
                    });

            }

            inventoryViewModel.ProductInventoryList 
                = inventoryViewModel.ProductInventoryList.OrderByDescending(o => o.Avalable).ToList();


           
            var categories5 = new FurnitureDatabase.FDatabase().GetHierarchyCategoriesDirectVer1();

            List<SelectListItem> items = new List<SelectListItem>();

            

           

            foreach (var item in inventoryViewModel.ProductInventoryList)
            {
                if (String.IsNullOrEmpty(item.Image))
                {
                    item.Image = @"/Content/noimage.jpg";
                }
            }

            ViewBag.CategoryType = inventoryViewModel;

            String[] cat;

            if (!String.IsNullOrEmpty(id) && (!String.IsNullOrEmpty(search)))
            {
                cat = search.Split('-');
                bool isSelected = false;

                if (cat.Length > 0)
                {
                    inventoryViewModel.CategoryLivel1Id = categories.Where(x => x.CategoryName == cat[0].Trim()).First().CategoryId.ToString();
                    inventoryViewModel.CategoryList.Add(new SelectListItem { Text = "All", Value = "0" });
                    int k = 0;
                    inventoryViewModel.CategoryList.Clear();
                    foreach (var category in categories)
                    {
                        if(!isAll) isSelected = category.CategoryId.ToString() == inventoryViewModel.CategoryLivel1Id;
                        inventoryViewModel.CategoryList.Add(new SelectListItem { Text = category.CategoryName, Value = category.CategoryId.ToString(), Selected = isSelected });
                    }

                }
                /*   if (cat.Length > 1)
                   {
                       inventoryViewModel.SubCategoryListLevel1Id = categories5.Where(x => x.CategoryName == cat[1].Trim()).First().CategoryId.ToString();
                   }
                   if (cat.Length > 2)
                   {
                       inventoryViewModel.SubCategoryListLevel2Id = categories5.Where(x => x.CategoryName == cat[2].Trim()).First().CategoryId.ToString();
                   }*/

                if (categories.Count > 0)
                {
                    var categoryLevel2 = categories.FirstOrDefault(c => c.CategoryId.ToString() == inventoryViewModel.CategoryLivel1Id).Childs;

                    if (cat.Length > 1 && !String.IsNullOrEmpty(cat[1]))
                    {
                        inventoryViewModel.SubCategoryListLevel1Id = categoryLevel2.Where(x => x.CategoryName == cat[1].Trim()).First().CategoryId.ToString();
                    }
                  

                    List<SelectListItem> selectedCategoryLevel2 = new List<SelectListItem>();
                    inventoryViewModel.SubCategoryListLevel1.Add(new SelectListItem { Text = "All", Value = "0" });

                    if (cat.Length > 1)
                        for (int i = 0; i < categoryLevel2.Count; i++)
                        {
                            isSelected = categoryLevel2[i].CategoryName == cat[1].Trim();
                            var subCategoryLevel1 = categoryLevel2[i];
                            inventoryViewModel.SubCategoryListLevel1.Add(new SelectListItem { Text = subCategoryLevel1.CategoryName, Value = subCategoryLevel1.CategoryId.ToString(), Selected = isSelected });


                        }



                    inventoryViewModel.SubCategoryListLevel2.Add(new SelectListItem { Text = "All", Value = "0" });

                    if (inventoryViewModel.SubCategoryListLevel1Id != "0")
                    {
                        var categoryLevel3 = categoryLevel2.FirstOrDefault(c => c.CategoryId.ToString() == inventoryViewModel.SubCategoryListLevel1Id).Childs;
                        if (cat.Length > 2)
                            for (int j = 0; j < categoryLevel3.Count; j++)
                            {
                                isSelected = categoryLevel3[j].CategoryName == cat[2].Trim();
                                var subCategoryLevel2 = categoryLevel3[j];
                                inventoryViewModel.SubCategoryListLevel2.Add(new SelectListItem { Text = subCategoryLevel2.CategoryName, Value = subCategoryLevel2.CategoryId.ToString(), Selected = isSelected });

                            }
                    }
                }
            }

         

            inventoryViewModel.CategoryList.Insert(0, new SelectListItem { Text = "All", Value = "-1", Selected = isAll });

            if (isAll)
            {
                inventoryViewModel.SubCategoryListLevel2.Clear();
                inventoryViewModel.SubCategoryListLevel2.Insert(0, new SelectListItem { Text = "All", Value = "0", Selected = isAll });

                inventoryViewModel.SubCategoryListLevel1.Clear();
                inventoryViewModel.SubCategoryListLevel1.Insert(0, new SelectListItem { Text = "All", Value = "0", Selected = isAll });
            }
            return View(inventoryViewModel);
        }

        public ActionResult EntityInventoryFilter(string id)
        {

            InventoryViewModel inventoryViewModel;

            if (ViewBag.CategoryType != null)
            {
                inventoryViewModel = ViewBag.CategoryType;
            }
            else
            {
                inventoryViewModel = new InventoryViewModel();
            }

            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();


            var avalableList = new FurnitureDatabase.FDatabase().GetProductsAvailable();
            var prodsDTO = db.GetProductAll().Where(x => x.Category == id).ToList();

            foreach (var prod in prodsDTO)
            {
                var prodFull = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(prod.FullData);
                var avalableItem = avalableList.Where(x => x.Sku == prod.Sku).First();

                inventoryViewModel.ProductInventoryList.Add(
                    new InventoryModel
                    {
                        Name = prodFull.alternateDescription3,
                        Sku = prod.Sku,
                        Image = prodFull.image,
                        Avalable = avalableItem.Quantity
                    });

            }

            inventoryViewModel.ProductInventoryList
                = inventoryViewModel.ProductInventoryList.OrderByDescending(o => o.Avalable).Take(100).ToList();


            var categories = new FurnitureDatabase.FDatabase().GetHierarchyCategoriesDirectVer2();

            List<SelectListItem> items = new List<SelectListItem>();

            foreach (var category in categories)
            {
                inventoryViewModel.CategoryList.Add(new SelectListItem { Text = category.CategoryName, Value = category.CategoryId.ToString(), Selected = true });
            }

            if (inventoryViewModel.CategoryList.Count > 0)
            {
                for (int i = 0; i < categories[0].Childs.Count; i++)
                {
                    var subCategoryLevel1 = categories[0].Childs[i];
                    inventoryViewModel.SubCategoryListLevel1.Add(new SelectListItem { Text = subCategoryLevel1.CategoryName, Value = subCategoryLevel1.CategoryId.ToString(), Selected = true });

                    if (subCategoryLevel1.Childs.Count > 0 && i == 0)
                    {
                        for (int j = 0; j < subCategoryLevel1.Childs.Count; j++)
                        {
                            var subCategoryLevel2 = subCategoryLevel1.Childs[j];
                            inventoryViewModel.SubCategoryListLevel1.Add(new SelectListItem { Text = subCategoryLevel2.CategoryName, Value = subCategoryLevel2.CategoryId.ToString(), Selected = true });

                        }
                    }
                }
            }

            foreach (var item in inventoryViewModel.ProductInventoryList)
            {
                if (String.IsNullOrEmpty(item.Image))
                {
                    item.Image = @"/Content/noimage.jpg";
                }
            }

            ViewBag.CategoryType = inventoryViewModel;

            return View(inventoryViewModel);
        }


   /*   public ActionResult EntityProducts(string id = "")
        {
            var avalableModel = new AvalableModel.Rootobject();

            List<AshleyApi.ProductAPI> listSaved = null;
            object olistSaved = MemoryCache.Default.Get("EntityProducts");
            if (olistSaved == null)
            {
                List<AshleyApi.ProductAPI> prodDetailList = new List<AshleyApi.ProductAPI>();

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

                var prodsDTO = db.GetProductAll();

                foreach (var prod in prodsDTO)
                {
                    if (prod.Data != null)
                    {
                        var prodFull = AshleyApi.AshleyApiClient.Deserialize<AshleyApi.Productdetail>(prod.Data);

                        var people = new Child[] { new Child()
                            {
                                colname = "colTest",
                                name = "test5"
                            }
                        };

                        people[0].children = new Child1[] { new Child1()
                                {
                                   colname = "colTest",
                                   name = "test5"
                                } };





                        var people1 = new string[] { "Tom", "Sam", "Bob", "Kate", "Tom", "Alice" };


                        avalableModel.name = "test";
                        avalableModel.children = people;

                    }
                }

                MemoryCache.Default.AddOrGetExisting("EntityProductsApi", prodDetailList, DateTime.Now.AddMinutes(60));
                listSaved = prodDetailList;
            }
            else
            {
                listSaved = olistSaved as List<AshleyApi.ProductAPI>;
            }


            return View(listSaved);
        }


        public JsonResult EntityProductsJson(string id = "")
        {
            var children = new AvalableModel.Rootobject();

            List<AshleyApi.ProductAPI> listSaved = null;
            object olistSaved = MemoryCache.Default.Get("EntityProducts");
            if (olistSaved == null)
            {
                List<AshleyApi.ProductAPI> prodDetailList = new List<AshleyApi.ProductAPI>();

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

                var prodsDTO = db.GetProductAll();

                foreach (var prod in prodsDTO)
                {
                    if (prod.Data != null)
                    {
                        var prodFull = AshleyApi.AshleyApiClient.Deserialize<AshleyApi.Productdetail>(prod.Data);

                        var people = new Child[] { new Child()
                            {
                                colname = "colTest",
                                name = "category1"
                            },
                            new Child()
                            {
                                colname = "colTest2",
                                name = "category2"
                            },
                            new Child()
                            {
                                colname = "colTest2",
                                name = "category3"
                            }
                        };

                        people[0].children = new Child1[] { new Child1()
                                {
                                   colname = "colTest",
                                   name = "test355",
                                   group = "A",
                                   value = 100
                                },
                                new Child1()
                                {
                                   colname = "colTest",
                                   name = "test444",
                                   group = "B",
                                   value = 10
                                },
                                new Child1()
                                {
                                   colname = "colTest",
                                   name = "test3",
                                   group = "B",
                                   value = 50
                                },
                                new Child1()
                                {
                                   colname = "colTest",
                                   name = "test4",
                                   group = "B",
                                   value = 10
                                },
                        };

                        people[1].children = new Child1[] { new Child1()
                                {
                                   colname = "colTest",
                                   name = "test1",
                                   group = "A",
                                   value = 100
                                },
                                new Child1()
                                {
                                   colname = "colTest",
                                   name = "test2",
                                   group = "B",
                                   value = 80
                                }

                        };

                        people[2].children = new Child1[] { new Child1()
                                {
                                   colname = "colTest",
                                   name = "test1",
                                   group = "A",
                                   value = 100
                                },
                                new Child1()
                                {
                                   colname = "colTest",
                                   name = "test2",
                                   group = "B",
                                   value = 80
                                },
                                 new Child1()
                                {
                                   colname = "colTest",
                                   name = "test2",
                                   group = "B",
                                   value = 80
                                }

                        };





                        var people1 = new string[] { "Tom", "Sam", "Bob", "Kate", "Tom", "Alice" };


                        children.name = "test";
                        children.children = people;

                     
                    }
                }

                MemoryCache.Default.AddOrGetExisting("EntityProductsApi", prodDetailList, DateTime.Now.AddMinutes(60));
                listSaved = prodDetailList;
            }
            else
            {
                listSaved = olistSaved as List<AshleyApi.ProductAPI>;
            }


            return Json(children, JsonRequestBehavior.AllowGet);

        }*/

    }
}