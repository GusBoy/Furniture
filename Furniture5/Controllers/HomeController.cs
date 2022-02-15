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
using BigCommerceAPI.Data;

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


        #region wondersign
        public ActionResult EntityWondersignDetails(int id)
        {
            List<WondersignDataOriginal> wList = LoadWondersignData();


            return View( wList[id]);
        }
        
        public List<WondersignDataOriginal> LoadWondersignData()
        {
            List<WondersignDataOriginal> wList = null;
            object oList = MemoryCache.Default.Get("EntityWondersign");

            if (oList == null)
            {
                var configCSV = new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    PrepareHeaderForMatch = args => args.Header.ToLower(),
                };

                 wList = new List<WondersignDataOriginal>();
                #region LoadData
                string appdatafolder = Path.Combine(HttpContext.Request.PhysicalApplicationPath, "App_Data");

                using (var reader = new StreamReader(appdatafolder + @"\WonderProd.csv"))
                using (var csv = new CsvReader(reader, configCSV))
                {
                    csv.Context.RegisterClassMap<WondersignDataMapOriginal>();

                    var records = csv.GetRecords<WondersignDataOriginal>();
                   
                    foreach (var r in records)
                    {
                       

                        int j = 0;
                        for (; j < r.sku.Length; j++)
                        {
                            if (Char.IsNumber(r.sku[j]))
                            {
                                break;
                            }
                        }

                        r.SerialId = r.sku.Substring(0, 3 + j);

                        wList.Add(r);
                    }
                }
                wList = wList.OrderBy(c => c.SerialId).ToList();
                var ProdsApi = new FurnitureDatabase.FDatabase().GetProductAllApi();
                var ProdsDirect = new FurnitureDatabase.FDatabase().GetProductDataAllDirect();
                for (int i=0;i<wList.Count;i++)
                {
                    wList[i].cnt = i;

                    List<string> arraySku = new List<string>();
                    if(wList[i].sku.Contains('/'))
                    {
                        var skus = wList[i].sku.Split('/');
                        for(int j=1;j<skus.Length;j++)
                        {
                            if (skus[j].Length > 2)
                            {
                                arraySku.Add(skus[j]);
                            }
                            else
                            {
                                arraySku.Add(skus[0] + skus[j]);
                            }
                        }

                    }else
                    {
                        arraySku.Add(wList[i].sku);
                    }
                    wList[i].AshleyApi = "";
                    string catProduct = null;
                    foreach (var skuFound in arraySku)
                    {
                        var prod = ProdsApi.FirstOrDefault(p => p.Sku == skuFound);
                        if (prod != null)
                        {
                            catProduct = null;
                            if (prod.Category != null)
                            {
                                if (prod.Category.Contains("Component SKUs"))
                                {
                                    catProduct = prod.Category;
                                }
                            }
                            wList[i].AshleyApi+= prod.Sku + "(" + prod.Status + ") <br/>";
                        }
                    }

                    wList[i].AshleyApi+=""+catProduct;
                    catProduct = null;
                    foreach (var skuFound in arraySku)
                    { 
                        var prodD = ProdsDirect.FirstOrDefault(p => p.Sku == skuFound);
                        if (prodD != null)
                        {
                            catProduct = null;
                            if (prodD.Category != null)
                            {
                                if (prodD.Category.Contains("Component SKUs"))
                                {
                                    catProduct = prodD.Category;
                                }
                            }
                            wList[i].AshleyDirect = prodD.Sku + "(" + prodD.Status + ") <br/>";
                        }
                    }

                    wList[i].AshleyDirect +=""+ catProduct;



                }

                #endregion

                MemoryCache.Default.AddOrGetExisting("EntityWondersign", wList, DateTime.Now.AddMinutes(60));

            }else
            {
                wList = oList as List<WondersignDataOriginal>;
            }

            return wList;
        }

        public ActionResult EntityWondersign(string id = "")
        {
          
            ViewBag.id = id;

             
            List<WondersignDataOriginal> wList = LoadWondersignData();

            List<MainWondersignOriginal> mains = new List<MainWondersignOriginal>();
            WondersignDataOriginal prev = null;
      
            foreach (var ent in wList)
            {

                if (ent.brand == null) { ent.brand = ""; }

                if (prev == null)
                {
                    var m = new MainWondersignOriginal();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;

                    continue;
                }

                bool conditionCheck = false; 


               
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
                    var m = new MainWondersignOriginal();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;
                }
            }
    
            var pv = new PageViewModel(mains.Count, 0, 99999);

            var model = new EntityListWondersignViewModelOriginal
            {
                EntityList = mains,
                PageViewModel = pv
            };


            return View(model);
        }

        #endregion

        #region API

        private List<FurnitureCommon.PackageApiFull> LoadItemsPackageAPI(List<string> errors)
        {

            List<FurnitureCommon.PackageApiFull> listSaved = null;
            object olistSaved = MemoryCache.Default.Get("LoadItemsPackageAPI");
            if (olistSaved == null)
            {
                List<FurnitureCommon.PackageApiFull> prodDetailList = new List<FurnitureCommon.PackageApiFull>();

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

                var prodsDTO = db.GetPackageAllApi();

                foreach (var prod in prodsDTO)
                {
                    if (prod.FullData != null)
                    {
                        try
                        {
                            var prodFull = AshleyApi.AshleyApiClient.Deserialize<FurnitureCommon.PackageApiFull>(prod.FullData);

                            if (!String.IsNullOrEmpty(prodFull.packageKnockout))
                            {
                                prodDetailList.Add(prodFull);
                            }
                        }catch(Exception ex)
                        {
                            errors.Add(prod.Sku);
                            Utils.AddLog("LoadItemsPackageAPI", ex.ToString(), NLog.LogLevel.Error);
                        }
                    }
                }

                MemoryCache.Default.AddOrGetExisting("LoadItemsPackageAPI", prodDetailList, DateTime.Now.AddMinutes(60));
                listSaved = prodDetailList;
            }
            else
            {
                listSaved = olistSaved as List<FurnitureCommon.PackageApiFull>;
            }


            return listSaved;
        }


        private List<FurnitureCommon.ProductAPI> LoadItemsProductAPI()
        {
            var ignoreCategories = SSettings.IgnoreCategories;

            List<FurnitureCommon.ProductAPI> listSaved = null;
            object olistSaved = MemoryCache.Default.Get("LoadItemsProductAPI");
            if (olistSaved == null)
            {
                List<FurnitureCommon.ProductAPI> prodDetailList = new List<FurnitureCommon.ProductAPI>();

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

                var prodsDTO = db.GetProductAllApi();

                foreach (var prod in prodsDTO)
                {

                    if (!String.IsNullOrEmpty(prod.Category))
                    {
                        if (ignoreCategories != null)
                        {
                            foreach (var sIgnore in ignoreCategories)
                            {
                                if (prod.Category.StartsWith(sIgnore))
                                {
                                    continue;
                                }
                            }
                        }

                    }


                    if (prod.FullData != null)
                    {
                        var prodFull = AshleyApi.AshleyApiClient.Deserialize<FurnitureCommon.ProductAPI>(prod.FullData);
                        if (prodFull.status == "New" || prodFull.status == "Current" )
                        {
                            if(! String.IsNullOrEmpty( prodFull.itemRoomImage))
                            {
                                prodDetailList.Add(prodFull);
                            }

                            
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

        public ActionResult EntityProductsApi(string id = "")
        {
            List<FurnitureCommon.ProductAPI> listSaved = LoadItemsProductAPI();


            return View(listSaved);
        }

        public ActionResult EntityPackageApi(string id = "")
        {
            List<string> errors = new List<string>();
            List<FurnitureCommon.PackageApiFull> listSaved = LoadItemsPackageAPI(errors);

            ViewBag.Errors = errors;

            List<GroupPackageList> groups = new List<GroupPackageList>();

            if (id == "real")
            {
              var  grouped= listSaved.Where(c=>c.status=="Current" || c.status=="New" ).GroupBy(c => new{ PackageSeries = c.packageSeries, PackageName = c.packageName }).ToList();
                foreach (var g in grouped)
                {
                    GroupPackageList gpl = new GroupPackageList();
                    gpl.SeriesId = g.FirstOrDefault().packageSeries;

                    gpl.entities = g.ToArray();

                    groups.Add(gpl);
                }

            }
            else
            {
              var  grouped= listSaved.GroupBy(c => new { PackageSeries = c.packageSeries, PackageName = c.packageName }).ToList();
                foreach (var g in grouped)
                {
                    GroupPackageList gpl = new GroupPackageList();
                    gpl.SeriesId = g.FirstOrDefault().packageSeries;

                    gpl.entities = g.ToArray();

                    groups.Add(gpl);
                }
            }


         

           




            return View(groups);
        }

        public ActionResult EntityPackageApiDetails(string id)
        {
            List<string> errors = new List<string>();
            List<FurnitureCommon.PackageApiFull> listSaved = LoadItemsPackageAPI(errors);
             
            return View(listSaved.FirstOrDefault(c=>c.id==id));
        }


        public ActionResult EntityProductsApiDetails(int id)
        {
            var listSaved = LoadItemsProductAPI();


            
            return View(listSaved[id]);
        }
        
        public ActionResult EntityProductsApiBySerial(string id = "")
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

            


            return View(model);
        }
      
        public async Task<ActionResult> EntitySeriesAsync(string id = "")
        {
            List<FurnitureCommon.SeriesEntity> listSaved = null;
            object olistSaved = MemoryCache.Default.Get("EntitySeriesAsync");
            if (olistSaved == null)
            {
                List<FurnitureCommon.SeriesEntity> seriesList = new List<FurnitureCommon.SeriesEntity>();
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.BaseUrl, SSettings.Customer, SSettings.ClientId, SSettings.UserPassword, SSettings.DirectApiClientId, SSettings.DirectApiKey, SSettings.ShipToAddress))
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

        #endregion


        //private List<FurnitureCommon.ProductDirect> LoadItemsProductDirect()
        //{

        //    List<FurnitureCommon.ProductDirect> listSaved = null;
        //    object olistSaved = MemoryCache.Default.Get("LoadItemsProductDirect");
        //    if (olistSaved == null)
        //    {
        //        listSaved = new List<FurnitureCommon.ProductDirect>();

        //        FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

        //        var prodsDTO = db.GetProductFullDataAllDirect();
        //        int cnt = 0;
        //        foreach (var prod in prodsDTO)
        //        {
        //            if (prod.FullData != null)
        //            {
        //                var prodFull = AshleyApi.AshleyApiClient.Deserialize<FurnitureCommon.ProductDirect>(prod.FullData);

        //                if (prodFull.statusCode == "N" || prodFull.statusCode == "C")
        //                {
        //                    prodFull.Cnt = cnt;
        //                    listSaved.Add(prodFull);
        //                    cnt++;
        //                }

        //            }
        //        }

        //        MemoryCache.Default.AddOrGetExisting("LoadItemsProductDirect", listSaved, DateTime.Now.AddMinutes(60));

        //    }
        //    else
        //    {
        //        listSaved = olistSaved as List<FurnitureCommon.ProductDirect>;
        //    }


        //    return listSaved;
        //}

        public ActionResult BigCommerceList(string id = "by3All")
        {
            ViewData["id"] = id;

            List<FurnitureCommon.MainProductDirect> mains = null;
            object omains = MemoryCache.Default.Get("EntityProductDirect" + id);

            if (omains == null)
            {
                mains = new FurnitureDatabase.FDatabase().GetGroupedProductsDirect(id, new List<string>(), SSettings.IgnoreCategories);

                MemoryCache.Default.AddOrGetExisting("EntityProductDirect" + id, mains, DateTime.Now.AddMinutes(60));
            }
            else
            {
                mains = omains as List<FurnitureCommon.MainProductDirect>;
            }

            var Product2Show =new List<BigCommerceModel>();

            var rDetectLeftRight = new System.Text.RegularExpressions.Regex("-(?<side>[LR])\\d-[SI]");
            int cnt = -1;

            foreach (var main in mains)
            {
                cnt++;

                if (main.Entities.Count > 1)
                {
                    var GroupsWithDiffName = main.Entities.GroupBy(e => e.alternateDescription3).ToList();
                    foreach (var groupWithEqualName in GroupsWithDiffName)
                    {
                        if (groupWithEqualName.Count() > 1)
                        {
                            var prodG = groupWithEqualName.FirstOrDefault();
                            foreach (var prodRepair in groupWithEqualName.ToList())
                            {
                                if (String.IsNullOrEmpty(prodRepair.itemColorSwatch))
                                {
                                    foreach (var im in prodRepair.imageSet)
                                    {
                                        if (im.Contains("SWATCH"))
                                        {
                                            prodRepair.itemColorSwatch = im;
                                        }
                                    }
                                }

                                List<string> imList = new List<string>();
                                foreach (var groupProd in groupWithEqualName)
                                {
                                    if (groupProd.imageSet != null && groupProd.imageSet.Count() > 0)
                                    {
                                        imList.AddRange(groupProd.imageSet);
                                    }
                                }
                                prodG.imageSet = imList.ToArray();
                                var MainInfo = new BigCommerceModel() { Info = prodG };
                                    Product2Show.Add(MainInfo);

                                bool? isLeftSide = null;
                                var ma = rDetectLeftRight.Match(prodG.itemScene7ImageSet + "");
                                if (ma.Success)
                                {
                                    isLeftSide = ma.Groups["side"].Value == "L" ? true : false;
                                }
                                if (isLeftSide == null)
                                {
                                    if (groupWithEqualName.Select(c => c.color).Distinct().Count() == 1)
                                    {

                                        //diff options 
                                        foreach (var gVar in groupWithEqualName)
                                        {
                                            MainInfo.Entities.Add(gVar);
                                        }
                                        //CreateOrUpdateSizeOptions(bcapi, groupWithEqualName, ProductReturn, out variants, out vars);
                                    }
                                    else
                                    {
                                        //diff colors
                                        foreach (var gVar in groupWithEqualName)
                                        {
                                            MainInfo.Entities.Add(gVar);
                                        }
                                            
                                    }
                                }

                                if (isLeftSide == true)
                                {
                                    foreach (var gVar in groupWithEqualName)
                                    {
                                        MainInfo.Entities.Add(gVar);
                                    }
                                    // CreateOrUpdateSideOptions(new string[] { "Left corder", "Right corner" }, bcapi, groupWithEqualName, ProductReturn, out variants, out vars);
                                }
                                if (isLeftSide == false)
                                {
                                    foreach (var gVar in groupWithEqualName)
                                    {
                                        MainInfo.Entities.Add(gVar);
                                    }
                                    //CreateOrUpdateSideOptions(new string[] { "Right corner", "Left corder" }, bcapi, groupWithEqualName, ProductReturn, out variants, out vars);
                                }

                                //variants create 


                            }



                        }else
                        {
                            //one product
                            var MainInfo = new BigCommerceModel() { Info = groupWithEqualName.FirstOrDefault() };
                            Product2Show.Add(MainInfo);

                        }

                    }
                }
                else
                {
                    //one product
                    var MainInfo = new BigCommerceModel() { Info = main.Info };
                    Product2Show.Add(MainInfo);
                }

            }

            var pv = new PageViewModel(Product2Show.Count, 0, 99999);

            var model = new ProductDirectListViewModel
            {
                EntityList = null,// Product2Show,
                PageViewModel = pv
            };
             
            return View(model);
        }


        public ActionResult EntityProductDirect(string id)
        {
            ViewData["id"] = id;

            List<FurnitureCommon.MainProductDirect> mains = null;
            object omains = MemoryCache.Default.Get("EntityProductDirect" + id);

            if (omains == null)
            {
                mains = new FurnitureDatabase.FDatabase().GetGroupedProductsDirect(id, SSettings.IgnoreSKUs, SSettings.IgnoreCategories);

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

        public ActionResult EntityProductDirectDetails(string id)
        {
            List<FurnitureCommon.MainProductDirect> mains = null;
            object omains = MemoryCache.Default.Get("EntityProductDirectby3All");
            if (omains == null)
            {
                omains = MemoryCache.Default.Get("EntityProductDirectby3Real");
            }

            if (omains == null)
            {
                mains = new FurnitureDatabase.FDatabase().GetGroupedProductsDirect(id, SSettings.IgnoreSKUs, null);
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


        /// <summary>
        /// 
        /// </summary>
        /// <param name="id">mode</param>
        /// <returns></returns>
        public ActionResult GetFullProductJSONAshleyDirect(string id)
        {
            ViewBag.id = id;

            var db = new FurnitureDatabase.FDatabase();

            IEnumerable<ProductImportedDTO> productList = null;
            if (id == "api")
            {
                productList= db.GetProductAllApi();
            }
            else
            {
                productList = db.GetProductAll();
            }


            if (productList.Count() == 0)
            {
                return View(new ProductImportedDTO());
            }
            
            var jsonOject = Newtonsoft.Json.Linq.JObject.Parse(productList.OrderByDescending(x => x.FullData?.Length).FirstOrDefault().FullData);

            var newProperties = new List<Newtonsoft.Json.Linq.JProperty>();
            var dicProperties = new Dictionary<string, Newtonsoft.Json.Linq.JProperty>();
            foreach(var property in jsonOject.Properties().ToList())
            {
                dicProperties.Add(property.Name, property);
            }
            foreach (var product in productList)
            {
              if (product.FullData == null) continue;

                var dataObject = Newtonsoft.Json.Linq.JObject.Parse(product.FullData);
                foreach (var property in dataObject.Properties())
                {
                    if (!dicProperties.ContainsKey(property.Name))
                    {
                        dicProperties.Add(property.Name, property);
                        newProperties.Add(property);
                    }                    
                }
            }
            foreach(var newProperty in newProperties)
            {
                jsonOject[newProperty.Name] = newProperty.Value;
                //jsonOject.Properties().Append(newProperty);
            }
            return View(new ProductImportedDTO() { FullData = jsonOject.ToString() });
        }

        #region Category

        public ActionResult CategoryLevel1()
        {
            var inventoryViewModel = new InventoryViewModel();

            var categories = new FurnitureDatabase.FDatabase().GetHierarchyCategoriesDirectVer2();
         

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

        #region Inventory

        private List<Readcrumb> GetReadcrumb(string filter)
        {
            var readcrumbList = new List<Readcrumb>();
            string[] categories = filter.Split('-');

            foreach (var category in categories)
            {
                var readcrumb = new Readcrumb();
                readcrumb.Name = category.Trim();

                if (readcrumbList.Count == 0)
                {
                    readcrumb.Link += "/" + category.Trim();
                }
                else
                {
                    for(int i = 0; i < readcrumbList.Count; i++)
                    {
                        if (i == 0)
                        {
                            readcrumb.Link += "/" + readcrumbList[i].Name;
                        }
                        else
                        {
                            readcrumb.Link += " - " + readcrumbList[i].Name;
                        }
                    }

                    readcrumb.Link += " - " + category.Trim();
                }

                readcrumbList.Add(readcrumb);
            }

            var readcrumbAll = new Readcrumb();
            readcrumbAll.Name = "All";
            readcrumbAll.Link += "/All - All - All";

            readcrumbList.Insert(0, readcrumbAll);

            return readcrumbList;
        }

        public ActionResult EntityInventory(string id)
        {
            List<ProductDirect> mains = GetAllProductsDirect();
            bool isAll = id == "All - All - All";

            if (String.IsNullOrEmpty(id)) id = "Bedding - Comforter Sets";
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
             //   avalableList = avalableList.Where(l => l.Quantity > 0 && !String.IsNullOrEmpty(l.im)).ToList();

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


                var categoriesWithOutgnores = new List<CategoryDTO>();

                if (SSettings.IgnoreCategories != null)
                {
                    foreach (var category in categories)
                    {
                        int k = 0;
                        foreach (var sIgnore in SSettings.IgnoreCategories)
                        {
                            if (category.CategoryName != sIgnore)
                            {
                                k++;
                            }
                        }

                        if (k == SSettings.IgnoreCategories.Count)
                        {
                            categoriesWithOutgnores.Add(category);
                        }
                    }
                }

                categories = categoriesWithOutgnores;

                MemoryCache.Default.AddOrGetExisting("categories", categories, DateTime.Now.AddMinutes(60));

            }
            else
            {
                categories = (List<CategoryDTO>)MemoryCache.Default.Get("categories");
            }

            inventoryViewModel.Categories = categories;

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
                        inventoryViewModel.SubCategoryListLevel1.Add(
                            new SelectListItem { Text = subCategoryLevel1.CategoryName, Value = subCategoryLevel1.CategoryId.ToString(), Selected = isSelected });

                        if (subCategoryLevel1.Childs.Count > 0 && i == 0)
                        {
                            inventoryViewModel.SubCategoryListLevel2.Add(new SelectListItem { Text = "All", Value = "0", Selected = isAll });
                            for (int j = 0; j < subCategoryLevel1.Childs.Count; j++)
                            {
                                isSelected = j == 0 && !isAll;
                                var subCategoryLevel2 = subCategoryLevel1.Childs[j];
                                inventoryViewModel.SubCategoryListLevel1.Add
                                    (new SelectListItem { Text = subCategoryLevel2.CategoryName, Value = subCategoryLevel2.CategoryId.ToString(), Selected = isSelected });
                            }
                        }
                    }
                }
            }

            foreach (var prod in prodsDTO)
            {
                var prodFull = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(prod.FullData);
                var avalableItem = avalableList.Where(x => x.Sku == prod.Sku).First();

                var inventoryModel = new InventoryModel
                {
                    Name = prodFull.alternateDescription3,
                    Sku = prod.Sku,
                    Image = prodFull.image,
                    Avalable = avalableItem.Quantity
                };

                if (String.IsNullOrEmpty(inventoryModel.Image) && prodFull.imageSet.Length > 0)
                {
                    inventoryModel.Image = prodFull.imageSet[0];
                }

                inventoryViewModel.ProductInventoryList.Add(inventoryModel);
            }

            inventoryViewModel.ProductInventoryList 
                = inventoryViewModel.ProductInventoryList.OrderByDescending(o => o.Avalable).ToList();

            List<SelectListItem> items = new List<SelectListItem>();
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

            inventoryViewModel.ReadcrumbList = GetReadcrumb(isAll ? "" : id);
            inventoryViewModel.ProductInventoryList = inventoryViewModel.ProductInventoryList.Where(l => l.Avalable > 0 && !String.IsNullOrEmpty(l.Image)).ToList();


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

     ///     inventoryViewModel.ProductInventoryList
     //          = inventoryViewModel.ProductInventoryList.OrderByDescending(o => o.Avalable).Take(100).ToList();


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

            inventoryViewModel.ProductInventoryList = inventoryViewModel.ProductInventoryList.Where(l => l.Avalable > 0 && !String.IsNullOrEmpty(l.Image)).ToList();

            ViewBag.CategoryType = inventoryViewModel;

            return View(inventoryViewModel);
        }

        public JsonResult EntityProductDirectDetailsJson(string id)
        {
            List<ProductDirect> mains = GetAllProductsDirect();

            var prod = mains.FirstOrDefault(p => p.sku == id);
            if (prod != null)
            {
                return Json(prod);
            }

            return Json("");
        }

        public List<ProductDirect> GetAllProductsDirect()
        {
            var db = new FurnitureDatabase.FDatabase();

            if (MemoryCache.Default.Get("AllProductsDirect") == null)
            {
                List<ProductDirect> prodsDTO = db.LoadItemsProductDirect();
                MemoryCache.Default.AddOrGetExisting("AllProductsDirect", prodsDTO, DateTime.Now.AddMinutes(60));

                return prodsDTO;
            }
            else
            {
                return (List<ProductDirect>)MemoryCache.Default.Get("AllProductsDirect");
            }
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

        #endregion

    }
}