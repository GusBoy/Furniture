using Newtonsoft.Json.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
 
using System.IO;
using Newtonsoft.Json.Converters;
using System.Text;

namespace Load
{
    class Program
    {
        static void Main(string[] args)
        {
            string ClientId = "s1ajbv68r7jtm2sm8q2xg1ql18fg1je";
            string StoreId = "v6qnks6i43";
            string AccessToken = "1l70so0x5nanebdmdj2grt2yhdt21o";

            string Random = "7";

            BigCommerceAPI.BcApi bcApi = new BigCommerceAPI.BcApi(ClientId, StoreId, AccessToken);

            //string json = File.ReadAllText("Prod.json");

            BigCommerceAPI.Data.Product prod = new BigCommerceAPI.Data.Product();
            prod.name = "BigCommerceVariants Images "+ Random;
            prod.price = "12.96";
            //prod.date_created = DateTime.Now.AddDays(-1);
            //prod.date_modified = DateTime.Now;
            prod.images = new BigCommerceAPI.Data.ProductImage[2];
            prod.images[0] = new BigCommerceAPI.Data.ProductImage()
            {
                image_url = "https://ashleyfurniture.scene7.com/is/image/AshleyFurniture/7500138-10x8-CROP?$AFHS-PDP-Zoomed$",
                is_thumbnail = true
            };
            prod.images[1] = new BigCommerceAPI.Data.ProductImage()
            {
                image_url = "https://ashleyfurniture.scene7.com/is/image/AshleyFurniture/7500438-10x8-CROP?$AFHS-PDP-Zoomed$",
            };

            prod.categories = new int[] { 24 };
            prod.weight = 4;
            prod.type = "physical";
            prod.variants = new BigCommerceAPI.Data.ProductVariant[]
            {
              new BigCommerceAPI.Data.ProductVariant()
              {
                  sku="SKU-BLU24"+Random,
                  image_url="https://ashleyfurniture.scene7.com/is/image/AshleyFurniture/7500238-10x8-CROP?$AFHS-PDP-Zoomed$",
                  option_values= new BigCommerceAPI.Data.OptionValue[1]{
                  new BigCommerceAPI.Data.OptionValue ()
                  {
                      option_display_name="Select Color",
                      label="Blue"
                  }
                }
              },
              new BigCommerceAPI.Data.ProductVariant()
              {
                  sku="SKU-GRAY24"+Random,
                  image_url="https://ashleyfurniture.scene7.com/is/image/AshleyFurniture/7500938-SET-10X8-CROP1?$AFHS-PDP-Zoomed$",
                  option_values= new BigCommerceAPI.Data.OptionValue[1]{
                  new BigCommerceAPI.Data.OptionValue ()
                  {
                      option_display_name="Select Color",
                      label="Gray"
                  }
                }
              }
            };

           

            Newtonsoft.Json.JsonSerializer serializer = new JsonSerializer();
            serializer.Converters.Add(new BigCommerceAPI.Data.CustomDateTimeConverter());
            serializer.NullValueHandling = NullValueHandling.Ignore;
            serializer.DefaultValueHandling = DefaultValueHandling.Ignore;
            serializer.Formatting = Formatting.Indented;

            
            MemoryStream mem = new MemoryStream();
            using (StreamWriter sw = new StreamWriter(mem))
            using (JsonWriter writer = new JsonTextWriter(sw))
            {
                serializer.Serialize(writer, prod);

            }

           string json = Encoding.UTF8.GetString(mem.ToArray());

            //  string json = JsonConvert.SerializeObject(prod, Formatting.Indented, new BigCommerceAPI.CustomJsonConverter(typeof(BigCommerceAPI.Data.Product)));
             //json = File.ReadAllText("Prod.json");
            bcApi.CreateProduct(json);

           var prods = bcApi.GetProducts(1, 0);


            bool LoadOnline = false;
            if (LoadOnline)
            {

                string path = System.Configuration.ConfigurationManager.AppSettings["path"]; // @"C:\Projects\orange5\Furniture\Load\bin\Files\";

                FurnitureAPI api = new FurnitureAPI();

                int pages = 1;
                for (var i = 0; i < pages; i++)
                {

                    var data = api.GetList(i, 300);
                    if (i == 0)
                    {
                        pages = data.metadata.totalRecords / 300 + 2;
                    }
                    string nameFile = (i < 10) ? ("0" + i) : ("" + i);
                    using (StreamWriter sw = File.CreateText(path + nameFile + ".json"))
                    {
                        sw.WriteLine(data.JsonData);
                    }
                    Console.Write(i + " ");

                }
            }

            string accept = "application/json";
            string contentType = "application/json";

            JObject authConfig = JObject.Parse(File.ReadAllText(@"C:\Projects\orange5\Furniture\Load\gulpfile.config.sample.json"));

            Catalog.Client.Configuration config = Catalog.Client.Configuration.Default;
            config.ApiKey.Add("X-Auth-Token", (string)authConfig["accessToken"]);
            config.BasePath = config.BasePath.Replace("{$$.env.store_hash}", (string)authConfig["storeId"]);


            Catalog.Api.ProductsApi productsApi = new Catalog.Api.ProductsApi(config);

            try
            {


                Catalog.Model.InlineResponse2001 response = productsApi.GetProducts();

                foreach (var product in response.Data)
                {
                    Console.WriteLine(product);
                }

                Catalog.Api.ProductsApi productsApi1 = new Catalog.Api.ProductsApi(config);

                Catalog.Model.ProductResponse p = productsApi1.GetProductById(response.Data[0].Id, accept, contentType);
                Console.WriteLine(p.Data);

                Catalog.Api.ProductCustomFieldsApi custApi = new Catalog.Api.ProductCustomFieldsApi(config);
                custApi.GetCustomFields(response.Data[0].Id, accept, contentType);
                Catalog.Model.InlineResponse2008 prodFull = custApi.GetCustomFieldById(response.Data[0].Id, 0, accept, contentType);

            }
            catch (Exception e)
            {
                Console.WriteLine("Exception when calling ProductsApi.GetProducts: " + e.ToString());
            }














        }
    }
}
