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
            RunIt runit= new RunIt();
            var config = new HttpSelfHostConfiguration("http://localhost:8090");

            config.Routes.MapHttpRoute(
                        name: "ControllersApi",
                        routeTemplate: "api/{controller}/{action}/{barcodes}",
                        defaults: new { barcodes = RouteParameter.Optional }
            );

            hostServer = new HttpSelfHostServer(config);
            hostServer.OpenAsync().Wait();

            RepoDb.SqlServerBootstrap.Initialize();

            if (Environment.UserInteractive)
            {
                Console.WriteLine();
            }

            Program.LogIt(Program.LogType.Info, "Server started.");

            string dberror = DatabaseService.ConnectionCheckDatabase();
            if (dberror != string.Empty)
            {
                Program.LogIt(logtype: Program.LogType.Error, dberror);
                return;
            }


            FSTask task = FSTask.Create(SSettings.AshleyUpdateTime);

            task.action = new Action(async () =>
            {
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl,SSettings.AshleyCustomer,
                    SSettings.AshleyClientId,SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId,SSettings.AshleyDirectApiKey))
                {
                    AshleyApi.ProductDirectSearchResult result = null;
                    var StateDTO = DatabaseService.GetState();
                    int i = StateDTO.PageLoadProduct, sum = i* SSettings.AshleyGetItems;
                    DateTime start = DateTime.Now;
                    do
                    {
                        try
                        {
                            Program.LogIt(Program.LogType.Info, "Try Load page:"+i);
                            DateTime startUrl = DateTime.Now;
                            result = api.GetAllProductDirect(i, SSettings.AshleyGetItems, SSettings.AshleyCustomer, "ECR");
                            Program.LogIt(Program.LogType.Info, "Loaded page:"+i+" seconds:"+(DateTime.Now- startUrl).Seconds);
                            if (result != null && result.productDetails != null)
                            {

                                foreach (var insert in result.productDetails)
                                {
                                    sum += await DatabaseService.ProductUpdateOrInsert(insert.sku, api.Serialize(insert),i);
                                }
                                 
                            }

                            Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.totalSearchCount);

                            if (result.productDetails == null) break;

                            i++;
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, ex);
                            task.Sleep(1);
                            continue;
                        }


                    } while (result.productDetails.Count() <= SSettings.AshleyGetItems);

                    _ = await DatabaseService.StateLoadPageUpdate(1);
                     
                    Program.LogIt(Program.LogType.Info, "Finished: "+(DateTime.Now - start).TotalMinutes + " minutes");
                 
                }



            });

            if (SSettings.RunActionOnStart)
            {
                task.Execute(null, null);
            }

            task.StartTimer();

             
        }

       
 

    }
}
