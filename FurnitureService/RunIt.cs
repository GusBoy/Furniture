using Furniture5.Stock;
using System;
using System.ComponentModel;
using System.Linq;
using System.Web.Http.SelfHost;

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
            // RunIt runit = new RunIt();
            //var config = new HttpSelfHostConfiguration("http://localhost:8090");

            //config.Routes.MapHttpRoute(
            //            name: "ControllersApi",
            //            routeTemplate: "api/{controller}/{action}/{barcodes}",
            //            defaults: new { barcodes = RouteParameter.Optional }
            //);

            //hostServer = new HttpSelfHostServer(config);
            //hostServer.OpenAsync().Wait();

            //  string sku = "PKG010381";//A8010364 PKG014544
            //Console.WriteLine("Wait a key "+sku);
            //Console.ReadLine();
            //var p = new ImportProducts().GetPrices(sku).Result;
            //Program.LogIt(Program.LogType.Info, "p=" + p.entities.Length, "info");

            //using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
            //            SSettings.AshleyClientId, SSettings.AshleyUserPassword,
            //            SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            //{

            //    var result = api.GetProductBySkuApi(sku).Result;
            //    Console.ForegroundColor = ConsoleColor.Green;
            //    Program.LogIt(Program.LogType.Info, "result=" + result.Json, "info");
            //    Console.ForegroundColor = ConsoleColor.White;

            //    try
            //    {
            //        var res = api.GetProductDetailsDirectWithJson(sku);
            //        Program.LogIt(Program.LogType.Info, "\r\n" + res.Json, "info");
            //    }
            //    catch (Exception ex)
            //    {
            //        Console.ForegroundColor = ConsoleColor.Red;
            //        Program.LogIt(Program.LogType.Info, "\r\n\r\n\r\n" + ex.ToString(), "info");
            //        Console.ForegroundColor = ConsoleColor.White;
            //    }

            //}
            //System.Threading.Thread.Sleep(70000);
            //return;


            //return;
            //using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
            //            SSettings.AshleyClientId, SSettings.AshleyUserPassword,
            //            SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress))
            //{
            //    var result = api.GetProductDetailsDirectWithJson("B2119B6");
            //}

            //var db = new FurnitureDatabase.FDatabase();

            //var resultI = db.IsEqualSKUs("50301/16/57/46/77/19/57/41", "50301/16/19/41/46/57/77");

            Program.LogIt(Program.LogType.Info, "Server started.");

            //string dberror = db.ConnectionCheckDatabase();
            //if (dberror != string.Empty)
            //{
            //    Program.LogIt(logtype: Program.LogType.Error, dberror);
            //    return;
            //}

            //var productsAll = db.GetProductAllApi().ToList();
            //foreach(var prod in productsAll)
            // {
            //     prod.SeriesId = Newtonsoft.Json.Linq.JObject.Parse(prod.Data)["seriesId"]+"";
            // }

            //  var retVal =  db.GetPriceForComplexSku(productsAll, "B211/31/36/46/58/56/160/B100-14/92(2)");


            //var testProduct = productsAll.FirstOrDefault(x => x.sku == "PKG003402");
            //if (testProduct != null)
            //{
            //    var complex = db.GetComplexSkuAndNameByProductData(productsAll, testProduct);
            //}

            //  new ImportProducts().FillComplexSku();


            new ImportProducts().CoasterAPIProductsFillToDatabase().Wait();


            #region FillByDirect
            FSTask taskAllProcessDirect = FSTask.Create(SSettings.AllProcessImportAndExport);
          
            taskAllProcessDirect.action = new Action(async () =>
            {
                await new ImportProducts().FillAshleyProductsByDivisions();

                await new ImportProducts().FillAshleyProductsByPage();

                await new ImportProducts().FillAshleyPackageApiByPage(saveonlypageinfo: false);

                (new ImportProducts()).FillComplexSkuProductsCustomer();

               // (new ImportProducts()).FillComplexSkuAPIPackageProducts();

                new ImportProducts().FillAshleyProductsByItem();



                await new ExportProducts().ExportToBigCommerceV3();


                taskAllProcessDirect.StartTimer();
            });



            // Ashley Direct Search
             FSTask taskAshleyDirect = FSTask.Create(SSettings.AshleyDirectUpdateByPageTime);
            taskAshleyDirect.action = new Action(async () =>
            {

               //  await new ImportProducts().FillAshleyDirectUpdateProductsByPageAndCustomer(isPkg: false);
               //await new ImportProducts().FillAshleyDirectUpdateProductsByPageAndCustomer(isPkg: true);
               // new ImportProducts().FillAshleyDirectUpdateProductsByCustomer();
               //  new ImportProducts().FillComplexSkuProductsCustomer();
                await new ExportProducts().ExportToBigCommerceV3Customer();

            });

            //Fill products by Direct.
            FSTask taskAshleyFillProductDirect = FSTask.Create(SSettings.AshleyDirectUpdateByItemTime);
            taskAshleyFillProductDirect.action = new Action( () =>
            {
                 new ImportProducts().FillAshleyDirectUpdateProductsByItem();
            });
            #endregion


            #region FillByApi
  
            // search by list api.
            FSTask taskAllProcess = FSTask.Create(SSettings.AllProcessImportAndExport);
          
            taskAllProcess.action = new Action(async () =>
            {
                await new ImportProducts().FillAshleyProductsByPage();
                 
                await new ImportProducts().FillAshleyPackageApiByPage(saveonlypageinfo: true);

                 (new ImportProducts()).FillComplexSkuAPIProducts();

                 //(new ImportProducts()).FillComplexSkuAPIPackageProducts();

                new ImportProducts().FillDirectItemFullDataByApisSku();

                 (new ImportProducts()).FillComplexSku();

                 await new ExportProducts().ExportToBigCommerceV3();


                taskAllProcess.StartTimer();
            });


            // search by list api.
            FSTask taskAshleyApi = FSTask.Create(SSettings.AshleyUpdateByPageTime);
            taskAshleyApi.action =
            taskAshleyApi.action = new Action(async () =>
            {
              await new ImportProducts().FillAshleyProductsByPage();
                taskAshleyApi.StartTimer();
            });

            //Fill search by API.
            FSTask taskAshleyApiFillProducts = FSTask.Create(SSettings.AshleyUpdateByItemTime);
            taskAshleyApiFillProducts.action = new Action( () =>
            {
                 new ImportProducts().FillAshleyProductsByItem();
                taskAshleyApiFillProducts.StartTimer();
            });

            #endregion

            // search by list api.
            FSTask taskDirectDetailsByApi = FSTask.Create(SSettings.AshleyUpdateByPageTime);

            taskDirectDetailsByApi.action = new Action( () =>
            {
                new ImportProducts().FillDirectItemFullDataByApisSku();
                taskDirectDetailsByApi.StartTimer();
            });

            // ashley New Product
            FSTask taskAshleyNewProductToday = FSTask.Create(SSettings.AshleyNewProductToday);

            taskAshleyNewProductToday.action = new Action(() =>
            {
                new OutOfStock().SendEmails();
                taskAshleyNewProductToday.StartTimer();
            });


            #region ExportBigCommerce

            FSTask taskExportBigCommerce = FSTask.Create(SSettings.ExportBigCommerceTime);
            taskExportBigCommerce.action = new Action(async () =>
            {
                await new ExportProducts().ExportToBigCommerceV3();

                taskExportBigCommerce.StartTimer();
            });

            FSTask taskExportRemap = FSTask.Create(SSettings.ExportBigCommerceTime);
            taskExportRemap.action = new Action(async () =>
            {
                await new ExportProducts().ExportRemapV3Customer();

                taskExportRemap.StartTimer();
            });

            #endregion


            if (!String.IsNullOrEmpty(SSettings.RunActionOnStart))
            {
                string[] arrayRunTask = SSettings.RunActionOnStart.Split(',');
                //DirectPage,DirectDetails,ApiPage,ApiDetails,ExportBigCommerce
                foreach (var run in arrayRunTask)
                {

                    switch (run)
                    {  
                        case "DirectByCustomer":
                            taskAshleyDirect.Execute(null, null);
                            break;

                        case "AllProcess":
                            taskAllProcess.Execute(null, null);
                            break;

                        case "ApiPage":
                            taskAshleyApi.Execute(null, null);
                            break;

                        case "DirectDetailsByApi":
                            taskDirectDetailsByApi.Execute(null, null);
                            break;
                     
                        case "DirectDetails":
                            taskAshleyFillProductDirect.Execute(null, null);
                            break;
                      
                        case "ApiDetails":
                            taskAshleyApiFillProducts.Execute(null, null);
                            break;

                        case "ExportBigCommerce":
                            taskExportBigCommerce.Execute(null, null);
                            break;
                         
                       case "FillComplexSku":
                            Program.LogIt(Program.LogType.Info, "Try FillComplexSku");
                          //  (new ImportProducts()).FillComplexSkuAPIProducts();

                           // (new ImportProducts()).FillComplexSkuAPIPackageProducts();

                            (new ImportProducts()).FillComplexSku();
                            Program.LogIt(Program.LogType.Info, "End FillComplexSku");
                            break;

                        case "OptionsSetDefault":
                            Program.LogIt(Program.LogType.Info, "Try OptionsSetDefault");
                          //  (new ImportProducts()).FillComplexSkuAPIProducts();

                           // (new ImportProducts()).FillComplexSkuAPIPackageProducts();

                            (new ExportProducts()).ExportUpdateOptionsSetDefault();

                            Program.LogIt(Program.LogType.Info, "End OptionsSetDefault");
                            break;

                           case "AutomapCategories":
                            try
                            {
                                new ImportProducts().AutoMapCustomCategory();

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "apiByItem2Direct");
                            }

                            break;

                            case "RenameProducts":
                            try
                            {
                              _=  new ExportProducts().ExportRenameProducts();

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "Rename");
                            }
                            break; 
                            case "ProductUpdateChannel":
                            try
                            {
                                new ExportProducts().ExportProductUpdateChannel();

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "DeleteFbt-Product");
                            }
                            break;
                             case "DeleteFbt-Product":
                            try
                            {
                                new ExportProducts().ExportToDeleteCustomFields("Fbt-Product");

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "DeleteFbt-Product");
                            }
                            break;
                            case "DeleteVariants":
                            try
                            {
                               new ExportProducts().ExportToDeleteVariantsV2();

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "DeleteVariants");
                            }

                            break;
                          
                            case "UpdateVariants":
                            try
                            {
                               new ExportProducts().ExportToBigCommerceVariantsV3();

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "UpdateVariants");
                            }

                            break;
                            case "ExportRemap":
                            try
                            {
                                taskExportRemap.Execute(null, null);

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "Remap");
                            }
                            break;

                        case "SyncCategory":
                            try
                            {
                                new ExportProducts().SyncCategoryBigCommerce();

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "SyncCategory");
                            }break;

                            case "DeleteProducts":
                            try
                            {
                               _= new ExportProducts().ExportToDeleteProductsV2();

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "DeleteProducts");
                            }

                            break;

                            case "FillPackageApiByPage":
                            try
                            {
                             _= new ImportProducts().FillAshleyPackageApiByPage(saveonlypageinfo: false);
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "FillAshleyPackageApiByPage");
                            }

                            break;
                            case "DeleteDiscontinued":
                            try
                            {
                                 new ExportProducts().DeleteDiscontinuedProducts();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "DeleteDiscontinued");
                            }

                            break; 
                            case "ExportDescriptionFixProducts":
                            try
                            {
                                _ = new ExportProducts().ExportDescriptionFixProducts();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "ExportDescriptionFixProducts");
                            }

                            break; 

                            case "ExportAuditProducts":
                            try
                            {
                                _ = new ExportProducts().ExportAuditProducts();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "ExportAuditProducts");
                            }

                            break;
                             case "ExportAuditProductsDelete":
                            try
                            {
                                _ = new ExportProducts().ExportAuditProducts(false);
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "ExportAuditProducts");
                            }
                            break;
                            
                            case "AuditDBviaAPI":
                              try
                            {
                                _ = new ImportProducts().AuditDBviaAPI();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "AuditDBviaAPI");
                            }
                            break;


                    }

                }

            }
            else
            {
                taskAllProcess.StartTimer();

                taskAshleyApi.StartTimer();
                taskAshleyApiFillProducts.StartTimer();

                taskAshleyDirect.StartTimer();
                taskAshleyFillProductDirect.StartTimer();

                taskExportBigCommerce.StartTimer();
            }


        }



       
 

    }
}
