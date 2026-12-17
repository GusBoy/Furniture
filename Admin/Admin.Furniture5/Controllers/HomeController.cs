using Admin.Hosting.Legacy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Furniture5.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
using RepoDb.Extensions;
using Furniture5.Import;
using System.Net.Mail;
using System.Net;
 
 

namespace Furniture5.Controllers
{
    [Authorize]
    public class HomeController : LegacyController
    {
        [Authorize]
        public ActionResult Index()
        {
            ViewBag.GetLastAshelyUpdateDate = new FurnitureDatabase.FDatabase().GetLastAshelyUpdateDate();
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
         [Authorize]
        public ActionResult EntityWondersignDetails(int id)
        {
            List<WondersignDataOriginal> wList = LoadWondersignData();


            return View( wList[id]);
        }
         [Authorize]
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
                string appdatafolder = Path.Combine(LegacyPaths.ContentRoot, "App_Data");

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
         [Authorize]
        public async Task<ActionResult> EntityWondersignSave()
        {
            List<WondersignDataOriginal> wList = LoadWondersignData();
            var database = new FurnitureDatabase.FDatabase();
            await database.ProductWondersignDeleteAll();

            foreach (var ent in wList)
            {
                await database.ProductInsertWondersign(ent.sku, ent.brand, ent.name, ent.category, ent.upc);
            }
            
            ViewBag.WasSaved = wList.Count;
            return View();
        }
         [Authorize]
        public async Task<ActionResult> GregImport()
        {
            await ImportGreg.LoadAsync();
            return View("");
        }
         [Authorize]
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

         [Authorize]
        public ActionResult EntityProductsApi(string id = "")
        {
            List<FurnitureCommon.ProductAPI> listSaved = LoadItemsProductAPI();


            return View(listSaved);
        }

         [Authorize]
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
         [Authorize]
        public ActionResult EntityPackageApiDetails(string id)
        {
            List<string> errors = new List<string>();
            List<FurnitureCommon.PackageApiFull> listSaved = LoadItemsPackageAPI(errors);
             
            return View(listSaved.FirstOrDefault(c=>c.id==id));
        }

         [Authorize]
        public ActionResult EntityProductsApiDetails(int id)
        {
            var listSaved = LoadItemsProductAPI();


            
            return View(listSaved[id]);
        }
         [Authorize]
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
      
         [Authorize]
        public async Task<ActionResult> EntitySeriesAsync(string id = "")
        {
            List<FurnitureCommon.SeriesEntity> listSaved = null;
            object olistSaved = MemoryCache.Default.Get("EntitySeriesAsync");
            if (olistSaved == null)
            {
                List<FurnitureCommon.SeriesEntity> seriesList = new List<FurnitureCommon.SeriesEntity>();
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.BaseUrl, SSettings.Customer, SSettings.ClientId, SSettings.UserPassword, SSettings.DirectApiClientId, SSettings.DirectApiKey, SSettings.ShipToAddress, SSettings.Warehouse))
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
         [Authorize]
        public ActionResult AshelyWithNoImages()
        {   
            return View(new FurnitureDatabase.FDatabase().GetSKUsWithNoImages());
        }

         [Authorize]
        public ActionResult AllColors()
        {
            var database = new FurnitureDatabase.FDatabase();
            var model = new AllColorsViewModel();
            model.colors = database.GetAllColorsFromProductImported().OrderBy(x => x.Color).ToList();

            model.colorsWithoutHexAndSwatch = model.colors.Where(x => string.IsNullOrEmpty(x.HexColor) && string.IsNullOrEmpty(x.SwatchURL)).ToList();
            /*foreach(var color in colorSwatchs)
            {
                
            }*/

            return View(model);
        }

         [Authorize]
        public ActionResult BigCommerceListDetails(string id)
        {
            string key = "BigCommerceListby3All";
            List<FurnitureCommon.MainProductDirect> mains = null;
            object omains = MemoryCache.Default.Get(key);
             
            if (omains == null)
            {
                var db = new FurnitureDatabase.FDatabase();
                if (SSettings.UseNewVersion)
                {
                    mains = db.GetProductsDirectDateAvailableCustomer(SSettings.Customer, SSettings.IgnoreSKUs, SSettings.IgnoreSeriesExport, checkDateAvail: false);// SSettings.IgnoreCategoriesExport
                    mains = new GroupProducts().FillSingleProduct(mains, ready4Export: false, SSettings.IgnoreCategories);
                    mains = new GroupProducts().GroupByAll2All(mains);
                }
                else
                {
                 mains = new FurnitureDatabase.FDatabase().GetGroupedProductsDirect(id, SSettings.IgnoreSKUs, SSettings.IgnoreCategories);
                 mains = new GroupProducts().Convert(mains);
                }
                  
                
                 MemoryCache.Default.AddOrGetExisting(key, mains, DateTime.Now.AddMinutes(60));
                //mains = new FurnitureDatabase.FDatabase().GetGroupedProductsDirect(id, SSettings.IgnoreSKUs, SSettings.IgnoreCategories);
                //mains = new GroupProducts().Convert(mains);

            }
            else
            {
                mains = omains as List<FurnitureCommon.MainProductDirect>;
            }

            ProductDirect prod = null;
            foreach (var m in mains)
            {
                if(m.Info.sku==id)
                {
                    prod = m.Info;
                    break;
                }

                prod = m.Entities.FirstOrDefault(p => p.sku == id);
                if (prod != null)
                {
                    break;
                }
            }

            return View(prod);
        }


        [Authorize]
        public ActionResult BigCommerceList(string id = "by3All", string showerrors = "0", bool checkDateAvail = false, bool express = false)
        {
            ViewData["id"] = id;

            ViewBag.ShowErrors = (showerrors != "0") ? "1" : "0";

            List<FurnitureCommon.MainProductDirect> mains1 = null;
            object omains = MemoryCache.Default.Get("BigCommerceList" + id);

            if (omains == null)
            {
                //mains1 = new FurnitureDatabase.FDatabase().GetGroupedProductsDirect(id, SSettings.IgnoreSKUs, SSettings.IgnoreCategories);
                //mains1 = new FurnitureCommon.GroupProducts().Convert(mains);

                var db = new FurnitureDatabase.FDatabase();
                if (SSettings.UseNewVersion)
                {
                    mains1 = db.GetProductsDirectDateAvailableCustomer(SSettings.Customer, SSettings.IgnoreSKUs, SSettings.IgnoreSeriesExport, checkDateAvail: false);// SSettings.IgnoreCategoriesExport
                    mains1 = new GroupProducts().FillSingleProduct(mains1, ready4Export: false, SSettings.IgnoreCategories);
                    mains1 = new GroupProducts().GroupByAll2All(mains1);
                }
                else
                {
                    mains1 = db.GetProductsDirectDateAvailable(SSettings.IgnoreSKUs, null, SSettings.IgnoreSeriesExport, false);// SSettings.IgnoreCategoriesExport



                    mains1 = new GroupProducts().FillSingleProduct(mains1, ready4Export: false, SSettings.IgnoreCategories);
                    mains1 = new GroupProducts().GroupByAll2All(mains1);
                }




                MemoryCache.Default.AddOrGetExisting("BigCommerceList" + id, mains1, DateTime.Now.AddMinutes(60));


            }
            else
            {
                mains1 = omains as List<FurnitureCommon.MainProductDirect>;
            }

            if (showerrors == "1")
            {
                List<FurnitureCommon.MainProductDirect> mainserrors = new List<MainProductDirect>();

                foreach (var m in mains1)
                {
                    if (m.Entities.Where(pp => pp.SyncError != null).Count() > 0)
                    {
                        mainserrors.Add(m);
                    }
                    else
                    if (m.Info.SyncError != null)
                    {
                        mainserrors.Add(m);
                    }
                }
                mains1 = mainserrors;
            }
            if (showerrors == "2")
            {
                List<FurnitureCommon.MainProductDirect> mainserrors = new List<MainProductDirect>();

                foreach (var m in mains1)
                {
                    if (m.Entities.Where(pp => pp.SyncError != null).Count() > 0)
                    {
                        bool willAdd = false;
                        foreach (var item in m.Entities)
                        {
                            if (Utils.CheckExportError(item.SyncError))
                            {
                                willAdd = true;
                                break;
                            }

                        }
                        if (willAdd)
                        {
                            mainserrors.Add(m);
                        }
                    }
                    else
                    if (m.Info.SyncError != null)
                    {
                        if (Utils.CheckExportError(m.Info.SyncError))
                        {
                            mainserrors.Add(m);
                        }
                    }
                }

                mains1 = mainserrors;
            }

            if (checkDateAvail)
            {
                List<FurnitureCommon.MainProductDirect> mainCheckAvailableDate = new List<MainProductDirect>();
                var timeNow = DateTime.Now.AddDays(-2);
                foreach (var m in mains1)
                {
                    List<ProductDirect> availableList = new List<ProductDirect>();
                    ProductavailabilityinfoDirect availInfo = null;
                    foreach (var item in m.Entities)
                    {
                        availInfo = item.productAvailabilityInfo.FirstOrDefault();
                        if (availInfo.firstDate != null)
                        {
                            if (availInfo.firstDate < timeNow)
                            {
                                availableList.Add(item);


                            }
                        }
                    }
                    m.Entities = availableList;
                    if (m.Info.productAvailabilityInfo != null)
                    {
                        availInfo = m.Info.productAvailabilityInfo.FirstOrDefault();
                        if (availInfo != null)
                        {
                            if (availInfo.firstDate < timeNow)
                            {
                                mainCheckAvailableDate.Add(m);
                            }
                        }
                    }


                }
                mains1 = mainCheckAvailableDate;
            }

            if (express)
            {
                List<FurnitureCommon.MainProductDirect> mainExpress = new List<MainProductDirect>();

                foreach (var m in mains1)
                {
                    List<ProductDirect> availableList = new List<ProductDirect>();
                    foreach (var item in m.Entities)
                    {
                        if (item.isExpressShip)
                        {
                            availableList.Add(item);
                        }
                    }
                    m.Entities = availableList;

                    if (m.Info.isExpressShip)
                    {
                        mainExpress.Add(m);
                    }
                }

                mains1 = mainExpress;
            }
         
            var pv = new PageViewModel(mains1.Count, 0, 99999);

            var model = new ProductDirectListViewModel
            {
                EntityList = mains1,
                PageViewModel = pv
            };
             
            return View(model);
        }

         [Authorize]
        public ActionResult BigCommerceCoasterList(string id = "by3All",string showerrors="0",bool checkDateAvail=false)
        {
            ViewData["id"] = id;
            
            ViewBag.ShowErrors = (showerrors!="0")?"1":"0";

            List<FurnitureCommon.MainProductDirect> mains1 = null;
            object omains = MemoryCache.Default.Get("BigCommerceListCoaster" + id);

            if (omains == null)
            {
                //mains1 = new FurnitureDatabase.FDatabase().GetGroupedProductsDirect(id, SSettings.IgnoreSKUs, SSettings.IgnoreCategories);
                //mains1 = new FurnitureCommon.GroupProducts().Convert(mains);
                
                    var db = new FurnitureDatabase.FDatabase();
                if (SSettings.UseNewVersion)
                {
                    mains1 = db.GetProductsDirectDateAvailableCustomer(SSettings.Customer, SSettings.IgnoreSKUs, SSettings.IgnoreSeriesExport, checkDateAvail: false);// SSettings.IgnoreCategoriesExport
                        
                 

                    mains1 = new GroupProducts().FillSingleProduct(mains1, ready4Export: false, SSettings.IgnoreCategories);
                    mains1 = new GroupProducts().GroupByAll2All(mains1);

                       mains1 = mains1.FindAll(c => c.Info.sku.StartsWith("CST-"));
                }
                else
                {
                    mains1 = db.GetProductsDirectDateAvailable( SSettings.IgnoreSKUs,null,SSettings.IgnoreSeriesExport,false);// SSettings.IgnoreCategoriesExport
                    
               

                    mains1 = new GroupProducts().FillSingleProduct(mains1, ready4Export: false, SSettings.IgnoreCategories);
                    mains1 = new GroupProducts().GroupByAll2All(mains1);

                    mains1 = mains1.FindAll(c => c.Info.sku.StartsWith("CST-"));
                }
                  
                   

                
                MemoryCache.Default.AddOrGetExisting("BigCommerceListCoaster" + id, mains1, DateTime.Now.AddMinutes(60));


            }
            else
            {
                mains1 = omains as List<FurnitureCommon.MainProductDirect>;
            }
            
            if (showerrors=="1")
            {
                List<FurnitureCommon.MainProductDirect> mainserrors = new List<MainProductDirect>();

                foreach(var m in mains1)
                {
                    if(m.Entities.Where(pp=>pp.SyncError!=null).Count()>0)
                    {
                        mainserrors.Add(m);
                    }else
                    if(m.Info.SyncError!=null)
                    {
                        mainserrors.Add(m);
                    }
                }
                mains1 = mainserrors;
            }
            if (showerrors == "2")
            {
                List<FurnitureCommon.MainProductDirect> mainserrors = new List<MainProductDirect>();

                foreach (var m in mains1)
                {
                    if (m.Entities.Where(pp => pp.SyncError != null).Count() > 0)
                    {
                        bool willAdd = false;
                        foreach(var item in m.Entities)
                        {
                            if (Utils.CheckExportError(item.SyncError))
                            {
                                willAdd = true;
                                break;
                            }

                        }
                        if (willAdd)
                        {
                            mainserrors.Add(m);
                        }
                    }
                    else
                    if (m.Info.SyncError != null)
                    {
                        if(  Utils.CheckExportError(m.Info.SyncError)  )
                        {
                            mainserrors.Add(m);
                        }
                    }
                }

                mains1 = mainserrors;
            }

            if(checkDateAvail)
            {
                List<FurnitureCommon.MainProductDirect> mainCheckAvailableDate = new List<MainProductDirect>();
                var timeNow =  DateTime.Now.AddDays(-2);
                foreach(var m in mains1)
                {
                      List<ProductDirect> availableList = new List<ProductDirect>();
                    ProductavailabilityinfoDirect availInfo = null;
                      foreach(var item in m.Entities)
                      {
                         availInfo = item.productAvailabilityInfo.FirstOrDefault();
                        if (availInfo.firstDate != null)
                        {
                            if (availInfo.firstDate < timeNow)
                            {
                                availableList.Add(item);
                                
                               
                            }
                        }
                      }
                      m.Entities = availableList;
                      if (m.Info.productAvailabilityInfo != null)
                      {
                        availInfo = m.Info.productAvailabilityInfo.FirstOrDefault();
                        if (availInfo != null)
                        {
                            if (availInfo.firstDate < timeNow)
                            {
                                mainCheckAvailableDate.Add(m);
                            }
                        }
                      }

                      
                }

                mains1 = mainCheckAvailableDate;
            }

            var pv = new PageViewModel(mains1.Count, 0, 99999);

            var model = new ProductDirectListViewModel
            {
                EntityList = mains1,
                PageViewModel = pv
            };
             
            return View("~/Views/Home/BigCommerceList.cshtml",model);
        }



         [Authorize]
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
         [Authorize]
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
        [Authorize]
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
         [Authorize]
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
         [Authorize]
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
         [Authorize]
        public ActionResult CategoryHierarchy()
        {
            var model = new Furniture5.Models.CategoryWithChildrenViewModel();
            var listCats = new FurnitureDatabase.FDatabase().GetHierarchyCategoriesDirectVer1();
            model.FillData(listCats);

            return View(model);
        }
         [Authorize]
        public ActionResult CategoryHierarchyV2()
        {
            var listCats = new FurnitureDatabase.FDatabase().GetHierarchyCategoriesDirectVer2();
            return View(listCats);
        }
        #endregion

        #region Inventory

       
        public ActionResult EntityProductIsotop(string id)
        {
            return View("");
        }

        private List<Readcrumb> GetReadcrumb(string filter, bool addAll = false)
        {
            var readcrumbList = new List<Readcrumb>();
            string[] categories = filter.Split('-');

            foreach (var category in categories)
            {
                var readcrumb = new Readcrumb();
                readcrumb.Name = category.Trim();

                if (readcrumbList.Count == 0)
                {
                    readcrumb.Link = "/" + category.Trim();
                }
                else
                {
                    for(int i = 0; i < readcrumbList.Count; i++)
                    {
                        if (i == 0)
                        {
                            readcrumb.Link = "/" + readcrumbList[i].Name;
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

            if (addAll)
            {
                var readcrumbAll = new Readcrumb();
                readcrumbAll.Name = "All";
                readcrumbAll.Link = "/All - All - All";

                readcrumbList.Insert(0, readcrumbAll);
            }

            return readcrumbList;
        }
         
        public ActionResult EntityInventory(string id)
        {
            ViewBag.GetLastAshelyUpdateDate = new FurnitureDatabase.FDatabase().GetLastAshelyUpdateDate();
            CacheSetting.GetAllProductsDirect();
            if (id != null)
            {
                id = id.Replace("xxx", "&");
            }

            bool isAll = id == "All - All - All";

            if (String.IsNullOrEmpty(id)) id = "Bedroom";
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
            var avalableList = CacheSetting.ProductsAvalable();
            var prodsDTO = CacheSetting.GetProducts();
            var categories = new List<CategoryDTO>();
            categories = inventoryViewModel.Categories = CacheSetting.GetCategories();

            var search = "";
            if (!String.IsNullOrEmpty(id))
            {
                search = id.Replace(" - All", "").Replace("All -", "").Replace("All", "");
                if (!string.IsNullOrEmpty(search))
                {
                    var searchWintoutSpase = search.Replace(" - ", "-");

                    prodsDTO = prodsDTO.Where(x => x.CategoryWondersign.Replace("  ", " ").Contains(search)
                    || x.CategoryWondersign.Replace("  ", " ").Contains(searchWintoutSpase)).ToList();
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

            List<ProductDirect> mains = CacheSetting.GetAllProductsDirect();
            foreach (var prod in prodsDTO)
            {
                var prodFull = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(prod.FullData);
                var avalableItem = avalableList.Where(x => x.Sku == prod.Sku).First();

                var dimensions = "";
                //26.5W x 4.5H x 14.25D
               
                var productDirect = mains.Where(x => x.ComplexSku == prod.ComplexSku).First();

                string outOfStockDate = "";
                int outOfStockInt = 0;
                bool isOutOfStock = false;

                if (productDirect != null)
                {
                    if (productDirect.productAvailabilityInfo.Length > 0)
                    {
                        outOfStockDate = productDirect.productAvailabilityInfo[0].firstDate.ToString();
                        outOfStockInt = productDirect.productAvailabilityInfo[0].firstDateQty;
                        isOutOfStock = productDirect.productAvailabilityInfo[0].isOutOfStock;

                        if (outOfStockDate != "")
                        {

                        }
                    }
                }

                if (!isOutOfStock && Convert.ToDateTime(outOfStockDate) < DateTime.Now)
                {

                    if (prodFull.standardWidth != 0)
                    {
                        dimensions += prodFull.standardWidth + "W x ";
                    }
                    if (prodFull.standardHeight != 0)
                    {
                        dimensions += prodFull.standardHeight + "H x ";
                    }
                    if (prodFull.standardDepth != 0)
                    {
                        dimensions += prodFull.standardDepth + "D";
                    }

                    var inventoryModel = new FurnitureDatabase.Model.InventoryModel
                    {
                        Name = prodFull.alternateDescription3,
                        //Sku = avalableItem.Sku,
                        Image = prodFull.image,
                        Avalable = avalableItem.Quantity,
                        Price = avalableItem.Price,
                        Dimensions = dimensions,
                        Width = prodFull.standardShippingWidth,
                        Height = prodFull.standardShippingHeight,
                        Depth = prodFull.standardShippingDepth,
                        ComlexSku = prod.ComplexSku
                    };

                    if (String.IsNullOrEmpty(inventoryModel.Image) && prodFull.imageSet.Length > 0)
                    {
                        inventoryModel.Image = prodFull.imageSet[0];
                    }

                    int changed = (int)new FurnitureDatabase.FDatabase().GetQuantityChanged(avalableItem.Sku).Item2;

                    if (changed == 0) inventoryModel.Changed = "";
                    else inventoryModel.Changed = changed > 0 ? " (+" + changed.ToString() + ")" : " (" + changed.ToString() + ")";

                    inventoryViewModel.ProductInventoryListAll.Add(inventoryModel);
                }
            }

            inventoryViewModel.ProductInventoryListAll
                = inventoryViewModel.ProductInventoryListAll.OrderByDescending(o => o.Avalable).ToList();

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
            inventoryViewModel.ProductInventoryListAll = inventoryViewModel.ProductInventoryListAll.Where(l => l.Avalable > 0 && !String.IsNullOrEmpty(l.Image)).ToList();

            inventoryViewModel.ProductInventoryList = inventoryViewModel.ProductInventoryListAll.Take(50).ToList();

            Session["ProductInventoryListAll"] = inventoryViewModel.ProductInventoryListAll;
            Session["pageId"] = "0";
            return View(inventoryViewModel);
        }
    
        public ActionResult OutOfStockReportToday(string id)
        {
              var outOfStock = new Stock.OutOfStock();
              outOfStock.SendEmails();

            return View("");
        }
 
        public ActionResult SendSubscribedToday(string id)
        {
            var outOfStock = new Stock.OutOfStock();
            outOfStock.SendEmails(true);

            return View("");
        }

        /*  public async Task<ActionResult> GregImport()
          {
              await ImportGreg.LoadAsync();
              return View("");
          }*/
       
        public ActionResult OutOfStockReport(string id)
        {
            ViewBag.GetLastAshelyUpdateDate = new FurnitureDatabase.FDatabase().GetLastAshelyUpdateDate();
            List<ProductDirect> mains = CacheSetting.GetAllProductsDirect();

            if (id != null)
            {
                id = id.Replace("xxx", "&");
            }

            bool isAll = id == "All - All - All";

            if (String.IsNullOrEmpty(id)) id = "Bedroom";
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
            var avalableList = CacheSetting.ProductsAvalable();
            var prodsDTO = (List<ProductImportedDTO>)db.GetProductAll();
            var categories = new List<CategoryDTO>();
            categories = inventoryViewModel.Categories = CacheSetting.GetCategories();

            var search = "";
            if (!String.IsNullOrEmpty(id))
            {
                search = id.Replace(" - All", "").Replace("All -", "").Replace("All", "");
                if (!string.IsNullOrEmpty(search))
                {
                    var searchWintoutSpase = search.Replace(" - ", "-");

                    prodsDTO = prodsDTO.Where(x => x.CategoryWondersign.Replace("  ", " ").Contains(search) 
                    || x.CategoryWondersign.Replace("  ", " ").Contains(searchWintoutSpase)).ToList();
                }
            }

            if (String.IsNullOrEmpty(search))
            {
                bool isSelected = false;

                int k = 0;

                foreach (var category in categories)
                {
                    isSelected = k == 0 && !isAll; k++;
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

                var productDirect = mains.Where(x => x.ComplexSku == prod.ComplexSku).First();

                string outOfStockDate = "";
                int outOfStockInt = 0;
                bool isOutOfStock = false;
                if (productDirect != null)
                {
                    if (productDirect.productAvailabilityInfo.Length > 0)
                    {
                        outOfStockDate = productDirect.productAvailabilityInfo[0].firstDate.ToString();
                        outOfStockInt = productDirect.productAvailabilityInfo[0].firstDateQty;
                        isOutOfStock = productDirect.productAvailabilityInfo[0].isOutOfStock;
                        
                        if(outOfStockDate != "")
                        {

                        }
                    }
                }

                if (outOfStockDate != "" && Convert.ToDateTime(outOfStockDate).Date > DateTime.Now.Date)
                {
                    var dimensions = "";
                    //26.5W x 4.5H x 14.25D

                    if (prodFull.standardWidth != 0)
                    {
                        dimensions += prodFull.standardWidth + "W x ";
                    }
                    if (prodFull.standardHeight != 0)
                    {
                        dimensions += prodFull.standardHeight + "H x ";
                    }
                    if (prodFull.standardDepth != 0)
                    {
                        dimensions += prodFull.standardDepth + "D";
                    }

                    var inventoryModel = new InventoryModel
                    {
                        Name = prodFull.alternateDescription3,
                        Subscribe = prod.Subscribe == null ? false : (bool)prod.Subscribe,
                        Sku = avalableItem.Sku,
                        Image = prodFull.image,
                        Avalable = avalableItem.Quantity,
                        Price = avalableItem.Price,
                        Dimensions = dimensions,
                        Width = prodFull.standardShippingWidth,
                        Height = prodFull.standardShippingHeight,
                        Depth = prodFull.standardShippingDepth,
                        ComlexSku = prod.ComplexSku,
                        IsOutOfStock = isOutOfStock,
                        FirtsAvalable = outOfStockInt,
                        FirtsAvalableDateTime = outOfStockDate
                    };

                    if (String.IsNullOrEmpty(inventoryModel.Image) && prodFull.imageSet.Length > 0)
                    {
                        inventoryModel.Image = prodFull.imageSet[0];
                    }

                    int changed = (int)new FurnitureDatabase.FDatabase().GetQuantityChanged(avalableItem.Sku).Item2;

                    if (changed == 0) inventoryModel.Changed = "";
                    else inventoryModel.Changed = changed > 0 ? " (+" + changed.ToString() + ")" : " (" + changed.ToString() + ")";

                    inventoryViewModel.ProductInventoryListAll.Add(inventoryModel);
                }
            }

            inventoryViewModel.ProductInventoryListAll
                = inventoryViewModel.ProductInventoryListAll.OrderBy(o => o.FirtsAvalableDateTime).ToList();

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
                        if (!isAll) isSelected = category.CategoryId.ToString() == inventoryViewModel.CategoryLivel1Id;
                        inventoryViewModel.CategoryList.Add(new SelectListItem { Text = category.CategoryName, Value = category.CategoryId.ToString(), Selected = isSelected });
                    }

                }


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
            inventoryViewModel.ProductInventoryListAll = inventoryViewModel.ProductInventoryListAll.Where(l =>/*l.Avalable > 0 &&*/ !String.IsNullOrEmpty(l.Image)).ToList();

            inventoryViewModel.ProductInventoryList = inventoryViewModel.ProductInventoryListAll.Take(50).ToList();

            Session["ProductInventoryListAll"] = inventoryViewModel.ProductInventoryListAll;

            Session["pageId"] = "0";
            return View(inventoryViewModel);
        }

        public ActionResult OutOfStockReportSubscribedToday(string id)
        {
            ViewBag.GetLastAshelyUpdateDate = new FurnitureDatabase.FDatabase().GetLastAshelyUpdateDate();
            List<ProductDirect> mains = CacheSetting.GetAllProductsDirect();

            if (id != null)
            {
                id = id.Replace("xxx", "&");
            }

            if (String.IsNullOrEmpty(id)) id = "All - All - All";
            bool isAll = id == "All - All - All";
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
            var avalableList = CacheSetting.ProductsAvalable();
            var prodsDTO = (List<ProductImportedDTO>)db.GetProductAll();
            var categories = new List<CategoryDTO>();
            categories = inventoryViewModel.Categories = CacheSetting.GetCategories();

            var search = "";
            if (!String.IsNullOrEmpty(id))
            {
                search = id.Replace(" - All", "").Replace("All -", "").Replace("All", "");
                if (!string.IsNullOrEmpty(search))
                {
                    var searchWintoutSpase = search.Replace(" - ", "-");

                    prodsDTO = prodsDTO.Where(x => x.CategoryWondersign.Replace("  ", " ").Contains(search)
                    || x.CategoryWondersign.Replace("  ", " ").Contains(searchWintoutSpase)).ToList();
                }
            }

            if (String.IsNullOrEmpty(search))
            {
                bool isSelected = false;

                int k = 0;

                foreach (var category in categories)
                {
                    isSelected = k == 0 && !isAll; k++;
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

                var productDirect = mains.Where(x => x.ComplexSku == prod.ComplexSku).First();

                string outOfStockDate = "";
                int outOfStockInt = 0;
                bool isOutOfStock = false;
                if (productDirect != null)
                {
                    if (productDirect.productAvailabilityInfo.Length > 0)
                    {
                        outOfStockDate = productDirect.productAvailabilityInfo[0].firstDate.ToString();
                        outOfStockInt = productDirect.productAvailabilityInfo[0].firstDateQty;
                        isOutOfStock = productDirect.productAvailabilityInfo[0].isOutOfStock;

                        if (outOfStockDate != "")
                        {

                        }
                    }
                }

                if (outOfStockDate != ""
                    && Convert.ToDateTime(outOfStockDate).Date.Year == 2022
                    && Convert.ToDateTime(outOfStockDate).Date.Month == 04
                    && Convert.ToDateTime(outOfStockDate).Date.Day == 01)
                {
                    var dimensions = "";
                    //26.5W x 4.5H x 14.25D

                    if (prodFull.standardWidth != 0)
                    {
                        dimensions += prodFull.standardWidth + "W x ";
                    }
                    if (prodFull.standardHeight != 0)
                    {
                        dimensions += prodFull.standardHeight + "H x ";
                    }
                    if (prodFull.standardDepth != 0)
                    {
                        dimensions += prodFull.standardDepth + "D";
                    }

                    var inventoryModel = new InventoryModel
                    {
                        Name = prodFull.alternateDescription3,
                        Subscribe = prod.Subscribe == null ? false : (bool)prod.Subscribe,
                        Sku = avalableItem.Sku,
                        Image = prodFull.image,
                        Avalable = avalableItem.Quantity,
                        Price = avalableItem.Price,
                        Dimensions = dimensions,
                        Width = prodFull.standardShippingWidth,
                        Height = prodFull.standardShippingHeight,
                        Depth = prodFull.standardShippingDepth,
                        ComlexSku = prod.ComplexSku,
                        IsOutOfStock = isOutOfStock,
                        FirtsAvalable = outOfStockInt,
                        FirtsAvalableDateTime = outOfStockDate
                    };

                    if (String.IsNullOrEmpty(inventoryModel.Image) && prodFull.imageSet.Length > 0)
                    {
                        inventoryModel.Image = prodFull.imageSet[0];
                    }

                    int changed = (int)new FurnitureDatabase.FDatabase().GetQuantityChanged(avalableItem.Sku).Item2;

                    if (changed == 0) inventoryModel.Changed = "";
                    else inventoryModel.Changed = changed > 0 ? " (+" + changed.ToString() + ")" : " (" + changed.ToString() + ")";

                    inventoryViewModel.ProductInventoryListAll.Add(inventoryModel);
                }
            }

            inventoryViewModel.ProductInventoryListAll
                = inventoryViewModel.ProductInventoryListAll.OrderBy(o => o.FirtsAvalableDateTime).ToList();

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
                        if (!isAll) isSelected = category.CategoryId.ToString() == inventoryViewModel.CategoryLivel1Id;
                        inventoryViewModel.CategoryList.Add(new SelectListItem { Text = category.CategoryName, Value = category.CategoryId.ToString(), Selected = isSelected });
                    }

                }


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

            inventoryViewModel.ReadcrumbList = GetReadcrumb(isAll ? "" : id, true);
            inventoryViewModel.ProductInventoryListAll = inventoryViewModel.ProductInventoryListAll.Where(l =>/*l.Avalable > 0 &&*/ !String.IsNullOrEmpty(l.Image)).ToList();

            inventoryViewModel.ProductInventoryList = inventoryViewModel.ProductInventoryListAll.Take(50).ToList();

            Session["ProductInventoryListAll"] = inventoryViewModel.ProductInventoryListAll;

            Session["pageId"] = "0";
            return View(inventoryViewModel);
        }

        public ActionResult NewProducts(string id)
        {
            ViewBag.GetLastAshelyUpdateDate = new FurnitureDatabase.FDatabase().GetLastAshelyUpdateDate();
            List<ProductDirect> mains = CacheSetting.GetAllProductsDirect();
            if (id != null)
            {
                id = id.Replace("xxx", "&");
            }

            if (String.IsNullOrEmpty(id)) id = "All - All - All";
            bool isAll = id == "All - All - All";

           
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
            var avalableList = CacheSetting.ProductsAvalable();
            var prodsDTO = CacheSetting.GetProducts();
            var categories = new List<CategoryDTO>();
            categories = inventoryViewModel.Categories = CacheSetting.GetCategories();

            var search = "";
            if (!String.IsNullOrEmpty(id))
            {
                search = id.Replace(" - All", "").Replace("All -", "").Replace("All", "");
                if (!string.IsNullOrEmpty(search))
                {
                    var searchWintoutSpase = search.Replace(" - ", "-");

                    prodsDTO = prodsDTO.Where(x => x.CategoryWondersign.Replace("  ", " ").Contains(search)
                    || x.CategoryWondersign.Replace("  ", " ").Contains(searchWintoutSpase)).ToList();
                }
            }

            if (String.IsNullOrEmpty(search))
            {
                bool isSelected = false;

                int k = 0;

                foreach (var category in categories)
                {
                    isSelected = k == 0 && !isAll; k++;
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

            var ignoreCategories = SSettings.IgnoreCategories;
            foreach (var prod in prodsDTO)
            {
                int k = 0;
                if (!String.IsNullOrEmpty(prod.Category))
                {
                    if (ignoreCategories != null)
                    {
                        foreach (var sIgnore in ignoreCategories)
                        {
                            if (prod.Category.StartsWith(sIgnore))
                            {
                                k++;
                                continue;
                            }
                        }
                    }
                }

                if (k > 0) continue;

                var prodFull = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(prod.FullData);
                var avalableItem = avalableList.Where(x => x.Sku == prod.Sku).First();

                var productDirect = mains.Where(x => x.ComplexSku == prod.ComplexSku).First();

                string outOfStockDate = "";
                int outOfStockInt = 0;
                bool isOutOfStock = false;
                if (productDirect != null)
                {
                    if (productDirect.productAvailabilityInfo.Length > 0)
                    {
                        outOfStockDate = productDirect.productAvailabilityInfo[0].firstDate.ToString();
                        outOfStockInt = productDirect.productAvailabilityInfo[0].firstDateQty;
                        isOutOfStock = productDirect.productAvailabilityInfo[0].isOutOfStock;

                        if (outOfStockDate != "")
                        {

                        }
                    }
                }

                if (outOfStockDate != ""
                    && Convert.ToDateTime(outOfStockDate).Date.Year == 2022
                    && Convert.ToDateTime(outOfStockDate).Date.Month == 04
                    && Convert.ToDateTime(outOfStockDate).Date.Day == 01)
                {
                    var dimensions = "";
                    //26.5W x 4.5H x 14.25D

                    if (prodFull.standardWidth != 0)
                        dimensions += prodFull.standardWidth + "W x ";
                    {
                    }
                    if (prodFull.standardHeight != 0)
                    {
                        dimensions += prodFull.standardHeight + "H x ";
                    }
                    if (prodFull.standardDepth != 0)
                    {
                        dimensions += prodFull.standardDepth + "D";
                    }

                    var inventoryModel = new InventoryModel
                    {
                        Name = prodFull.alternateDescription3,
                        //Sku = avalableItem.Sku,
                        Image = prodFull.image,
                        Avalable = avalableItem.Quantity,
                        Price = avalableItem.Price,
                        Dimensions = dimensions,
                        Width = prodFull.standardShippingWidth,
                        Height = prodFull.standardShippingHeight,
                        Depth = prodFull.standardShippingDepth,
                        ComlexSku = prod.ComplexSku,
                        IsOutOfStock = isOutOfStock,
                        FirtsAvalable = outOfStockInt,
                        FirtsAvalableDateTime = outOfStockDate
                    };

                    if (String.IsNullOrEmpty(inventoryModel.Image) && prodFull.imageSet.Length > 0)
                    {
                        inventoryModel.Image = prodFull.imageSet[0];
                    }

                    int changed = (int)new FurnitureDatabase.FDatabase().GetQuantityChanged(avalableItem.Sku).Item2;

                    if (changed == 0) inventoryModel.Changed = "";
                    else inventoryModel.Changed = changed > 0 ? " (+" + changed.ToString() + ")" : " (" + changed.ToString() + ")";

                    if(inventoryModel.Avalable > 0)
                        inventoryViewModel.ProductInventoryListAll.Add(inventoryModel);

                    inventoryViewModel.ProductInventoryListAll = inventoryViewModel.ProductInventoryListAll.OrderByDescending(o => o.Avalable).ToList();
                }
            }

            inventoryViewModel.ProductInventoryListAll
                = inventoryViewModel.ProductInventoryListAll.OrderBy(o => o.FirtsAvalableDateTime).ToList();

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
                        if (!isAll) isSelected = category.CategoryId.ToString() == inventoryViewModel.CategoryLivel1Id;
                        inventoryViewModel.CategoryList.Add(new SelectListItem { Text = category.CategoryName, Value = category.CategoryId.ToString(), Selected = isSelected });
                    }

                }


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

            inventoryViewModel.ReadcrumbList = GetReadcrumb(isAll ? "" : id, true);
            inventoryViewModel.ProductInventoryListAll = inventoryViewModel.ProductInventoryListAll.Where(l =>/*l.Avalable > 0 &&*/ !String.IsNullOrEmpty(l.Image)).ToList();

            inventoryViewModel.ProductInventoryList = inventoryViewModel.ProductInventoryListAll.Take(50).ToList();

            Session["ProductInventoryListAll"] = inventoryViewModel.ProductInventoryListAll;

            Session["pageId"] = "0";
            return View(inventoryViewModel);
        }

        public JsonResult UpdateSubscribe(string id)
        {
            var productInventoryListAll = (List<InventoryModel>)Session["ProductInventoryListAll"];

            for (int i = 0; i < productInventoryListAll.Count; i++)
            {
                if (productInventoryListAll[i].Sku == id)
                {
                    productInventoryListAll[i].Subscribe = productInventoryListAll[i].Subscribe == null ? true : !productInventoryListAll[i].Subscribe;
                    Session["ProductInventoryListAll"] = productInventoryListAll;
                    break;
                }
            }

            new FurnitureDatabase.FDatabase().ProductAvalableSubscribeUpdate(id);

            return Json("");
        }

        public ActionResult GetSubscribed(string id)
        {
            ViewBag.GetLastAshelyUpdateDate = new FurnitureDatabase.FDatabase().GetLastAshelyUpdateDate();
            List<ProductDirect> mains = CacheSetting.GetAllProductsDirect();

            if (id != null)
            {
                id = id.Replace("xxx", "&");
            }

            if (String.IsNullOrEmpty(id)) id = "All - All - All";
            bool isAll = id == "All - All - All";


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
            var avalableList = CacheSetting.ProductsAvalable();
            List<ProductImportedDTO> prodsDTO = db.GetProductAll().Where(p=>p.Subscribe != null).ToList();
            var categories = new List<CategoryDTO>();
            categories = inventoryViewModel.Categories = CacheSetting.GetCategories();

            var search = "";
            if (!String.IsNullOrEmpty(id))
            {
                search = id.Replace(" - All", "").Replace("All -", "").Replace("All", "");
                if (!string.IsNullOrEmpty(search))
                {
                    var searchWintoutSpase = search.Replace(" - ", "-");

                    prodsDTO = prodsDTO.Where(x => x.CategoryWondersign.Replace("  ", " ").Contains(search)
                    || x.CategoryWondersign.Replace("  ", " ").Contains(searchWintoutSpase)).ToList();
                }
            }

            if (String.IsNullOrEmpty(search))
            {
                bool isSelected = false;

                int k = 0;

                foreach (var category in categories)
                {
                    isSelected = k == 0 && !isAll; k++;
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

            var ignoreCategories = SSettings.IgnoreCategories;
            foreach (var prod in prodsDTO)
            {
                int k = 0;
                if (!String.IsNullOrEmpty(prod.Category))
                {
                    if (ignoreCategories != null)
                    {
                        foreach (var sIgnore in ignoreCategories)
                        {
                            if (prod.Category.StartsWith(sIgnore))
                            {
                                k++;
                                continue;
                            }
                        }
                    }
                }

                if (k > 0) continue;

                var prodFull = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(prod.FullData);
                var avalableItem = avalableList.Where(x => x.Sku == prod.Sku).First();

                var productDirect = mains.Where(x => x.ComplexSku == prod.ComplexSku).First();

                string outOfStockDate = "";
                int outOfStockInt = 0;
                bool isOutOfStock = false;
                if (productDirect != null)
                {
                    if (productDirect.productAvailabilityInfo.Length > 0)
                    {
                        outOfStockDate = productDirect.productAvailabilityInfo[0].firstDate.ToString();
                        outOfStockInt = productDirect.productAvailabilityInfo[0].firstDateQty;
                        isOutOfStock = productDirect.productAvailabilityInfo[0].isOutOfStock;

                        if (outOfStockDate != "")
                        {

                        }
                    }
                }
                
                if (outOfStockDate != "" && (bool)prod.Subscribe 
                    && Convert.ToDateTime(outOfStockDate).Date.Year == 2022
                    && Convert.ToDateTime(outOfStockDate).Date.Month == 04
                    && Convert.ToDateTime(outOfStockDate).Date.Day == 01)
                {
                    var dimensions = "";
                    //26.5W x 4.5H x 14.25D

                    if (prodFull.standardWidth != 0)
                        dimensions += prodFull.standardWidth + "W x ";
                    {
                    }
                    if (prodFull.standardHeight != 0)
                    {
                        dimensions += prodFull.standardHeight + "H x ";
                    }
                    if (prodFull.standardDepth != 0)
                    {
                        dimensions += prodFull.standardDepth + "D";
                    }

                    var inventoryModel = new InventoryModel
                    {
                        Name = prodFull.alternateDescription3,
                        //Sku = avalableItem.Sku,
                        Image = prodFull.image,
                        Avalable = avalableItem.Quantity,
                        Price = avalableItem.Price,
                        Dimensions = dimensions,
                        Width = prodFull.standardShippingWidth,
                        Height = prodFull.standardShippingHeight,
                        Depth = prodFull.standardShippingDepth,
                        ComlexSku = prod.ComplexSku,
                        IsOutOfStock = isOutOfStock,
                        FirtsAvalable = outOfStockInt,
                        FirtsAvalableDateTime = outOfStockDate
                    };

                    if (String.IsNullOrEmpty(inventoryModel.Image) && prodFull.imageSet.Length > 0)
                    {
                        inventoryModel.Image = prodFull.imageSet[0];
                    }
                  

                  //  if (inventoryModel.Avalable > 0)
                        inventoryViewModel.ProductInventoryListAll.Add(inventoryModel);

                  //  inventoryViewModel.ProductInventoryListAll = inventoryViewModel.ProductInventoryListAll.OrderByDescending(o => o.Avalable).ToList();
                }
            }

            inventoryViewModel.ProductInventoryListAll
                = inventoryViewModel.ProductInventoryListAll.OrderBy(o => o.FirtsAvalableDateTime).ToList();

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
                        if (!isAll) isSelected = category.CategoryId.ToString() == inventoryViewModel.CategoryLivel1Id;
                        inventoryViewModel.CategoryList.Add(new SelectListItem { Text = category.CategoryName, Value = category.CategoryId.ToString(), Selected = isSelected });
                    }

                }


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

            inventoryViewModel.ReadcrumbList = GetReadcrumb(isAll ? "" : id, true);
            inventoryViewModel.ProductInventoryListAll = inventoryViewModel.ProductInventoryListAll.Where(l =>/*l.Avalable > 0 &&*/ !String.IsNullOrEmpty(l.Image)).ToList();

            inventoryViewModel.ProductInventoryList = inventoryViewModel.ProductInventoryListAll.Take(50).ToList();

            Session["ProductInventoryListAll"] = inventoryViewModel.ProductInventoryListAll;

            Session["pageId"] = "0";
            return View(inventoryViewModel);
        }

        public JsonResult EntityProductDirectDetailsJson(string id)
        {
            if(id == null) return Json("");
            try
            {
                List<ProductDirect> mains = CacheSetting.GetAllProductsDirect();

                var prod = mains.FirstOrDefault(p => p.sku == id.Trim());

                if (prod != null)
                {
                    if (String.IsNullOrEmpty(prod.image) && prod.imageSet.Length > 0)
                    {
                        prod.image = prod.imageSet[0];
                    }

                    if (prod != null)
                    {
                        return Json(prod);
                    }
                }
            }
            catch { }

            return Json("");
        }

        public JsonResult EntityProductPagesJson(string id)
        {
            if (Convert.ToInt32(Session["pageId"]) < Convert.ToInt32(id))
            {
                Session["pageId"] = id;
            }
            else return Json("");

            InventoryViewModel inventoryViewModel = new InventoryViewModel();
         
            var productInventoryListAll = (List<InventoryModel>)Session["ProductInventoryListAll"];

            if (Session["Search"] != null)
            {
                string searchStr = Session["Search"].ToString();

                if (!String.IsNullOrEmpty(searchStr))
                {
                    productInventoryListAll = productInventoryListAll.FindAll(element => element.ComlexSku.ToLower().Contains(searchStr.ToLower()) || element.Name.ToLower().Contains(searchStr.ToLower()));
                }
            }

            var strartIndex = Convert.ToInt32(id) * 20 + 50 - 20;
            var endIndex = Convert.ToInt32(id) * 20 + 70 - 20;

            for (int i = strartIndex; i < endIndex; i++)
            {
                try
                {
                    inventoryViewModel.ProductInventoryList.Add(productInventoryListAll[i]);
                }
                catch { }
            }
            if (inventoryViewModel.ProductInventoryList.Count > 20)
            {
             //   inventoryViewModel.ProductInventoryList = inventoryViewModel.ProductInventoryList.Take(40).ToList();
            }

            return Json(inventoryViewModel);
        }

        public JsonResult EntityProductSearchJsonAll(string id)
        {
            InventoryViewModel inventoryViewModel = new InventoryViewModel();

            Session["Search"] = id;

            var productInventoryListAll = (List<InventoryModel>)Session["ProductInventoryListAll"];

            if (!String.IsNullOrEmpty(id))
            {
                productInventoryListAll = productInventoryListAll.FindAll(element => element.ComlexSku.ToLower().Contains(id.ToLower()) || element.Name.ToLower().Contains(id.ToLower()));
            }

            for (int i = 0; i < productInventoryListAll.ToList().Count; i++)
            {
                try
                {
                    inventoryViewModel.ProductInventoryList.Add(productInventoryListAll[i]);
                }
                catch { }
            }
            if (inventoryViewModel.ProductInventoryList.Count > 20)
            {
                // inventoryViewModel.ProductInventoryList = inventoryViewModel.ProductInventoryList.Take(40).ToList();
            }

            return Json(inventoryViewModel);
        }

        public JsonResult EntityProductSearchJson(string id)
        {
            InventoryViewModel inventoryViewModel = new InventoryViewModel();

            Session["Search"] = id;

            var productInventoryListAll = (List<InventoryModel>)Session["ProductInventoryListAll"];

            if (productInventoryListAll != null)
            {
                if (!String.IsNullOrEmpty(id))
                {
                    productInventoryListAll = productInventoryListAll.FindAll(element => element.ComlexSku.ToLower().Contains(id.ToLower()) || element.Name.ToLower().Contains(id.ToLower()));
                }

                for (int i = 0; i < productInventoryListAll.Take(50).ToList().Count; i++)
                {
                    try
                    {
                        inventoryViewModel.ProductInventoryList.Add(productInventoryListAll[i]);
                    }
                    catch { }
                }
            }

            return Json(inventoryViewModel);
        }

        public JsonResult EntityProductSearchSubscribed(string id)
        {
            InventoryViewModel inventoryViewModel = new InventoryViewModel();

            Session["Search"] = id;

            var productInventoryListAll = (List<InventoryModel>)Session["ProductInventoryListAll"];

            if (productInventoryListAll != null)
            {
                if (!String.IsNullOrEmpty(id) && Convert.ToBoolean(id))
                {
                    productInventoryListAll = productInventoryListAll.FindAll(element => element.Subscribe != null && (bool)element.Subscribe);
                }
                else 
                {
                    productInventoryListAll = (List<InventoryModel>)Session["ProductInventoryListAll"];
                }

                for (int i = 0; i < productInventoryListAll.Take(50).ToList().Count; i++)
                {
                    try
                    {
                        inventoryViewModel.ProductInventoryList.Add(productInventoryListAll[i]);
                    }
                    catch { }
                }
            }

            return Json(inventoryViewModel);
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


                 return Json(children);

             }*/


        public JsonResult WebHook()
        {
            return Json("");
        }
        #endregion

    }
}