 
using System;
using System.Linq;

using System.IO;
using FurnitureCommon;
using System.Text;
using BigCommerceAPI.Data;
using System.Configuration;
using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;
using BigCommerceAPI;
using System.Collections.Generic;
 
using Furniture5.Models;
using System.Threading.Tasks;
using ConsoleTest;

namespace Load
{
    class Program
    {

        public class Work
        {
            private BcApi bcApi = null;
            private CategoryResponse catResponse = null;
            public Work(string clientId, string storeId, string accessToken)
            {
              bcApi =  new BigCommerceAPI.BcApi(clientId,storeId,accessToken);
              catResponse = bcApi.CategoryGetAll();
            }
           
            private void Message(string output)
            {
                Console.WriteLine(output);
            }
            private int CreateOrReturnCategory(BcApi bcApi, string category)
            {

                var cats = bcApi.CategoryGetAll();
                return 0;
            }

            public void Execute()
            {
                var configCSV = new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    PrepareHeaderForMatch = args => args.Header.ToLower(),
                };

                List<ProductDirect> wList = new List<ProductDirect>();

                using (var reader = new StreamReader("wondersignProductData.csv"))
                using (var csv = new CsvReader(reader, configCSV))
                {
                    csv.Context.RegisterClassMap<WondersignDataMap>();
                   
                    #region byrecord
                    //csv.Read();
                    //csv.ReadHeader();
                    //int i = 0;
                    //while (csv.Read())
                    //{
                    //    var r = csv.GetRecord<Data.WondersignData>();
                    //    Message("Loaded:" + i + " " + r.sku);
                    //}
                    #endregion

                    var records = csv.GetRecords<ProductDirect>();
                    int i = 0;
                   foreach(var r in records)
                   {
                        Message("Work on:" + i + " " + r.sku);i++;
                        int indexSlash = r.sku.IndexOf("/");
                        if (indexSlash > 0)
                        {
                           // r.SerialId = r.sku.Substring(0, indexSlash);
                            r.SerialId = r.sku.Substring(0, 4);
                            wList.Add(r);
                            continue;
                        }
                        int indexMinus = r.sku.IndexOf("-");
                        if(indexMinus>0)
                        {
                            r.SerialId = r.sku.Substring(0, indexMinus);
                            wList.Add(r);
                            continue;
                        }
                        if( Char.IsNumber( r.sku[0] ))
                        {
                            r.SerialId = r.sku.Substring(0, 4);
                        }else
                        {
                           r.SerialId = r.sku.Substring(0, 4);
                        }
                        wList.Add(r);
                    }



                    // wList = wList.OrderBy(s => s.SerialId).ThenBy(t => t.productType).ToList();
                    wList = wList.OrderBy(s => s.SerialId).ToList();

                    File.Delete(@"OutputSerialId.csv");
                   using (TextWriter writer = new StreamWriter(@"OutputSerialId.csv", false, System.Text.Encoding.UTF8))
                    {
                        var csvWriter = new CsvWriter(writer, configCSV);


                        csvWriter.WriteRecords(wList); // where values implements IEnumerable

                    }

                }

            }
        }
        
        


        static async Task Main(string[] args)
        {
        
         string BaseUrl = "https://apigw3.ashleyfurniture.com/";
         string customer = "3753000";
         string ClientId = "965d5befdb76472c9ef1ef436dc50e4d";
        //public string UserPassword = "AD_3753000:Gr33nh!lls";
         string UserPassword = "AD_3753000:Greenh!lls50";
         string directApiKey = "2503838c02de4480979988aa635a096e";
         string directApiClientId = "8baab116aed24d008865a31b8df5b679";


            RepoDb.SqlServerBootstrap.Initialize();


           string s =  DatabaseService.ConnectionCheckDatabase();
     
            
             //List<AshleyApi.Productdetail> prodDetailList = new List<AshleyApi.Productdetail>();
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(BaseUrl, customer, ClientId, UserPassword, directApiClientId, directApiKey))
            {
                FurnitureCommon.ProductDirectSearchResult result = null;
                int i = 1, sum = 0 ;
                DateTime start = DateTime.Now;
                do
                {
                    try
                    {
                        result = api.GetAllProductDirect(i, 75, customer, "ECR");

                        if (result != null && result.productDetails != null)
                        {

                            foreach (var insert in result.productDetails)
                            {
                                sum += await DatabaseService.ProductUpdateOrInsert(insert.sku, api.Serialize(insert));
                            }
                            
                            //prodDetailList.AddRange(result.productDetails);
                        }

                        Console.WriteLine(sum + " of " + result.totalSearchCount);


                        if (result.productDetails == null) break;
                        
                        i++;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(ex.ToString());
                    }
                    

                } while (result.productDetails.Count() <= 75);

                Console.WriteLine((DateTime.Now-start).TotalMinutes+" minutes");
            }



            // var ret = api.GetProductDetails("1660125");


            //KeyValueConfigurationCollection settings = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None).AppSettings.Settings;

            //Work work = new Work(settings["ClientId"].Value, settings["StoreId"].Value, settings["AccessToken"].Value);

            //work.Execute();



            //string Random = "15";
            ////string json = File.ReadAllText("Prod.json");

            //BigCommerceAPI.Data.Product prod = new BigCommerceAPI.Data.Product();
            //prod.name = "BigCommerceVariants Images "+ Random;
            //prod.price = "12.96";
            ////prod.date_created = DateTime.Now.AddDays(-1);
            ////prod.date_modified = DateTime.Now;
            //prod.images = new BigCommerceAPI.Data.ProductImage[2];
            //prod.images[0] = new BigCommerceAPI.Data.ProductImage()
            //{
            //    image_url = "https://ashleyfurniture.scene7.com/is/image/AshleyFurniture/7500138-10x8-CROP?$AFHS-PDP-Zoomed$",
            //    is_thumbnail = true
            //};
            //prod.images[1] = new BigCommerceAPI.Data.ProductImage()
            //{
            //    image_url = "https://ashleyfurniture.scene7.com/is/image/AshleyFurniture/7500438-10x8-CROP?$AFHS-PDP-Zoomed$",
            //};

            //prod.categories = new int[] { 24 };
            //prod.weight = 4;
            //prod.type = "physical";
            //prod.variants = new BigCommerceAPI.Data.ProductVariant[]
            //{
            //  new BigCommerceAPI.Data.ProductVariant()
            //  {
            //      sku="SKU-BLU24"+Random,
            //      image_url="https://ashleyfurniture.scene7.com/is/image/AshleyFurniture/7500238-10x8-CROP?$AFHS-PDP-Zoomed$",
            //      option_values= new BigCommerceAPI.Data.OptionValue[1]{
            //      new BigCommerceAPI.Data.OptionValue ()
            //      {
            //          option_display_name="Select Color",
            //          label="Blue"
            //      }
            //    }
            //  },
            //  new BigCommerceAPI.Data.ProductVariant()
            //  {
            //      sku="SKU-GRAY24"+Random,
            //      image_url="https://ashleyfurniture.scene7.com/is/image/AshleyFurniture/7500938-SET-10X8-CROP1?$AFHS-PDP-Zoomed$",
            //      option_values= new BigCommerceAPI.Data.OptionValue[1]{
            //      new BigCommerceAPI.Data.OptionValue ()
            //      {
            //          option_display_name="Select Color",
            //          label="Gray"
            //      }
            //    }
            //  }
            //};
            //var cats = bcApi.CategoryGetAll();

            //Category cat1 = cats.data[0];
            //cat1.parent_id = 0;
            //cat1.id = 0;
            //cat1.name = "Furniture New";
            //cat1.custom_url.url = "/furniturenew/";

            //bcApi.CategoryCreate(cat1);

            //var cat = bcApi.CategoryCreate(new BigCommerceAPI.Data.Category()
            //{
            //    name="Furniture New",
            //    parent_id=24//,
            //    //description= "We offer a wide variety",
            //    //views= 1050,
            //    //sort_order=3,
            //    //is_visible= true,
            //    //page_title= "Title Furniture New",
            //    //default_product_sort="use_store_settings",
            //    //custom_url=new BigCommerceAPI.Data.Custom_Url()
            //    //{
            //    //url="/furnitureNew/",
            //    //is_customized=false
            //    //}
            // });

            //var cats2 = bcApi.CategoryGetAll();

            //bcApi.CategoryDelete(cat.data.id);

            //var cats1 = bcApi.CategoryGetAll();

            ////var brand = bcApi.BrandCreate(new BigCommerceAPI.Data.Brand()
            //// {
            ////     name = "Signature Design by Ashley®",
            ////     image_url = "https://cdn11.bigcommerce.com/s-vxysi4y4go/images/stencil/100x100/x/signaturedesign_logo_1513891319__09840.original.jpg"
            //// });

            //// var brands = bcApi.BrandGetAll();

            //// bcApi.BrandDelete(brand.data.id);

            //// var brands1 = bcApi.BrandGetAll();

            ////bcApi.VariantsGet("SKU-GRAY2412");

            ////bcApi.ProductDelete(132);

            ////json = File.ReadAllText("Prod.json");



            //FurnitureAPI api = new FurnitureAPI();

            //var ret = api.GetListDirect();




        }
    }
}
