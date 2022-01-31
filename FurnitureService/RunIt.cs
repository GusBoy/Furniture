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

            FSTask taskClearOutOfStockProductsDirect = FSTask.Create(SSettings.AshleyDirectUpdateByPageTime);
            taskClearOutOfStockProductsDirect.action = new Action(async () =>
            {
                await new ImportProducts().ClearOutOfStockProducts();
            });
            taskClearOutOfStockProductsDirect.Execute("", null);
            // to delete just for testing

            //var cats1 = new FurnitureDatabase.FDatabase().GetHierarchyCategoriesDirectVer1();

            #region FillByDirect
            // Ashley Direct Search
            FSTask taskAshleyDirect = FSTask.Create(SSettings.AshleyDirectUpdateByPageTime);
            taskAshleyDirect.action = new Action(async () =>
            {
                await new ImportProducts().FillAshleyDirectUpdateProductsByPage();
                
            });

            //Fill products by Direct.
            FSTask taskAshleyFillProductDirect = FSTask.Create(SSettings.AshleyDirectUpdateByItemTime);
            taskAshleyFillProductDirect.action = new Action(async () =>
            {
                await new ImportProducts().FillAshleyDirectUpdateProductsByItem();
            });
            #endregion


            #region FillByApi

            // search by list api.
            FSTask taskAshleyApi = FSTask.Create(SSettings.AshleyUpdateByPageTime);
            taskAshleyApi.action =
            taskAshleyApi.action = new Action(async () =>
            {
              await new ImportProducts().FillAshleyProductsByPage();
            });

            //Fill search by API.
            FSTask taskAshleyApiFillProducts = FSTask.Create(SSettings.AshleyUpdateByItemTime);
            taskAshleyApiFillProducts.action = new Action(async () =>
            {
                await new ImportProducts().FillAshleyProductsByItem();
            });

            #endregion

            #region exportBigCommerce
            
            FSTask taskExportBigCommerce = FSTask.Create(SSettings.ExportBigCommerceTime);
            taskExportBigCommerce.action = new Action(async () =>
            {
                await new ExportProducts().ExportToBigCommerce();

            
            });

            #endregion

            
            if (SSettings.RunActionOnStart)
            {
                 
                taskExportBigCommerce.Execute(null,null);

              //  taskAshleyDirect.Execute(null, null);
                //taskAshleyFillProductDirect.Execute(null, null);


                // taskAshleyApiSkus.Execute(null, null);
                // taskAshleyApi.Execute(null,null);

            }

           taskAshleyApi.StartTimer();
           taskAshleyApiFillProducts.StartTimer();

           taskAshleyDirect.StartTimer();
           taskAshleyFillProductDirect.StartTimer();

  

        }



       
 

    }
}
