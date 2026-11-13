using FreightClubAPI;
using Furniture5.Stock;
using FurnitureFilter;
using System;
using System.ComponentModel;
using System.Linq;
using System.Web.Http;
using System.Web.Http.SelfHost;

namespace FurnitureService
{
    public partial class RunIt : Component
    {
        private static HttpSelfHostServer hostServer = null;
      

    

        public RunIt()
        {
            InitializeComponent();
        }

        public RunIt(IContainer container)
        {
            container.Add(this);

            InitializeComponent();
        }
 
         
        public static void Start()
        {
            try
            {

                //FreightClubApiClient fcClient = new FreightClubApiClient("https://api.freightclub.com/api", "nO2XjHrnTQAWKfW0rka5d56ar54lkVvDE_SAT78v6bvZhABtIxDSAeYupLqQezyGJCRblMmx-e7RpTQyhqom5SY1xN4zrX8BNtJ3tKHRnP_mbNeMK8MXyk0r2J9rrbAPAtb6_TKSJX8tnmBCDrbaFGrGJUKychq9yvJAIZ04_l1-F4MjoSTDPhSKgIEf05GWAXfWLXEBTjPIA8YhjNLKb1zCfuoQMhRDscLfRPCxKjnxDrSLND5rh-TFXP4OlxQ4K-0KOgOD-NNGC16s4nmaY2eUxqTbDrpB3ymLQlS_evN7ItF7v-_nQKVdp3MXlVrlwHxsLoqyU-lly3Ed3PRdaf2hE2krPAJyNGuWn-HQOfZ13qfLFsJS5A-EuoE2RNkeMCKntBqrE9e2s8y1AIcd1tGQF3d5PDH_iv1h1YzRVjo09fearSbKo3cHCTBDqdCVnSd2_1zUlxaGzFdGL9SWm9T1kHnr7ddyWeA7Fk7xS7iqHQipqfNaGzGrwF4oFoyAEVkjp9X7iTk0m6Gq6mYXaLgu6pwtu3Dyvf-o4d_uB01EfdsRG8cL-ka9RpYBULwo23Fqo1MO4o7LYAaG2G7WLKEKb1vWCr7rYYSjjJYs6JdOiNiqPsoPHlQxMC_p9Hw86wTCsE39A15K_EVJcgBjae5YhkRWgFzomqaiSD4a16YAEliY3X6ExB7aghRuB6LZzTGPOi-lGdn8jirIQxB7kaJivWwJL-dn19yjScnFmbo");
                //var reslt = fcClient.GetOrdersList(new DateTime(2022,1,1), new DateTime(2024,1,1)).Result;

                if (!String.IsNullOrEmpty(SSettings.ServiceApiUrl))
                {
                    // RunIt runit = new RunIt();
                    var config = new HttpSelfHostConfiguration(SSettings.ServiceApiUrl);

                    config.Routes.MapHttpRoute(
                                name: "ControllersApi",
                                routeTemplate: "api/{controller}/{action}/{id}",
                                defaults: new { id = RouteParameter.Optional }
                    );

                    hostServer = new HttpSelfHostServer(config);
                    hostServer.OpenAsync().Wait();
                     Program.LogIt(Program.LogType.Info,"ServiceApiUrl started "+SSettings.ServiceApiUrl+" ", "HttpSelfHostConfiguration");
                }
                else
                {
                      Program.LogIt(Program.LogType.Error,"ServiceApiUrl is empty", "HttpSelfHostConfiguration");
                }

            }catch(Exception exx)
            {
                Program.LogIt(Program.LogType.Error, exx.ToString(), "HttpSelfHostConfiguration");
            }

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

        /*    Program.LogIt(Program.LogType.Info, "Server started.");

            var db = new FurnitureDatabase.FDatabase();

            string dberror = new FurnitureDatabase.FDatabase().ConnectionCheckDatabase();
            if (dberror != string.Empty)
            {
                Program.LogIt(logtype: Program.LogType.Error, dberror);
                return;
            }*/

          // _= new ImportProducts(new NotifyLog()).SaveAllCoasterProductsToProductImported(SSettings.AshleyCustomer).Result ;

         //  var r = new ImportProducts(new NotifyLog()).SetCoasterProductFieldForGroupingValue().Result;


            
            //new ImportProducts(new NotifyLog()).CoasterAPIProductsFillToDatabase().Wait();
            //new ImportProducts(new NotifyLog()).CoasterAutoProcessDuplicatedNames().Wait();

            //NotifyLog log = new NotifyLog();
            //var res = new ImportProducts(log).SaveAllCoasterProductsToProductImported(SSettings.AshleyCustomer).Result;



            //return;

            //NotifyLog log = new NotifyLog();
            //log.AddNotify("test", "valtest "+DateTime.Now);
            //log.SendEmailNotification = true;
            //log.SendLog("test");

            //Program.LogIt(Program.LogType.Info, "Server Ended.");
            //return;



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


            //new ImportProducts(new NotifyLog()).CoasterAPIProductsFillToDatabase().Wait();
            //return;
            #region Coaster                      

            FSTask taskFillFromAPIAndSaveAllCoasterProducts = new FSTask(SSettings.CoasterLoadFromAPI);

            taskFillFromAPIAndSaveAllCoasterProducts.action = new Action(async () =>
            {
                NotifyLog notifyLog = new NotifyLog();
                var importService = new ImportProducts(notifyLog);

                await new ImportProducts(notifyLog).CoasterAPIProductsFillToDatabase();
               
                Program.LogIt(Program.LogType.Info, "CoasterAPIProductsFillToDatabase end work", "Coaster");

                await new ImportProducts(notifyLog).SaveAllCoasterProductsToProductImported(SSettings.AshleyCustomer);


                //await notifyLog.SendLogAsync("CoasterAPI Import Report " + DateTime.Now.ToLongDateString());
                notifyLog.Reset();

                taskFillFromAPIAndSaveAllCoasterProducts.StartTimer();
            });
            #endregion

            #region FillByDirect
            FSTask taskAllProcessDirect = new FSTask(SSettings.AllProcessDirectImportAndExport);
          
            taskAllProcessDirect.action = new Action(async () =>
            {
                NotifyLog notifyLog = new NotifyLog();

              await new ImportProducts(notifyLog).FillAshleyProductsByDivisions();

                 await new ImportProducts(notifyLog).FillAshleyProductsByPage(AllUpdate:false);

               await new ImportProducts(notifyLog).FillAshleyPackageApiByPage(saveonlypageinfo: false,false);

                (new ImportProducts(notifyLog)).FillComplexSkuPackageProductsCustomer();

               // (new ImportProducts(notifyLog)).FillComplexSkuAPIPackageProducts();

                new ImportProducts(notifyLog).FillAshleyProductsByItem();

                await new ExportProducts(notifyLog).ExportToBigCommerceV3();

               await notifyLog.SendLogAsync("FillByDirect Report "+DateTime.Now);

                 notifyLog.Reset();

                taskAllProcessDirect.StartTimer();
            });



            // Ashley Direct Search
             FSTask taskAshleyDirectByCustomer = new FSTask(SSettings.AshleyDirectUpdateByPageTime);
            taskAshleyDirectByCustomer.action = new Action(async () =>
            {
                NotifyLog notifyLog = new NotifyLog();

                var import =  new ImportProducts(notifyLog);

               // await import.FillAshleyDirectUpdateProductsByPageAndCustomer(isPkg: false);

               //  await import.FillAshleyDirectUpdateProductsByPageAndCustomer(isPkg: true);
              
              //  import.FillAshleyDirectUpdateProductsByCustomer();
                
              // import.FillComplexSkuPackageProductsCustomer();

              //  import.FillComplexSkuByCustomer();

              
              

                await new ExportProducts(notifyLog).ExportToBigCommerceV3Customer();

                await notifyLog.SendLogAsync("Ashley Direct Search Report "+DateTime.Now);

                notifyLog.Reset();

            });

               FSTask taskAshleyDirectCustomer = new FSTask(TimeSpan.MaxValue);
            taskAshleyDirectCustomer.action = new Action(async () =>
            {
                 NotifyLog notifyLog = new NotifyLog();

               //new ImportProducts(notifyLog).FillComplexSkuPackageProductsCustomer();

               await new ExportProducts(notifyLog).ExportToBigCommerceV3Customer();

               

                notifyLog.Reset();

            });

             FSTask taskExportShopifyCustomer = new FSTask(SSettings.ExportShopifyTime);
            taskExportShopifyCustomer.action = new Action(async () =>
            {
                 NotifyLog notifyLog = new NotifyLog();

     

               await new ExportProducts(notifyLog).ExportShopifyCustomer();

               

                notifyLog.Reset();

            });

            FSTask taskDeleteProdsShopifyCustomer = new FSTask(TimeSpan.MaxValue);
            taskDeleteProdsShopifyCustomer.action = new Action(async () =>
            {
                 NotifyLog notifyLog = new NotifyLog();

     

                new ExportProducts(notifyLog).DeleteShopifyProducts();

               

                notifyLog.Reset();

            });



            //Fill products by Direct.
            FSTask taskAshleyFillProductDirect = new FSTask(SSettings.AshleyDirectUpdateByItemTime);
            taskAshleyFillProductDirect.action = new Action(async () =>
            {
                NotifyLog notifyLog = new NotifyLog();
               
                new ImportProducts(notifyLog).FillAshleyDirectUpdateProductsByItem();
                  
                await notifyLog.SendLogAsync("Fill products by Direct. "+DateTime.Now);

                notifyLog.Reset();
            });
            #endregion

            #region FillByApi
            
            FSTask taskBoxes = new FSTask(TimeSpan.MaxValue);
            taskBoxes.action = new Action(async () =>
            {
                try
                {
                    Program.LogIt(Program.LogType.Info, "Start GetSkuBoxesDTOAll", "GetSkuBoxes");

                    if(Controllers.WorkController.skuBoxesDTOs!=null)
                    {
                        Controllers.WorkController.skuBoxesDTOs.Clear();
                    }

                    Controllers.WorkController.skuBoxesDTOs =
                    new System.Collections.Generic.List<FurnitureDatabase.Model.SkuBoxesDTO>(
                        new FurnitureDatabase.FDatabase().GetSkuBoxesDTOAll()
                        );
                    Program.LogIt(Program.LogType.Info, "End GetSkuBoxesDTOAll=" + Controllers.WorkController.skuBoxesDTOs.Count, "GetSkuBoxes");
                }
                catch (Exception exbox) { 
                    Program.LogIt(Program.LogType.Error, exbox.ToString(), "GetSkuBoxes");
                }
                
            });


            // search by list api.
            FSTask taskAllProcess = new FSTask(SSettings.AllProcessImportAndExport);
           
            taskAllProcess.action = new Action(async () =>
            {
                  NotifyLog notifyLog = new NotifyLog();
                try
                {
                    await new ImportProducts(notifyLog).FillAshleyProductsByPage(AllUpdate:false);
                     
                 
                await new ImportProducts(notifyLog).FillAshleyPackageApiByPage(saveonlypageinfo: true,false);

                 (new ImportProducts(notifyLog)).FillComplexSkuAPIProducts();

               // (new ImportProducts(notifyLog)).FillComplexSkuAPIPackageProducts();

                new ImportProducts(notifyLog).FillDirectItemFullDataByApisSku();



                }catch(UnException)
                {
                      notifyLog.AddNotify(notifyLog.UnauthorizedAshleyApi, "Attention Unauthorized Error");
                }


             


                 (new ImportProducts(notifyLog)).FillComplexSku();

                 taskBoxes.ExecuteBegin(null,null);

                 await new ExportProducts(notifyLog).ExportShopifyCustomer();



                 await new ExportProducts(notifyLog).ExportToBigCommerceV3();
               
                 notifyLog.SendLog("FurnitureService.All Process. "+DateTime.Now.ToLongDateString());
              
                notifyLog.Reset();

                taskAllProcess.StartTimer();
            });


            // search by list api.
            FSTask taskAshleyApi = new FSTask(SSettings.AshleyUpdateByPageTime);
            taskAshleyApi.action =
            taskAshleyApi.action = new Action(async () =>
            {
                  NotifyLog notifyLog = new NotifyLog();
                try
                {
                    await new ImportProducts(notifyLog).FillAshleyProductsByPage(true);

                    await new ImportProducts(notifyLog).FillAshleyPackageApiByPage(saveonlypageinfo: true, true);

                }
                catch(UnException)
                {
                    notifyLog.AddNotify(notifyLog.UnauthorizedAshleyApi, "Auth error");
                }
                 await notifyLog.SendLogAsync("Search by list api. "+DateTime.Now);

                notifyLog.Reset();

                taskAshleyApi.StartTimer();
            });

            //Fill search by API.
            FSTask taskAshleyApiFillProducts = new FSTask(SSettings.AshleyUpdateByItemTime);
            taskAshleyApiFillProducts.action = new Action(async () =>
            {
                  NotifyLog notifyLog = new NotifyLog();
                
                new ImportProducts(notifyLog).FillAshleyProductsByItem();

                   await notifyLog.SendLogAsync("Fill search by API."+DateTime.Now);

                notifyLog.Reset();
               
                taskAshleyApiFillProducts.StartTimer();
            });

            #endregion

            // search by list api.
            FSTask taskDirectDetailsByApi = new FSTask(SSettings.AshleyUpdateByPageTime);

            taskDirectDetailsByApi.action = new Action(async () =>
            {
                NotifyLog notifyLog = new NotifyLog();

                new ImportProducts(notifyLog).FillDirectItemFullDataByApisSku();

                await notifyLog.SendLogAsync("taskDirectDetailsByApi "+DateTime.Now);

                notifyLog.Reset();

                taskDirectDetailsByApi.StartTimer();
            });

            // ashley New Product
            FSTask taskAshleyNewProductToday = new FSTask(SSettings.AshleyNewProductToday);

            taskAshleyNewProductToday.action = new Action(() =>
            {
                new OutOfStock().SendEmails();
                taskAshleyNewProductToday.StartTimer();
            });



             FSTask taskDeleteShopifyProductsDoesnotExits = new FSTask(SSettings.ExportAuditProductsDelete,true);

            taskDeleteShopifyProductsDoesnotExits.action = new Action(async () =>
            {
                 NotifyLog notifyLog = new NotifyLog();
                
                _ = new ExportProducts(notifyLog).DeleteShopifyProductsDoesnotExits();
                
                await notifyLog.SendLogAsync("taskDeleteShopifyProducts that does not exists " + DateTime.Now);

                notifyLog.Reset();

                taskDeleteShopifyProductsDoesnotExits.StartTimer();
            });


            FSTask taskExportAuditProductsDelete = new FSTask(SSettings.ExportAuditProductsDelete,true);

            taskExportAuditProductsDelete.action = new Action(async () =>
            {
                 NotifyLog notifyLog = new NotifyLog();
                
                _ = new ExportProducts(notifyLog).ExportAuditProducts(false);
                
                await notifyLog.SendLogAsync("taskExportAuditProductsDelete "+DateTime.Now);

                notifyLog.Reset();

                taskExportAuditProductsDelete.StartTimer();
            });


           FSTask taskBigCommerceFilters = new FSTask(SSettings.Orange5FilterAPI);

            taskBigCommerceFilters.action = new Action(() =>
            {
                FurnitureService.Filter.FeedRun.Start();

                taskBigCommerceFilters.StartTimer();
            });

              FSTask taskExportBigCommerceCustomer = new FSTask(TimeSpan.MaxValue);
            taskExportBigCommerceCustomer.action = new Action(async () =>
            {
                 NotifyLog notifyLog = new NotifyLog();

                await new ExportProducts(notifyLog).ExportToBigCommerceV3Customer();

                await notifyLog.SendLogAsync("taskExportBigCommerceCustomer "+DateTime.Now);

                notifyLog.Reset();

               // taskExportBigCommerceCustomer.StartTimer();
            });


            #region ExportBigCommerce

            FSTask taskExportBigCommerceNoImagesVariants = new FSTask(SSettings.ExportBigCommerceTime);
            taskExportBigCommerceNoImagesVariants.action = new Action(async () =>
            {
                 NotifyLog notifyLog = new NotifyLog();

                await new ExportProducts(notifyLog).ExportToBigCommerceV3(false);

                await notifyLog.SendLogAsync("taskExportBigCommerce "+DateTime.Now);

                notifyLog.Reset();

                taskExportBigCommerceNoImagesVariants.StartTimer();
            });


            FSTask taskExportBigCommerce = new FSTask(SSettings.ExportBigCommerceTime);
            taskExportBigCommerce.action = new Action(async () =>
            {
                 NotifyLog notifyLog = new NotifyLog();

                await new ExportProducts(notifyLog).ExportToBigCommerceV3();

                await notifyLog.SendLogAsync("taskExportBigCommerce "+DateTime.Now);

                notifyLog.Reset();

                taskExportBigCommerce.StartTimer();
            });

            FSTask taskExportRemap = new FSTask(SSettings.ExportBigCommerceTime);
            taskExportRemap.action = new Action(async () =>
            {
                  NotifyLog notifyLog = new NotifyLog();

                await new ExportProducts(notifyLog).ExportRemapV3Customer();

                 await notifyLog.SendLogAsync("taskExportRemap "+DateTime.Now);

                notifyLog.Reset();


                taskExportRemap.StartTimer();
            });

            #endregion

           


            if (!String.IsNullOrEmpty(SSettings.RunActionOnStart))
            {
                NotifyLog notifyLogAll = new NotifyLog();
                notifyLogAll.SendEmailNotification = SSettings.SendEmailNotification;

                string[] arrayRunTask = SSettings.RunActionOnStart.Split(',');
                //DirectPage,DirectDetails,ApiPage,ApiDetails,ExportBigCommerce
                foreach (var run in arrayRunTask)
                {

                    switch (run)
                    {    case "ExportBigCommerceNoImagesVariants":
                            taskExportBigCommerceNoImagesVariants.Execute(null, null);
                            break;
                        case "DirectByCustomer":
                            taskAshleyDirectByCustomer.Execute(null, null);
                            break;

                        case "ExportBigCommerceCustomer":
                            taskAshleyDirectCustomer.Execute(null, null);
                            break;
                           
                        case "ExportShopifyCustomer":
                            taskExportShopifyCustomer.Execute(null, null);
                            break;
                        case "DeleteProdsShopifyCustomer":
                            taskDeleteProdsShopifyCustomer.Execute(null, null);
                            break; 

                        case "DeleteShopifyProductsDoesnotExits":
                            taskDeleteShopifyProductsDoesnotExits.Execute(null, null);
                            break;

                        case "FillFromAPIAndSaveAllCoasterProducts":
                            taskFillFromAPIAndSaveAllCoasterProducts.Execute(null, null);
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

                      

                        case "StartFilter":
                            taskBigCommerceFilters.Execute(null, null);
                            break;

                        case "FillComplexSku":
                            Program.LogIt(Program.LogType.Info, "Try FillComplexSku");
                          //  (new ImportProducts()).FillComplexSkuAPIProducts();

                           // (new ImportProducts()).FillComplexSkuAPIPackageProducts();
                            
                            (new ImportProducts(notifyLogAll)).FillComplexSku();
                            notifyLogAll.Reset();
                            Program.LogIt(Program.LogType.Info, "End FillComplexSku");
                            break;

                        case "OptionsSetDefault":
                            Program.LogIt(Program.LogType.Info, "Try OptionsSetDefault");
                          //  (new ImportProducts()).FillComplexSkuAPIProducts();

                           // (new ImportProducts()).FillComplexSkuAPIPackageProducts();
                          
                         
                            (new ExportProducts(notifyLogAll)).ExportUpdateOptionsSetDefault();
                             
                            notifyLogAll.Reset();

                            Program.LogIt(Program.LogType.Info, "End OptionsSetDefault");
                            break;

                           case "AutomapCategories":
                            try
                            {
                                 
                                new ImportProducts(notifyLogAll).AutoMapCustomCategory();
                                  notifyLogAll.Reset();

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "AutomapCategories");
                            }

                            break;

                            case "RenameProducts":
                            try
                            {
                                
                               _=  new ExportProducts(notifyLogAll).ExportRenameProducts();
                                notifyLogAll.Reset();

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "Rename");
                            }
                            break; 
                            case "ProductUpdateChannel":
                            try
                            {
                                 
                                new ExportProducts(notifyLogAll).ExportProductUpdateChannel();
                                  notifyLogAll.Reset();

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "DeleteFbt-Product");
                            }
                            break;
                             case "DeleteFbt-Product":
                            try
                            {
                                 
                                new ExportProducts(notifyLogAll).ExportToDeleteCustomFields("Fbt-Product");
                               notifyLogAll.Reset();

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "DeleteFbt-Product");
                            }
                            break;
                            case "DeleteVariants":
                            try
                            {
                                
                               new ExportProducts(notifyLogAll).ExportToDeleteVariantsV2();
                                notifyLogAll.Reset();

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "DeleteVariants");
                            }
                            break;
                            case "DeleteWrongVariants":
                            try
                            {
                                
                               new ExportProducts(notifyLogAll).DeleteWrongVariants();
                                notifyLogAll.Reset();

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "DeleteWrongVariants");
                            }
                            break;
                          
                            case "UpdateVariants":
                            try
                            {
                                 
                               new ExportProducts(notifyLogAll).ExportToBigCommerceVariantsV3();
                             notifyLogAll.Reset();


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
                                 
                                new ExportProducts(notifyLogAll).SyncCategoryBigCommerce();
                                notifyLogAll.Reset();

                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "SyncCategory");
                            }break;

                            case "DeleteCoasterProducts":
                            try
                            {
                               _= new ExportProducts(notifyLogAll).ExportToDeleteCoasterProducts();
                                 notifyLogAll.Reset();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "DeleteCoasterProducts");
                            }

                            break;
                             case "DeleteProducts":
                            try
                            {
                               _= new ExportProducts(notifyLogAll).ExportToDeleteProductsV2();
                                 notifyLogAll.Reset();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "DeleteProducts");
                            }

                            break;
                            case "FillPackageApiByPage":
                            try
                            {
                             _= new ImportProducts(notifyLogAll).FillAshleyPackageApiByPage(saveonlypageinfo: false,true);
                                   notifyLogAll.Reset();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "FillAshleyPackageApiByPage");
                            }

                            break;
                            case "DeleteDiscontinued":
                            try
                            {
                                 new ExportProducts(notifyLogAll).DeleteDiscontinuedProducts();
                                   notifyLogAll.Reset();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "DeleteDiscontinued");
                            }

                            break; 
                            case "ExportDescriptionFixProducts":
                            try
                            {
                                _ = new ExportProducts(notifyLogAll).ExportDescriptionFixProducts();  
                                notifyLogAll.Reset();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "ExportDescriptionFixProducts");
                            }

                            break; 
                            case "ExportAuditImages":
                            try
                            {
                                _ = new ExportProducts(notifyLogAll).ExportAuditImages(true);
                                notifyLogAll.Reset();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "ExportAuditImages");
                            }
                              break;   
                            case "ExportSetThumbImages":
                            try
                            {
                                _ = new ExportProducts(notifyLogAll).ExportSetThumbImages();
                                notifyLogAll.Reset();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "ExportAuditImages");
                            }
                              break;   case "ExportSetProductSize":
                            try
                            {
                                _ = new ExportProducts(notifyLogAll).ExportSetProductSize();
                                notifyLogAll.Reset();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "ExportAuditImages");
                            }
                              break; 
                             case "ExportAuditImagesDelete":
                            try
                            {
                                _ = new ExportProducts(notifyLogAll).ExportAuditImages(false);
                                notifyLogAll.Reset();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "ExportAuditImages");
                            }
                              break; 
                            case "ExportAuditProducts":
                            try
                            {
                                _ = new ExportProducts(notifyLogAll).ExportAuditProducts();
                                notifyLogAll.Reset();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "ExportAuditProducts");
                            }

                            break;
                             case "ExportAuditProductsDelete":
                            try
                            {
                                _ = new ExportProducts(notifyLogAll).ExportAuditProducts(false);
                                   notifyLogAll.Reset();
                            }
                            catch (Exception ex)
                            {
                                Program.LogIt(Program.LogType.Error, ex, "ExportAuditProducts");

                            }
                            break;
                            
                            case "AuditDBviaAPI":
                              try
                            {
                                _ = new ImportProducts(notifyLogAll).AuditDBviaAPI();
                                  notifyLogAll.Reset();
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

                taskAshleyDirectByCustomer.StartTimer();
                taskAshleyFillProductDirect.StartTimer();

                taskExportBigCommerce.StartTimer();

                taskFillFromAPIAndSaveAllCoasterProducts.StartTimer();
                taskBigCommerceFilters.StartTimer();

                taskBoxes.ExecuteBegin(null,null);
            }


        }



       
 

    }
}
