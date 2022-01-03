using BigCommerceAPI.Data;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;

namespace BigCommerceAPI
{
    public class CustomJsonConverter : JsonConverter
    {
        private readonly Type[] _types;

        public CustomJsonConverter(params Type[] types)
        {
            _types = types;
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            JToken t = JToken.FromObject(value);

            if (t.Type != JTokenType.Object)
            {
                t.WriteTo(writer);
            }
            else
            {
                JObject o = (JObject)t;
                IList<string> propertyNames = o.Properties().Select(p => p.Name).ToList();

                o.AddFirst(new JProperty("Keys", new JArray(propertyNames)));

                o.WriteTo(writer);
            }
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            throw new NotImplementedException("Unnecessary because CanRead is false. The type will skip the converter.");
        }

        public override bool CanRead
        {
            get { return false; }
        }

        public override bool CanConvert(Type objectType)
        {
            return _types.Any(t => t == objectType);
        }
    }



    public class ResultJson
    {
      public string Result="";
      public string Error="";
      public HttpStatusCode Status;
    }

    public class BcApi
    {
        ///
            
           
            private string ClientId = "";
            private string StoreId = "";
            private string AccessToken = "";
        
        private string baseUrl ="";

        public BcApi(string clientId, string storeId, string accessToken)
        {
            //https://api.bigcommerce.com/stores/{{STORE_HASH}}/v3/catalog/products

            // https://api.bigcommerce.com/stores/v6qnks6i43/v3}
            baseUrl = "https://api.bigcommerce.com/stores/" + storeId + "/";
            ClientId = clientId;
            StoreId = storeId;
            AccessToken = accessToken;
        }

        private ResultJson GetRequest(string url,string jsonData,string method="GET")
        {

            ResultJson result = new ResultJson();
            try
            {
                WebRequest req = WebRequest.Create(baseUrl + url);
                req.Credentials = new NetworkCredential(ClientId, AccessToken);
                req.Method = method;
                req.Headers["Accept"] = "application/json";
                req.Headers["X-Auth-Token"] = AccessToken;
                req.Headers["Language"] = "en-US";
                req.ContentType = "application/json";

                req.Headers.Add(HttpRequestHeader.AcceptEncoding, "gzip, deflate");

                using (var streamWriter = new StreamWriter(req.GetRequestStream()))
                {
                    streamWriter.Write(jsonData);
                }

                using (var resp = (HttpWebResponse) req.GetResponse())
                {
                    using (var str = resp.GetResponseStream())
                    using (var gsr = new GZipStream(str, CompressionMode.Decompress))
                    using (var sr = new StreamReader(gsr))

                    {
                        string responseText = sr.ReadToEnd();
                        result.Result = responseText;


                    }
                    result.Status = resp.StatusCode;
                   
                }
            }catch(Exception ex)
            {
                result.Error = ex.Message;
            }

            return result;
        }

        public ProductResponse CreateProduct(string jsonData)
        {
                 ProductResponse prod = null;

                ResultJson data = GetRequest("v3/catalog/products", jsonData, "POST");
                if (data.Status == HttpStatusCode.OK)
                {
                    prod = JsonConvert.DeserializeObject<ProductResponse>(data.Result);

                }else
                {
                   throw new Exception("HttpStatus:" + (int)data.Status + " " + data.Error);
                }
                 
                return prod;
        }




        public ProductResponse GetProducts(int page = 0, int limit = 100)
            {
                WebRequest req = WebRequest.Create(baseUrl + "v3/catalog/products"

               /* + "&Skus&Series" +
             "&Type=kit" +
             "&Status=current" +
             "&ExpressShip=false" +
             "&Exclusive=false" +
             "&Commodity=false" +
             "&StartUtcLastModifiedDateTime=2017-03-22T09:40:15Z" +
             "&EndUtcLastModifiedDateTime=2018-03-22T09:40:15Z" +
             "&Warehouse=5" +
             "&Environment" +
             "&ShipTo=480" + 
                 "&Page=" + page +
                 "&Limit=" + limit
           */
               );

            req.Credentials = new NetworkCredential(ClientId, AccessToken);
            req.Method = "GET";
                req.Headers["Accept"] = "application/json";
                req.Headers["X-Auth-Token"] = AccessToken;
                req.Headers["Language"] = "en-US";
                req.ContentType = "application/json";

                req.Headers.Add(HttpRequestHeader.AcceptEncoding, "gzip, deflate");

                try
                {

                    ProductResponse elist = null;

                    using (var resp = req.GetResponse())
                    {
                        using (var str = resp.GetResponseStream())
                        using (var gsr = new GZipStream(str, CompressionMode.Decompress))
                        using (var sr = new StreamReader(gsr))

                        {
                            string responseText = sr.ReadToEnd();



                            elist = JsonConvert.DeserializeObject<ProductResponse>(responseText);

                           

                        }
                    }



                    return elist;


                }
                catch (Exception ex)
                {
                    throw ex;
                }

            }

        


        //public ApiResponse<InlineResponse2001> GetProductsWithHttpInfo(int? id = null, List<int?> idin = null, List<int?> idnotIn = null, List<int?> idmin = null, List<int?> idmax = null, List<int?> idgreater = null, List<int?> idless = null, string name = null, string sku = null, string upc = null, decimal? price = null, decimal? weight = null, string condition = null, int? brandId = null, DateTime? dateModified = null, DateTime? dateLastImported = null, bool? isVisible = null, int? isFeatured = null, int? isFreeShipping = null, int? inventoryLevel = null, int? inventoryLow = null, int? outOfStock = null, int? totalSold = null, string type = null, int? categories = null, string keyword = null, string keywordContext = null, int? status = null, string include = null, string includeFields = null, string excludeFields = null, string availability = null, int? priceListId = null, int? page = null, int? limit = null, string direction = null, string sort = null)
        //{

        //    var localVarPath = "/catalog/products";
        //    var localVarPathParams = new Dictionary<String, String>();
        //    var localVarQueryParams = new List<KeyValuePair<String, String>>();
        //    var localVarHeaderParams = new Dictionary<String, String>(this.Configuration.DefaultHeader);
        //    var localVarFormParams = new Dictionary<String, String>();
        //    var localVarFileParams = new Dictionary<String, FileParameter>();
        //    Object localVarPostBody = null;

        //    // to determine the Content-Type header
        //    String[] localVarHttpContentTypes = new String[] {
        //    };
        //    String localVarHttpContentType = this.Configuration.ApiClient.SelectHeaderContentType(localVarHttpContentTypes);

        //    // to determine the Accept header
        //    String[] localVarHttpHeaderAccepts = new String[] {
        //        "application/json"
        //    };
        //    String localVarHttpHeaderAccept = this.Configuration.ApiClient.SelectHeaderAccept(localVarHttpHeaderAccepts);
        //    if (localVarHttpHeaderAccept != null)
        //        localVarHeaderParams.Add("Accept", localVarHttpHeaderAccept);

        //    if (id != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "id", id)); // query parameter
        //    if (idin != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("csv", "id:in", idin)); // query parameter
        //    if (idnotIn != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("csv", "id:not_in", idnotIn)); // query parameter
        //    if (idmin != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("csv", "id:min", idmin)); // query parameter
        //    if (idmax != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("csv", "id:max", idmax)); // query parameter
        //    if (idgreater != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("csv", "id:greater", idgreater)); // query parameter
        //    if (idless != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("csv", "id:less", idless)); // query parameter
        //    if (name != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "name", name)); // query parameter
        //    if (sku != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "sku", sku)); // query parameter
        //    if (upc != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "upc", upc)); // query parameter
        //    if (price != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "price", price)); // query parameter
        //    if (weight != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "weight", weight)); // query parameter
        //    if (condition != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "condition", condition)); // query parameter
        //    if (brandId != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "brand_id", brandId)); // query parameter
        //    if (dateModified != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "date_modified", dateModified)); // query parameter
        //    if (dateLastImported != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "date_last_imported", dateLastImported)); // query parameter
        //    if (isVisible != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "is_visible", isVisible)); // query parameter
        //    if (isFeatured != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "is_featured", isFeatured)); // query parameter
        //    if (isFreeShipping != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "is_free_shipping", isFreeShipping)); // query parameter
        //    if (inventoryLevel != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "inventory_level", inventoryLevel)); // query parameter
        //    if (inventoryLow != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "inventory_low", inventoryLow)); // query parameter
        //    if (outOfStock != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "out_of_stock", outOfStock)); // query parameter
        //    if (totalSold != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "total_sold", totalSold)); // query parameter
        //    if (type != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "type", type)); // query parameter
        //    if (categories != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "categories", categories)); // query parameter
        //    if (keyword != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "keyword", keyword)); // query parameter
        //    if (keywordContext != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "keyword_context", keywordContext)); // query parameter
        //    if (status != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "status", status)); // query parameter
        //    if (include != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "include", include)); // query parameter
        //    if (includeFields != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "include_fields", includeFields)); // query parameter
        //    if (excludeFields != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "exclude_fields", excludeFields)); // query parameter
        //    if (availability != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "availability", availability)); // query parameter
        //    if (priceListId != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "price_list_id", priceListId)); // query parameter
        //    if (page != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "page", page)); // query parameter
        //    if (limit != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "limit", limit)); // query parameter
        //    if (direction != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "direction", direction)); // query parameter
        //    if (sort != null) localVarQueryParams.AddRange(this.Configuration.ApiClient.ParameterToKeyValuePairs("", "sort", sort)); // query parameter
        //    // authentication (X-Auth-Token) required
        //    if (!String.IsNullOrEmpty(this.Configuration.GetApiKeyWithPrefix("X-Auth-Token")))
        //    {
        //        localVarHeaderParams["X-Auth-Token"] = this.Configuration.GetApiKeyWithPrefix("X-Auth-Token");
        //    }

        //    // make the HTTP request
        //    IRestResponse localVarResponse = (IRestResponse)this.Configuration.ApiClient.CallApi(localVarPath,
        //        Method.GET, localVarQueryParams, localVarPostBody, localVarHeaderParams, localVarFormParams, localVarFileParams,
        //        localVarPathParams, localVarHttpContentType);

        //    int localVarStatusCode = (int)localVarResponse.StatusCode;

        //    if (ExceptionFactory != null)
        //    {
        //        Exception exception = ExceptionFactory("GetProducts", localVarResponse);
        //        if (exception != null) throw exception;
        //    }

        //    return new ApiResponse<InlineResponse2001>(localVarStatusCode,
        //        localVarResponse.Headers.ToDictionary(x => x.Name, x => string.Join(",", x.Value)),
        //        (InlineResponse2001)this.Configuration.ApiClient.Deserialize(localVarResponse, typeof(InlineResponse2001)));
        //}


    }
}
