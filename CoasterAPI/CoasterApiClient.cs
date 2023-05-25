using System;
using System.Threading.Tasks;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using System.Net.Http;
using Newtonsoft.Json.Converters;
using FurnitureCommon;

namespace CoasterAPI
{   
    public class CoasterApiClient : IDisposable
    {
        public class CustomDateTimeConverter : IsoDateTimeConverter
        {
            public CustomDateTimeConverter()
            {
                //base.DateTimeFormat = "yyyy-MM-dd";
                base.DateTimeFormat = "yyyy-MM-ddTHH:mm:ss";
            }
        }

        private string BaseUrl = "";
        private string keyCode = "";
        public CoasterApiClient(string baseurl, string keyCode)
        {
            BaseUrl = baseurl;
            this.keyCode = keyCode;
        }

        public static T Deserialize<T>(string json)
        {
            return JsonConvert.DeserializeObject<T>(json);
        }

        public string Serialize(object obj)
        {
            Newtonsoft.Json.JsonSerializer serializer = new JsonSerializer();
            serializer.Converters.Add(new CustomDateTimeConverter());
            serializer.NullValueHandling = NullValueHandling.Ignore;
            serializer.DefaultValueHandling = DefaultValueHandling.Ignore;
            serializer.Formatting = Formatting.Indented;

            string json = string.Empty;
            using (MemoryStream mem = new MemoryStream())
            {
                using (StreamWriter sw = new StreamWriter(mem))
                using (JsonWriter writer = new JsonTextWriter(sw))
                {
                    serializer.Serialize(writer, obj);
                }
                json = Encoding.UTF8.GetString(mem.ToArray());
            }
            return json;
        }
        private async Task<string> ProcessWebRequest(string urlWithParameters)
        {
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("Accept-Language", "en");
                client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");
                client.DefaultRequestHeaders.Add("keyCode", keyCode);

                var request = await client.GetAsync(BaseUrl + urlWithParameters);
                return await request.Content.ReadAsStringAsync();
            }
        }
        public async Task<CoasterInventoryAPI[]> GetInventoryList(string warehouseCode = "", string filter = "")
        {
            var jsonResult = await ProcessWebRequest("product/GetInventoryList?filterCode=" + filter + "&warehouseCode=" + warehouseCode);
            return JsonConvert.DeserializeObject<CoasterInventoryAPI[]>(jsonResult);
        }
        public async Task<CoasterPriceAPI[]> GetPrices(string customerNumber = "", string warehouseCode = "", string filter = "")
        {
            var jsonResult = await ProcessWebRequest("product/GetPriceList?filterCode=" + filter + "&customerNumber=" + customerNumber +"&warehouseCode=" + warehouseCode);
            return JsonConvert.DeserializeObject<CoasterPriceAPI[]>(jsonResult);
        }
        public async Task<CoasterCategoryAPI[]> GetCategoriesAll()
        {            
            var jsonResult = await ProcessWebRequest("product/GetCategoryList");
            return JsonConvert.DeserializeObject<CoasterCategoryAPI[]>(jsonResult);
        }
        public async Task<CoasterCollectionAPI[]> GetCollections()
        {
            var jsonResult = await ProcessWebRequest("product/GetCollectionList");
            return JsonConvert.DeserializeObject<CoasterCollectionAPI[]>(jsonResult);
        }
        public async Task<CoasterGroupAPI[]> GetGroups()
        {
            var jsonResult = await ProcessWebRequest("product/GetGroupList");
            return JsonConvert.DeserializeObject<CoasterGroupAPI[]>(jsonResult);
        }
        public async Task<CoasterStyleAPI[]> GetStyles()
        {
            var jsonResult = await ProcessWebRequest("product/GetStyleList");
            return JsonConvert.DeserializeObject<CoasterStyleAPI[]>(jsonResult);
        }
        public async Task<ProductChangeAPI> GetProductChanges()
        {
            var jsonResult = await ProcessWebRequest("product/GetProductChanges");
            return JsonConvert.DeserializeObject<ProductChangeAPI>(jsonResult);
        }
        
        public async Task<CoasterProductAPI[]> GetProductsAll(int startRow = 1, int endRow = 100000, string filter = "")
        {
            var jsonResult = await ProcessWebRequest("product/GetProductList?filters=" + filter + "&startRow=" + startRow + "&endRow=" + endRow);
            return JsonConvert.DeserializeObject<CoasterProductAPI[]>(jsonResult);
        }

        public void Dispose()
        {

        }
    }
}
