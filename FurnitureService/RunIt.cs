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


            FSTask taskAshleyDirect = FSTask.Create(SSettings.AshleyUpdateTime);
            taskAshleyDirect.action = new Action(async () =>
            {
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
                {
                    AshleyApi.ProductDirectSearchResult result = null;
                    var StateDTO = db.GetState();
                    int i = StateDTO.PageLoadProduct, sum = i * SSettings.AshleyGetItems;
                    DateTime start = DateTime.Now;
                    do
                    {
                        try
                        {
                            Program.LogIt(Program.LogType.Info, "Try Load page:" + i);
                            DateTime startUrl = DateTime.Now;
                            result = api.GetAllProductDirect(i, SSettings.AshleyGetItems, SSettings.AshleyCustomer, "ECR");
                            Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).Seconds);
                            if (result != null && result.productDetails != null)
                            {

                                foreach (var insert in result.productDetails)
                                {
                                    sum += await db.ProductUpdateOrInsert(insert.sku, api.Serialize(insert), i);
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


                    } while (result.productDetails.Count() <= SSettings.AshleyGetItems);

                    _ = await db.StateLoadPageUpdate(1);

                    Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes");

                }



            });

            FSTask taskAshleyApi = FSTask.Create(SSettings.AshleyUpdateTime);
            taskAshleyApi.action = new Action(async () =>
            {
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
                {



                    AshleyApi.EntityList result = null;
                    var StateDTO = db.GetState();
                    int i = StateDTO.PageLoadProduct, sum = i * SSettings.AshleyGetItems;
                    DateTime start = DateTime.Now;
                    do
                    {
                        try
                        {
                            Program.LogIt(Program.LogType.Info, "Try Load page:" + i);
                            DateTime startUrl = DateTime.Now;
                            result = api.GetProductAllApi(i, SSettings.AshleyGetItems);
                            Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).Seconds);
                            if (result != null && result.entities != null)
                            {

                                foreach (var insert in result.entities)
                                {
                                    sum += await db.ProductUpdateOrInsertApi(insert.sku, api.Serialize(insert), i);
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


                    } while (result.entities.Count() <= SSettings.AshleyGetItems);

                    _ = await db.StateLoadPageUpdate(1);

                    Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes");

                }



            });


            FSTask taskAshleyApiSkus = FSTask.Create(SSettings.AshleyUpdateTime);
            taskAshleyApiSkus.action = new Action(async () =>
            {
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
                {

                    //

                    var result11 = api.GetProductBySkuApi("U6340477");


                    var StateDTO = db.GetState();
                   
                   // var result1 = api.GetProductBySkuApi("P791-854");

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
                            taskAshleyApiSkus.Sleep(1);
                            continue;
                        }
                    }
                
                    _ = await db.StateLoadPageUpdate(1);

                    Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes");

                }

              



            });


            if (SSettings.RunActionOnStart)
            {
                taskAshleyApiSkus.Execute(null, null);
              //  taskAshleyApi.Execute(null,null);
              //  taskAshleyDirect.Execute(null, null);
            }

            taskAshleyDirect.StartTimer();

             
        }

       
 

    }
}
