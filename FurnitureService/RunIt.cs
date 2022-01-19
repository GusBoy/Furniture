using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Xml;
using System.Net;
using System.Net.Mail;
using System.IO;
using System.Web.Http.SelfHost;
using System.Web.Http;
using Newtonsoft.Json;

namespace FurnitureService
{
    public partial class RunIt : Component
    {
        public RunIt()
        {
            InitializeComponent();
        }

        public RunIt(IContainer container)
        {
            container.Add(this);

            InitializeComponent();
        }
 

        private static HttpSelfHostServer hostServer = null;

        public static void Start()
        {
            RunIt runit = new RunIt();
            var config = new HttpSelfHostConfiguration("http://localhost:8090");

            config.Routes.MapHttpRoute(
                        name: "ControllersApi",
                        routeTemplate: "api/{controller}/{action}/{barcodes}",
                        defaults: new { barcodes = RouteParameter.Optional }
            );

            hostServer = new HttpSelfHostServer(config);
            hostServer.OpenAsync().Wait();



            var db = new FurnitureDatabase.FDatabase();

            Program.LogIt(Program.LogType.Info, "Server started.");

            string dberror = db.ConnectionCheckDatabase();
            if (dberror != string.Empty)
            {
                Program.LogIt(logtype: Program.LogType.Error, dberror);
                return;
            }

       
            #region FillByDirect
            // Ashley Direct Search
            FSTask taskAshleyDirect = FSTask.Create(SSettings.AshleyUpdateTime);
            taskAshleyDirect.action = new Action(async () =>
            {
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
                {
                    FurnitureCommon.ProductDirectSearchResult result = null;
                    var StateDTO = db.GetState();
                    int i = StateDTO.PageLoadProductDirect, sum = i * SSettings.AshleyGetItems;
                    DateTime start = DateTime.Now;
                    do
                    {
                        try
                        {
                            Program.LogIt(Program.LogType.Info, "Try Load page:" + i);
                            DateTime startUrl = DateTime.Now;
                            result = api.GetAllProductDirect(i, SSettings.AshleyGetItems, SSettings.AshleyCustomer, api.Warehouse);
                            Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).Seconds);
                            if (result != null && result.productDetails != null)
                            {
                                for (var j=0;j<result.productDetails.Length;j++)
                                {
                                    var availProd = new FurnitureDatabase.Model.ProductAvailable();

                                    var prodT = result.productDetails[j];
                                    
                                    availProd.Sku = prodT.sku; 
                                    
                                    if ( prodT.priceInfo !=null)
                                    {
                                        availProd.Price = prodT.priceInfo.FirstOrDefault().itemPrice;
                                    }

                                    if(prodT.productAvailabilityInfo!=null)
                                    {
                                        var avail = prodT.productAvailabilityInfo.FirstOrDefault();
                                        availProd.Quantity = avail.firstDateQty;
                                        availProd.IsOutOfStock = avail.isOutOfStock;
                                        availProd.Unavailable = avail.unavailable;
                                        availProd.Warehouse = api.Warehouse;
                                    }

                                    sum += await db.ProductUpdateOrInsertDirect(availProd, result.Json[j], i);
                                }
                            }

                            Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.totalSearchCount);

                            if (result.productDetails == null) break;

                            i++;
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, ex);
                            taskAshleyDirect.Sleep(1);
                            continue;
                        }

                        if (result.productDetails.Count() < SSettings.AshleyGetItems) break;

                    } while (result.productDetails.Count() <= SSettings.AshleyGetItems );

                    _ = await db.StateLoadPageAPIUpdate(1);

                    Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes");

                }



            });

            //Fill products by Direct.
            FSTask taskAshleyFillProductDirect = FSTask.Create(SSettings.AshleyUpdateTime);
            taskAshleyFillProductDirect.action = new Action(async () =>
            {
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
                {
                   
                    DateTime start = DateTime.Now;
                    var skus = new List<string>(db.GetProductAllSkusDirect(false));
                    int i = 1, sum = skus.Count();

                    for (int j = 0; j < sum;)
                    {
                        try
                        {
                            string sku = skus[j];
                            Program.LogIt(Program.LogType.Info, "Try Load sku:" + sku);
                            DateTime startUrl = DateTime.Now;

                            var result = api.GetProductDetailsDirectWithJson(sku);

                            Program.LogIt(Program.LogType.Info, "Loaded sku:" + sku + " seconds:" + (DateTime.Now - startUrl).Seconds);
                            if (result != null)
                            {
                                var availProd = new FurnitureDatabase.Model.ProductAvailable();
                                availProd.Sku = result.Product.sku;
                                if (result.Product.priceInfo != null)
                                {
                                    availProd.Price = result.Product.priceInfo.FirstOrDefault().itemPrice;
                                }

                                if (result.Product.productAvailabilityInfo != null)
                                {
                                    var avail = result.Product.productAvailabilityInfo.FirstOrDefault();

                                    availProd.Quantity = avail.firstDateQty;
                                    availProd.IsOutOfStock = avail.isOutOfStock;
                                    availProd.Unavailable = avail.unavailable;
                                    availProd.Warehouse = api.Warehouse;
                                }

                                await db.ProductUpdateFullDirect(availProd, result.Json, result.Product.defaultNavigableCategory,result.Product.statusCode, result.Product.seriesID);

                            }

                            Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of ");



                            i++;
                            j++;
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, ex);
                            taskAshleyFillProductDirect.Sleep(1);
                            continue;
                        }
                    }

                    _ = await db.StateLoadPageDirectUpdate(1);

                    Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes");

                }





            });
            #endregion


            #region FillByApi

            // search by list api.
            FSTask taskAshleyApi = FSTask.Create(SSettings.AshleyUpdateTime);
            taskAshleyApi.action = new Action(async () =>
            {
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
                {



                    FurnitureCommon.EntityList result = null;
                    var StateDTO = db.GetState();
                    int i = StateDTO.PageLoadProductAPI, sum = i * SSettings.AshleyGetItems;
                    DateTime start = DateTime.Now;
                    do
                    {
                        try
                        {
                            Program.LogIt(Program.LogType.Info, "Try Load page:" + i);
                            DateTime startUrl = DateTime.Now;
                            string  resultJson = api.GetProductAllApiJson(i, SSettings.AshleyGetItems);
                             result = JsonConvert.DeserializeObject<FurnitureCommon.EntityList>(resultJson);

                            Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).Seconds);
                            if (result != null && result.entities != null)
                            {

                                foreach (var insert in result.entities)
                                {
                                    sum += await db.ProductUpdateOrInsertApi(insert.sku, resultJson, i);
                                }

                            }

                            Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.metadata.totalRecords);

                            if (result.entities == null) break;
                            if (result.entities.Count() == 0) break;

                            i++;
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, ex);
                            taskAshleyApi.Sleep(1);
                            continue;
                        }
                    
                        if (result.entities.Count() < SSettings.AshleyGetItems) break;

                    } while (result.entities.Count() <= SSettings.AshleyGetItems);

                    _ = await db.StateLoadPageAPIUpdate(1);

                    Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes");

                }



            });

            //Fill search by API.
            FSTask taskAshleyApiFillProducts = FSTask.Create(SSettings.AshleyUpdateTime);
            taskAshleyApiFillProducts.action = new Action(async () =>
            {
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
                {
 
                    var StateDTO = db.GetState();
                 
                    DateTime start = DateTime.Now;
                    var skus = new List<string>(db.GetProductAllSkus(false));
                    int i = 1, sum = skus.Count();
                    
                    for (int j=0; j<sum;)
                    {
                        try
                        {
                            string sku = skus[j];
                            Program.LogIt(Program.LogType.Info, "Try Load sku:" + sku);
                            DateTime startUrl = DateTime.Now;
                           
                            var result = api.GetProductBySkuApi(sku);

                            Program.LogIt(Program.LogType.Info, "Loaded sku:" + sku + " seconds:" + (DateTime.Now - startUrl).Seconds);
                            if (result != null)
                            {
                                var cat = string.Empty;
                                if (result.navigableCategories != null)
                                {
                                    cat = result.navigableCategories.LastOrDefault();
                                }

                                 await db.ProductFullUpdateApi(result.sku, api.Serialize(result), cat, result.seriesId);

                            }

                            Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of ");



                            i++;
                            j++;
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, ex);
                            taskAshleyApiFillProducts.Sleep(1);
                            continue;
                        }
                    }
                 
                    Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes");

                }

              



            });
            
            #endregion

            if (SSettings.RunActionOnStart)
            {
               //taskAshleyDirect.Execute(null, null);
               taskAshleyFillProductDirect.Execute(null, null);


                // taskAshleyApiSkus.Execute(null, null);
                // taskAshleyApi.Execute(null,null);

            }

           // taskAshleyDirect.StartTimer();

             
        }

       
 

    }
}
