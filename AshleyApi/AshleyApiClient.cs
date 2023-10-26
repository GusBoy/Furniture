using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Net;

using Newtonsoft.Json;
using System.Net.Http;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using FurnitureCommon;
using System.Web;

namespace AshleyApi
{
    public class ResultJson
        {
            public int status { get; set; }
            /// <summary>
            /// title error
            /// </summary>
            public string title { get; set; }
            public string type { get; set; }

            /// <summary>
            /// list of error
            /// </summary>
            public Dictionary<string, string> errors { get; set; }

            public HttpStatusCode Status;

            public string Result = "";
        }


    

    public  class AshleyApiClient:IDisposable,IAshleyApiClient
    {
        public class CustomDateTimeConverter : IsoDateTimeConverter
        {
            public CustomDateTimeConverter()
            {
                //base.DateTimeFormat = "yyyy-MM-dd";
                base.DateTimeFormat = "yyyy-MM-ddTHH:mm:ss";
            }
        }

        public string[] divisions = new string[] { "AD", "BC", "E", "KL", "O", "UV", "Z" };//"X"


        private string BaseUrl = "https://apigw3.ashleyfurniture.com/";
        private string Customer = "";// "1703700";
        private string ClientId = "";//"965d5befdb76472c9ef1ef436dc50e4d";
        //public string UserPassword = "AD_3753000:Gr33nh!lls";
        private string UserPassword = "";// "ad_banner:Life123";
        private string directApiKey = "";// "2503838c02de4480979988aa635a096e";
        private string directApiClientId = "";// "8baab116aed24d008865a31b8df5b679";

        private string ashleyShipToAddress = "";//"50 Eswin Street, Cincinnati, Ohio 45218";
        public string Warehouse  { get;set; } ="15";

        public AshleyApiClient(string baseurl,string customer,string ashleyClientId,string ashleyPwd,
         string directApiClientId,string directApiKey, string ashleyShipToAddress, string warehouse)
        { 
            BaseUrl = baseurl;
            Customer = customer;
            ClientId= ashleyClientId;
            UserPassword= ashleyPwd;
            this.directApiKey = directApiKey;
            this.directApiClientId = directApiClientId;
            this.ashleyShipToAddress = ashleyShipToAddress;
            this.Warehouse = warehouse;
        }

        public static T Deserialize<T>(string json)
        {
          return  JsonConvert.DeserializeObject<T>(json);
        }

        T IAshleyApiClient.Deserialize<T>(string json)
        {
            return AshleyApiClient.Deserialize<T>(json);
        }

        public  string Serialize(object obj)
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


        private ResultJson GetRequestDirect(string url, string jsonData, string method = "GET")
        {

            ResultJson result = new ResultJson();
            try
            {
                //System.Net.Http.HttpClient req = new System.Net.Http.HttpClient();

                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(BaseUrl + url);
                req.UserAgent= "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/96.0.4664.110 Safari/537.36";
                req.Accept = "application/json";
                req.ContentType = "application/json";

                req.Method = method;
                req.Headers["sec-ch-ua"] = "\" Not A;Brand\"; v = \"99\", \"Chromium\"; v = \"96\", \"Google Chrome\"; v = \"96\"";
               // req.Headers["DBT"] = "1";
                req.Headers["Accept-Language"] = "en-US";
                req.Headers["sec-ch-ua-mobile"] = "?0";
                req.Headers["apikey"] = directApiKey;
                req.Headers["client-id"] = directApiClientId;
                req.Headers["sec-ch-ua-platform"] = "Windows";
               // req.Headers["Origin"] = "https://catalog.ashleydirect.com";
                req.Headers["Origin"] = "https://home.ashleydirect.com";
                //req.Headers["Referer"] = "https://home.ashleydirect.com";
                req.Referer="https://home.ashleydirect.com/";

                req.Headers["Sec-Fetch-Site"] = "cross-site";
                req.Headers["Sec-Fetch-Mode"] = "cors";
                req.Headers["Sec-Fetch-Dest"] = "empty";
                req.Headers.Add(HttpRequestHeader.AcceptEncoding, "gzip, deflate, br");

               // string jsonData = "{  \"customerDetails\": {     \"customerNumber\": \"3753000\",    \"shipTo\": \"\",    \"allShipTo\": true,    \"environment\": \"AFI\",    \"warehouse\": [ \"ECR\" ],    \"checkWarehouseOverrides\": true,    \"noShowPricing\": false,    \"securityAccesses\": {      \"customerEdiAuthorization\": true,      \"customerServiceAuthorization\": false,      \"marketingSpecialistAuthorization\": false,      \"homeStoreAuthorization\": false,      \"aTPAuthorization\": true,      \"mSEdiAuthorization\": false,      \"hasPricingAuthorization\": true,      \"isITAdmin\": false,      \"wishListAuthorization\": false,      \"isMasterUser\": false    }  },  \"includePrice\": true,  \"includeATP\": true,  \"includeTags\": true,  \"includeVideo\": false}";
                if (jsonData != null)
                {
                    using (var streamWriter = new StreamWriter(req.GetRequestStream()))
                    {
                        streamWriter.Write(jsonData);
                    }
                }

                

                    using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    using (var str = resp.GetResponseStream())
                   
                    using (var sr = new StreamReader(str))

                    {
                        string responseText = sr.ReadToEnd();
                        result.Result = responseText;
                    }

                    result.Status = resp.StatusCode;

                }
            }
            catch (WebException e)
            {
                if(e.Response==null)
                {
                    result.errors = new Dictionary<string, string>();
                    result.errors.Add("exception", e.Message);
                    return result;
                }
                

                using (WebResponse response = e.Response)
                {
                    HttpWebResponse resp = (HttpWebResponse)response;
                    using (var str = resp.GetResponseStream())
                    //using (var gsr = new GZipStream(str, CompressionMode.Decompress))
                    using (var sr = new StreamReader(str))

                    {
                        string responseText = sr.ReadToEnd();

                        result = JsonConvert.DeserializeObject<ResultJson>(responseText);

                        result.Status = resp.StatusCode;


                    }

                }
            }
            catch (Exception ex)
            {

                result.errors = new Dictionary<string, string>();
                result.errors.Add("exception", ex.Message);


            }

            return result;
        }
        
        public ItemStatusWeeklyResultsReturn GetAllProductDirectByDivisions(string customer,string warehouse,string division)
        {
            Guid searchId = Guid.NewGuid();

            string jsonData = "{ " +
                 "\"criteria\": {" +
           "\"sortExpression\": {" +
            "\"type\": 0," +
            "\"sortBy\": 0" +
            "}," +
        "\"hideOutOfStock\": false," +
        "\"pageIndex\": 1," +
        "\"pageCount\": 25," +
        "\"groupingList\": []," +
        "\"itemCategoryList\": []," +
        "\"itemStatus\": []," +
        "\"seriesShowroomList\": []," +
        "\"seriesDivisionKeyList\": [" +
            "\""+division+"\"" +
        "]," +
        "\"warehouse\": \""+warehouse+"\"," +
        "\"itemExpressShip\": false," +
        "\"searchText\": \"\"," +
        "\"searchResultId\": \""+searchId+"\"," +
        "\"noPagination\": true" +
    "}," +
    "\"customerDetails\": {" +
        "\"customerNumber\": \""+customer+"\"," +
        "\"shipTo\": \"\"," +
        "\"allShipTo\": true," +
        "\"hasCustomerServiceAccess\": false" +
                     "}" +
    "}";



            ResultJson data = GetRequestDirect("ashley-direct-itemstatus-experience/ItemStatus/search-weekly-item-atp", jsonData, "POST");
            ItemStatusWeeklyResultsReturn prods = null;
            

            if (data.Status == HttpStatusCode.OK)
            {
                prods = JsonConvert.DeserializeObject<ItemStatusWeeklyResultsReturn>(data.Result);
            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
            }
           
            return prods;

        }
        

        public ProductDirectSearchResult GetAllProductPackagesDirect(int page,int pagecount,string customer,string warehouse)
        {
          string jsonData = "{\"productSearchCriteria\": {"+
		//"\"catalogItemCategories\": \"Kids - Furniture Packages - Bed and Dresser\","+
		"\"categoryType\": 1,"+
		"\"includeFilterOptions\": true,"+
		"\"isCountApplicable\": true,"+
		"\"pageIndex\": "+page+","+
		"\"pageCount\": "+pagecount+","+
		"\"searchText\": \"\","+
		"\"sortExpression\": {"+
			"\"type\": 0,"+
			"\"sortBy\": 0,"+
			"\"index\": 0"+
		"},"+
		"\"filterOptionsId\": \"\","+
		"\"previousFilterOptionsId\": \"\","+
		"\"searchResultId\": \"\","+
		"\"previousSearchResultId\": \"\","+
		"\"sequenceNumber\": 0,"+
		"\"divisionKey\": \"\","+
		"\"warehousesForFilter\": [],"+
		"\"itemStatus\": ["+
			"\"Current\","+
			"\"New\""+
		"],"+
		"\"itemShopBy\": ["+
			"11,12"+
		"]"+
	"},"+
	"\"customerDetails\": {"+
		"\"customerNumber\": \""+customer+"\","+
		"\"shipTo\": \"\","+
		"\"allShipTo\": true,"+
		"\"environment\": \"AFI\","+
		"\"warehouse\": ["+
			"\""+warehouse+"\""+
		"],"+
		"\"checkWarehouseOverrides\": true,"+
		"\"noShowPricing\": false,"+
		"\"securityAccesses\": {"+
			"\"customerEdiAuthorization\": true,"+
			"\"customerServiceAuthorization\": false,"+
			"\"marketingSpecialistAuthorization\": false,"+
			"\"homeStoreAuthorization\": false,"+
			"\"aTPAuthorization\": true,"+
			"\"mSEdiAuthorization\": false,"+
			"\"hasPricingAuthorization\": true,"+
			"\"isITAdmin\": false,"+
			"\"wishListAuthorization\": false,"+
			"\"isMasterUser\": false,"+
			"\"relevanceSortPreview\": true"+
		"}"+
	"}"+
"}";

           
           // https://apigw3.ashleyfurniture.com/ashley-direct-catalog-experience/Catalog/product-search
            ResultJson data = GetRequestDirect("ashley-direct-catalog-experience/Catalog/product-search", jsonData, "POST");
            ProductDirectSearchResult prods = null;
            List<string> list = new List<string>();
            JObject items = JObject.Parse(data.Result);
            if (items != null)
            {
                IList<JToken> results = items["productDetails"].Children().ToList();

                foreach (var r in results)
                {
                    list.Add(r.ToString());
                }
                
            }

            if (data.Status == HttpStatusCode.OK)
            {
                prods = JsonConvert.DeserializeObject<ProductDirectSearchResult>(data.Result);
               
            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
            }
            if (list.Count>0)
            {
                prods.Json = list.ToArray();
            }
            
            return prods;

        }
        

        public ProductDirectSearchResult GetAllProductDirect(int page,int pagecount,string customer,string warehouse,string searchText="")
        {
            //string jsonData1 = "{  \"customerDetails\": {     " +
            //    "\"customerNumber\": \""+Customer+"\",    \"shipTo\": \"\",    \"allShipTo\": true,    \"environment\": \"AFI\",    " +
            //    "\"warehouse\": [ \"ECR\" ],    \"checkWarehouseOverrides\": true,    \"noShowPricing\": false,    \"securityAccesses\": {      \"customerEdiAuthorization\": true,      \"customerServiceAuthorization\": false,      \"marketingSpecialistAuthorization\": false,      \"homeStoreAuthorization\": false,      \"aTPAuthorization\": true,      \"mSEdiAuthorization\": false,      \"hasPricingAuthorization\": true,      \"isITAdmin\": false,      \"wishListAuthorization\": false,      \"isMasterUser\": false    }  },  \"includePrice\": true,  \"includeATP\": true,  \"includeTags\": true,  \"includeVideo\": false}";

            string jsonData = "{\"productSearchCriteria\":" +
                "{" +
                //"\"catalogItemCategories\":\"Furniture - Bedroom - Bedroom Chairs\"," +
                //"\"categoryType\":2," +
                "\"includeFilterOptions\":true,\"" +
                "isCountApplicable\":true," +
                "\"pageIndex\":"+ page + "," +
                "\"pageCount\":"+ pagecount + "," +
                "\"searchText\":\""+searchText+"\"," +
                "\"sortExpression\":{\"type\":0,\"sortBy\":0,\"index\":0}," +
                "\"filterOptionsId\":\"\",\"previousFilterOptionsId\":\"\",\"searchResultId\":\"\",\"previousSearchResultId\":\"\"," +
                "\"sequenceNumber\":0,\"divisionKey\":\"\",\"warehousesForFilter\":[],\"itemShopBy\":[12,11]," +
                "\"itemStatus\":[\"Current\",\"New\"]},\"customerDetails\":" +
                "{\"customerNumber\":\""+ customer + "\",\"shipTo\":\"" + ashleyShipToAddress + "\",\"allShipTo\":true," +
                "\"environment\":\"AFI\",\"warehouse\":[\""+ warehouse + "\"]," +
                "\"checkWarehouseOverrides\":true,\"noShowPricing\":false," +
                "\"securityAccesses\":{\"customerEdiAuthorization\":true," +
                "\"customerServiceAuthorization\":false,\"marketingSpecialistAuthorization\":false," +
                "\"homeStoreAuthorization\":false,\"aTPAuthorization\":true," +
                "\"mSEdiAuthorization\":false,\"hasPricingAuthorization\":true,\"isITAdmin\":false," +
                "\"wishListAuthorization\":false,\"isMasterUser\":false}}}";

           

            ResultJson data = GetRequestDirect("ashley-direct-catalog-experience/Catalog/product-search", jsonData, "POST");
            ProductDirectSearchResult prods = null;
            List<string> list = new List<string>();
            JObject items = JObject.Parse(data.Result);
            if (items != null)
            {
                var isDetails = items.Properties().FirstOrDefault(pr=>pr.Name=="productDetails");
                if (isDetails != null)
                {
                    IList<JToken> results = items["productDetails"].Children().ToList();

                    foreach (var r in results)
                    {
                        list.Add(r.ToString());
                    }
                }
            }

            if (data.Status == HttpStatusCode.OK)
            {
                prods = JsonConvert.DeserializeObject<ProductDirectSearchResult>(data.Result);
            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
            }
            if (list.Count>0)
            {
                prods.Json = list.ToArray();
            }
            
            return prods;

        }
        
        public ProductDirectWithJson GetProductDetailsDirectWithJson(string sku)
        {
      string jsonData="{\"customerDetails\": { "+
		"\"customerNumber\": \""+Customer+"\",\"shipTo\": \"" + ashleyShipToAddress + "\","+
		"\"allShipTo\": true,\"environment\": \"AFI\",	\"warehouse\": [\""+Warehouse+"\"],"+
		"\"checkWarehouseOverrides\": true,\"noShowPricing\": false,"+
		"\"securityAccesses\": {"+
			"\"customerEdiAuthorization\": true,"+
			"\"customerServiceAuthorization\": false,"+
			"\"marketingSpecialistAuthorization\": false,"+
			"\"homeStoreAuthorization\": false,"+
			"\"aTPAuthorization\": true,"+
			"\"mSEdiAuthorization\": false,"+
			"\"hasPricingAuthorization\": true,"+
			"\"isITAdmin\": false,"+
			"\"wishListAuthorization\": false,"+
			"\"isMasterUser\": false"+
		"}"+
	"},"+
	"\"includePrice\": true,"+
	"\"includeATP\": true,"+
	"\"includeTags\": true,"+
	"\"includeVideo\": false"+
    "}";



            //string jsonDataGreg = "{  \"customerDetails\": {     " +
            //    "\"customerNumber\": \""+Customer+ "\",    \"shipTo\": \"" + ashleyShipToAddress + "\",    \"allShipTo\": true,   " +
            //    " \"environment\": \"AFI\",    " +
            //    "\"warehouse\": [ \""+Warehouse+"\" ],    \"checkWarehouseOverrides\": true,    " +
            //    "\"noShowPricing\": false,    \"securityAccesses\": " +
            //    "{      \"customerEdiAuthorization\": true,      \"customerServiceAuthorization\": false,      " +
            //    "\"marketingSpecialistAuthorization\": false,      \"homeStoreAuthorization\": false,      " +
            //    "\"aTPAuthorization\": true,      \"mSEdiAuthorization\": false,      " +
            //    "\"hasPricingAuthorization\": true,      \"isITAdmin\": false," +
            //    "      \"wishListAuthorization\": false,      \"isMasterUser\": false    }  },  " +
            //    "\"includePrice\": true,  \"includeATP\": true,  \"includeTags\": true,  \"includeVideo\": false}";

            ResultJson data = GetRequestDirect("ashley-direct-catalog-experience/Catalog/product-detail/" + sku, jsonData, "POST");
            
            ProductDirectWithJson prod = new ProductDirectWithJson();

            if (data.Status == HttpStatusCode.OK)
            {
                    prod.Json = data.Result;
                  prod.Product = JsonConvert.DeserializeObject<ProductDirect>(data.Result);


            }
            else
            {
                if (data.errors != null)
                {
                    throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors) + " sku:" + sku);
                }else
                {
                    throw new Exception("HttpStatus:" + (int)data.Status + " " +data.title+" sku:"+sku);
                }
            }

            return prod;

        }
        public ProductDirect GetProductDetailsDirect(string sku)
        {
            string jsonData = "{  \"customerDetails\": {     " +
                "\"customerNumber\": \""+Customer+ "\",    \"shipTo\": \"" + ashleyShipToAddress + "\",    \"allShipTo\": true,    \"environment\": \"AFI\",    " +
                "\"warehouse\": [ \""+Warehouse+"\" ],    \"checkWarehouseOverrides\": true,    \"noShowPricing\": false,    \"securityAccesses\": {      \"customerEdiAuthorization\": true,      \"customerServiceAuthorization\": false,      \"marketingSpecialistAuthorization\": false,      \"homeStoreAuthorization\": false,      \"aTPAuthorization\": true,      \"mSEdiAuthorization\": false,      \"hasPricingAuthorization\": true,      \"isITAdmin\": false,      \"wishListAuthorization\": false,      \"isMasterUser\": false    }  },  \"includePrice\": true,  \"includeATP\": true,  \"includeTags\": true,  \"includeVideo\": false}";

            ResultJson data = GetRequestDirect("ashley-direct-catalog-experience/Catalog/product-detail/" + sku, jsonData, "POST");

            ProductDirect prod = null;

            if (data.Status == HttpStatusCode.OK)
            {
                prod = JsonConvert.DeserializeObject<ProductDirect>(data.Result);

            }
            else
            {
                if (data.errors != null)
                {
                    throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors) + " sku:" + sku);
                }
                else
                {
                    throw new Exception("HttpStatus:" + (int)data.Status + " " + data.title + " sku:" + sku);
                }
            }

            return prod;

        }

        public async Task<SeriesList> GetSeriesAllAsync(int page, int limit=100)
        {
            using (var client = new HttpClient())
            {
                
                client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                client.DefaultRequestHeaders.Add("Client_Id", ClientId);
                client.DefaultRequestHeaders.Add("Accept-Language", "en");
                client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");

                var request = await client.GetAsync(BaseUrl+ "productinformation/Series?Customer=" + Customer+
                    //"SeriesIds=string&Status=string" +
                    //"&Warehouse=string&Environment=string" +
                    //"&Customer=string" +
                    "&ShipTo=" + HttpUtility.UrlEncode(ashleyShipToAddress) +
                    //"&FilterByParty=string" +
                    "&Page="+ page +
                    "&Limit=" +limit
                    //+"&StartUtcLastModifiedDateTime=2019-08-24T14%3A15%3A22Z" +
                    //"&EndUtcLastModifiedDateTime=2019-08-24T14%3A15%3A22Z"
                    );
                var responseText = await request.Content.ReadAsStringAsync();

                SeriesList elist = JsonConvert.DeserializeObject<SeriesList>(responseText);

                return elist;
            }
        }

         public Categorieslist [] GetCategoriesDirect()
        {
            string jsonData = "{\"customerNumber\":\""+Customer+"\",\"shipTo\":\"\",\"allShipTo\":true,\"environment\":\"AFI\",\"warehouse\":[\""+Warehouse+"\"],\"checkWarehouseOverrides\":true,\"noShowPricing\":false,\"securityAccesses\":{\"customerEdiAuthorization\":true,\"customerServiceAuthorization\":false,\"marketingSpecialistAuthorization\":false,\"homeStoreAuthorization\":false,\"aTPAuthorization\":true,\"mSEdiAuthorization\":false,\"hasPricingAuthorization\":true,\"isITAdmin\":false,\"wishListAuthorization\":false,\"isMasterUser\":false}}";

            ResultJson data = GetRequestDirect("ashley-direct-catalog-experience/Catalog/product-categories-with-image", jsonData, "POST");

            Categorieslist [] catList = null;

            if (data.Status == HttpStatusCode.OK)
            {
                catList = JsonConvert.DeserializeObject<RootCategorieslist>(data.Result).categoriesList;

            }
            else
            {
                if (data.errors != null)
                {
                    throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors) + " GetCategoriesDirect");
                }
                else
                {
                    throw new Exception("HttpStatus:" + (int)data.Status + " " + data.title + " GetCategoriesDirect" );
                }
            }

            return catList;
        }

        //public Categorieslist [] GetProductDirectList(int page,int pageCount=75)
        //{
        //    Guid searchGuid = Guid.NewGuid();
        //    string jsonData = "{\"productSearchCriteria\":{\"catalogItemCategories\":\"Kids - Furniture Packages - Bed and Dresser\",\"categoryType\":1,\"includeFilterOptions\":false,\"isCountApplicable\":true," +
        //        "\"pageIndex\":"+page+",\"pageCount\":"+pageCount+"," +
        //        "\"searchText\":\"\",\"sortExpression\":{\"type\":0,\"sortBy\":0,\"index\":0}," +
        //        "\"filterOptionsId\":\"781a3dfc-708b-42dc-8d74-ea1a8238749a\",\"previousFilterOptionsId\":\"\"," +
        //        "\"searchResultId\":\""+searchGuid+"\",\"previousSearchResultId\":\"\",\"sequenceNumber\":0,\"divisionKey\":\"\",\"warehousesForFilter\":[]," +
        //        "\"itemStatus\":[\"Current\",\"New\"],\"itemShopBy\":[12]},\"customerDetails\":{" +
        //        "\"customerNumber\":\""+Customer+"\",\"shipTo\":\"\",\"allShipTo\":true,\"environment\":\"AFI\"," +
        //        "\"warehouse\":[\""+Warehouse+"\"],\"checkWarehouseOverrides\":true,\"noShowPricing\":false,\"securityAccesses\":" +
        //        "{\"customerEdiAuthorization\":true,\"customerServiceAuthorization\":false,\"marketingSpecialistAuthorization\":false,\"homeStoreAuthorization\":false,\"aTPAuthorization\":true," +
        //        "\"mSEdiAuthorization\":false,\"hasPricingAuthorization\":true,\"isITAdmin\":false,\"wishListAuthorization\":false,\"isMasterUser\":false,\"relevanceSortPreview\":true}}}";

        //    ResultJson data = GetRequestDirect("ashley-direct-catalog-experience/Catalog/product-search", jsonData, "POST");

        //    Categorieslist [] catList = null;

        //    if (data.Status == HttpStatusCode.OK)
        //    {
        //        catList = JsonConvert.DeserializeObject<RootCategorieslist>(data.Result).categoriesList;

        //    }
        //    else
        //    {
        //        if (data.errors != null)
        //        {
        //            throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors) + " GetCategoriesDirect");
        //        }
        //        else
        //        {
        //            throw new Exception("HttpStatus:" + (int)data.Status + " " + data.title + " GetCategoriesDirect" );
        //        }
        //    }

        //    return catList;
        //}

        public async Task<ProductAPIWithJson> GetProductBySkuApi(string sku)
        {
            ProductAPIWithJson resultProductAPI = new ProductAPIWithJson();
            using (var client = new HttpClient())
            {

                client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                client.DefaultRequestHeaders.Add("Client_Id", ClientId);
                client.DefaultRequestHeaders.Add("Accept-Language", "en");
                client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");

                var request = await client.GetAsync(BaseUrl + "productinformation/Products/" + sku + "?Warehouse="+Warehouse+"&Customer=" + Customer// + "&StartUtcLastModifiedDateTime=2010-08-24T14%3A15%3A22Z&EndUtcLastModifiedDateTime=2010-08-24T14%3A15%3A22Z"
                );

                var responseText = await request.Content.ReadAsStringAsync();


                resultProductAPI.Json = responseText;
                resultProductAPI.Product  = JsonConvert.DeserializeObject<ProductAPI>(responseText);

                return resultProductAPI;
            }
        }

         


        /// <summary>
        /// 
        /// </summary>
        /// <param name="id">sku</param>
        /// <returns></returns>
        public async Task<string> GetPackageBySkuJson(string id)
        {
            //productinformation/Packages?PackageIds=string&ExpressShip=true&SupplierDirectShipOnly=true
            //&Series=string&Status=string&Warehouse=string&Environment=string&Customer=string&ShipTo=string
            //&FilterByParty=string&Page=0&Limit=0
            //&StartUtcLastModifiedDateTime=2019-08-24T14%3A15%3A22Z&EndUtcLastModifiedDateTime=2019-08-24T14%3A15%3A22Z'  

            using (var client = new HttpClient())
            {

                client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                client.DefaultRequestHeaders.Add("Client_Id", ClientId);
                client.DefaultRequestHeaders.Add("Accept-Language", "en");
                client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");

                var request = await client.GetAsync(BaseUrl + "productinformation/Packages/"+id+"?Customer=" + Customer + "&Warehouse=" + Warehouse +
                    //"SeriesIds=string&Status=string" +
                    //"&Warehouse=string&Environment=string" +
                    //"&Customer=string" +
                    "&ShipTo=" + HttpUtility.UrlEncode(ashleyShipToAddress) 
                    //"&FilterByParty=string" +
                    //+"&StartUtcLastModifiedDateTime=2019-08-24T14%3A15%3A22Z" +
                    //"&EndUtcLastModifiedDateTime=2019-08-24T14%3A15%3A22Z"
                    );

                var responseText = await request.Content.ReadAsStringAsync();

                

                return responseText;
            }
        }
        public async Task<ExtPriceProductAPI> GetPackagePriceBySkuJson(string id)
        {
            ExtPriceProductAPI resultList = null;
            string responseText = null;
            using (var client = new HttpClient())
            {

                client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                client.DefaultRequestHeaders.Add("Client_Id", ClientId);
                client.DefaultRequestHeaders.Add("Accept-Language", "en");
                client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");

                var request = await client.GetAsync(BaseUrl + "productinformation/PackagePrices/" + id + "?Customer=" + Customer + "&Warehouse=" + Warehouse
                    //"SeriesIds=string&Status=string" +
                    //"&Warehouse=string&Environment=string" +
                    //"&Customer=string" +
                    + "&ShipTo=" + HttpUtility.UrlEncode(ashleyShipToAddress)
                    //"&FilterByParty=string" +
                    //+"&StartUtcLastModifiedDateTime=2019-08-24T14%3A15%3A22Z" +
                    //"&EndUtcLastModifiedDateTime=2019-08-24T14%3A15%3A22Z"
                    );
                try
                {
                  responseText = await request.Content.ReadAsStringAsync();


                
               
                    resultList = JsonConvert.DeserializeObject<ExtPriceProductAPI>(responseText);

                }catch(Exception ex)
                {
                    throw new Exception(ex.ToString()+"DATA:"+id+"\r\nJsonResponse:"+responseText+"\r\n");
                }

                return resultList;
            }
        }

        public PackageList GetPackages(int page, int limit,DateTime? lastImport)
        {
            using (var client = new HttpClient())
            {

                client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                client.DefaultRequestHeaders.Add("Client_Id", ClientId);
                client.DefaultRequestHeaders.Add("Accept-Language", "en");
                client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");

                string lastImportMod ="";
                if(lastImport!=null)
                {
                    lastImportMod = "&StartUtcLastModifiedDateTime=" + lastImport.Value.ToString("yyyy-MM-ddTHH:mm:ssZ");
                }

                var request = client.GetAsync(BaseUrl + "productinformation/Packages?Customer=" + Customer +"&Warehouse="+Warehouse+
                    //"SeriesIds=string&Status=string" +
                    //"&Warehouse=string&Environment=string" +
                    //"&Customer=string" +
                    //"&FilterByParty=string" +
                    "&ShipTo=" + HttpUtility.UrlEncode(ashleyShipToAddress) +
                    "&Page=" + page +
                    "&Limit=" + limit
                    + lastImportMod  
                    //"&EndUtcLastModifiedDateTime=2019-08-24T14%3A15%3A22Z"
                    ).Result;

                var responseText = request.Content.ReadAsStringAsync().Result;

              var  resultPackageList = JsonConvert.DeserializeObject<PackageList>(responseText);

                return resultPackageList;
            }
        }

        public async Task<PackageList> GetPackagesAsync(int page, int limit,DateTime? lastImport)
        {
            //productinformation/Packages?PackageIds=string&ExpressShip=true&SupplierDirectShipOnly=true
            //&Series=string&Status=string&Warehouse=string&Environment=string&Customer=string&ShipTo=string
            //&FilterByParty=string&Page=0&Limit=0
            //&StartUtcLastModifiedDateTime=2019-08-24T14%3A15%3A22Z&EndUtcLastModifiedDateTime=2019-08-24T14%3A15%3A22Z'  
             
            using (var client = new HttpClient())
            {

                client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                client.DefaultRequestHeaders.Add("Client_Id", ClientId);
                client.DefaultRequestHeaders.Add("Accept-Language", "en");
                client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");

                string lastImportMod ="";
                if(lastImport!=null)
                {
                    lastImportMod = "&StartUtcLastModifiedDateTime=" + lastImport.Value.ToString("yyyy-MM-ddTHH:mm:ssZ");
                }
                string url = BaseUrl + "productinformation/Packages?Customer=" + Customer + "&Warehouse=" + Warehouse +
                    //"SeriesIds=string&Status=string" +
                    //"&Warehouse=string&Environment=string" +
                    //"&Customer=string" +
                    //"&FilterByParty=string" +
                    "&ShipTo=" + HttpUtility.UrlEncode(ashleyShipToAddress) +
                    "&Page=" + page +
                    "&Limit=" + limit
                    + lastImportMod;
                    //"&EndUtcLastModifiedDateTime=2019-08-24T14%3A15%3A22Z"

                string responseText = string.Empty;
                try { 
                    var request = await client.GetAsync(url);

                    responseText = await request.Content.ReadAsStringAsync();
                    var  resultPackageList = JsonConvert.DeserializeObject<PackageList>(responseText);
                     return resultPackageList;
                
                }catch(Exception ex)
                {
                    throw new Exception(ex.ToString()+"DATA:"+url+"\r\nJsonResponse:"+responseText+"\r\n");
                }

               //  return new PackageList();
               
            }
        }

        public async Task<ReturnExtPriceProductAPI> GetPriceBySkuApiJson(string skus)
        {

            using (var client = new HttpClient())
            {
                 ReturnExtPriceProductAPI resultList = null;
                string responseText = null;
                try
                {
                client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                client.DefaultRequestHeaders.Add("Client_Id", ClientId);
                client.DefaultRequestHeaders.Add("Accept-Language", "en");
                client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");

                string url = "skus=" + skus + "&Warehouse=" + Warehouse + "&Customer=" + Customer ;
                var request = await client.GetAsync(BaseUrl + "productinformation/Prices?"+url);
                responseText = await request.Content.ReadAsStringAsync();
               
                resultList = JsonConvert.DeserializeObject<ReturnExtPriceProductAPI>(responseText);

                }catch(Exception ex)
                {
                       throw new Exception(ex.ToString()+" DATA:"+skus+"\r\n"+responseText);
                }

                return resultList;
            }
        }


        public async Task<string> GetProductAllApiJson(int page = 0, int limit = 100,DateTime? startFrom=null)
        {

            using (var client = new HttpClient())
            {

                client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                client.DefaultRequestHeaders.Add("Client_Id", ClientId);
                client.DefaultRequestHeaders.Add("Accept-Language", "en");
                client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");

                string sStartFrom = "";
                if (startFrom != null)
                {
                  sStartFrom="&StartUtcLastModifiedDateTime=" + startFrom.Value.ToString("yyyy-MM-ddTHH:mm:ssZ");
                }

                var request = await client.GetAsync(BaseUrl + "productinformation/Products?Warehouse="+Warehouse+"&Customer=" + Customer+// + "&StartUtcLastModifiedDateTime=2010-08-24T14%3A15%3A22Z&EndUtcLastModifiedDateTime=2010-08-24T14%3A15%3A22Z"
                    "&Page=" + page +
                    "&Limit=" + limit
                    + sStartFrom
                    //+"&StartUtcLastModifiedDateTime=2019-08-24T14%3A15%3A22Z" +
                    //"&EndUtcLastModifiedDateTime=2019-08-24T14%3A15%3A22Z"
                    );
                var responseText = await request.Content.ReadAsStringAsync();

                return responseText;
            }
        }

       
        public void Dispose()
        {
            
        }
    }
}
