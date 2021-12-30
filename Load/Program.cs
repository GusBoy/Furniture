using Newtonsoft.Json.Linq;
using System;
 
using System.IO;

namespace Load
{
    class Program
    {
        static void Main(string[] args)
        {
            string ClientId = "s1ajbv68r7jtm2sm8q2xg1ql18fg1je";
            string StoreId = "v6qnks6i43";
            string AccessToken = "1l70so0x5nanebdmdj2grt2yhdt21o";

            BigCommerceAPI.BcApi bcApi = new BigCommerceAPI.BcApi(ClientId, StoreId, AccessToken);

            bcApi.CreateProduct();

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
