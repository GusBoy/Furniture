using BigCommerceAPI.Data;
using BigCommerceAPI.Data.Script;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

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

    /// <summary>Failed BigCommerce API call; keeps the HTTP status so callers can tell 403 (scope) from other errors.</summary>
    public class BcApiException : Exception
    {
        public HttpStatusCode Status { get; private set; }

        public BcApiException(HttpStatusCode status, string message) : base(message)
        {
            Status = status;
        }
    }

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

        public int xRateLimitRequestsLeft { get; set; }
        public int xRateLimitTimeResetMs { get; set; }

        public int xRateLimitRequestsQuota { get; set; }

        public int xRateLimitTimeWindowMs { get; set; }
    }

    public class BcApi : IStorefrontTokenApi, IScriptApi
    {
        public const string BASE_URL = "https://api.bigcommerce.com/stores/";

        private static string apiBaseUrl = BASE_URL;

        /// <summary>
        /// For checks only: points every BcApi created afterwards at a local stub of the BigCommerce API.
        /// Only loopback addresses are accepted, so an access token can never be sent to another host this way;
        /// null or empty restores the real API.
        /// </summary>
        public static string ApiBaseUrl
        {
            get { return apiBaseUrl; }
            set
            {
                if (string.IsNullOrWhiteSpace(value)) { apiBaseUrl = BASE_URL; return; }
                Uri uri;
                if (!Uri.TryCreate(value, UriKind.Absolute, out uri) || !uri.IsLoopback)
                {
                    throw new ArgumentException("Only a loopback address can replace the BigCommerce API address.", nameof(value));
                }
                apiBaseUrl = value.EndsWith("/") ? value : value + "/";
            }
        }
        public string ClientId { get; set; } = "";

        private string storeId;
        public string StoreId { get { return storeId; } set { 
                storeId= value;
             baseUrl = ApiBaseUrl + value + "/";
            } }
        public string AccessToken { get; set; } = "";

        private string baseUrl = "";
        private int pauseTime = 0;
        private Action pauseMessage;
        public ResultJson LastJsonRequest { get; set; }

        public const int LimitCategoryProduct = 9;

        /// <summary>How many times one request waits out a 429 before the failure is returned to the caller (it used to wait for ever).</summary>
        public const int MaxRateLimitWaits = 30;

        /// <summary>Longest single wait after a 429, whatever the platform's reset header says.</summary>
        public const int MaxRateLimitWaitMs = 60000;

        public BcApi()
        {

        }

         private void Init(string clientId, string storeId, string accessToken, int pauseTime, Action pauseMessage = null)
        {

            // https://api.bigcommerce.com/stores/v6qnks6i43/v3}
            baseUrl = ApiBaseUrl + storeId + "/";
            ClientId = clientId;
            StoreId = storeId;
            AccessToken = accessToken;
            this.pauseTime = pauseTime;
            this.pauseMessage = pauseMessage;
        }

        public BcApi(string clientId, string storeId, string accessToken, int pauseTime, Action pauseMessage = null)
        {
            Init(clientId, storeId, accessToken, pauseTime, pauseMessage);
        }

        public  BCVerifiedSignedRequest VerifySignedRequest(string signedRequest, string secret)
    {
        string[] parts = signedRequest.Split('.');
        string encodedData = parts[0];
        string encodedSignature = parts[1];

        // decode the data
        string signature = Encoding.UTF8.GetString(Convert.FromBase64String(encodedSignature));
        string jsonStr = Encoding.UTF8.GetString(Convert.FromBase64String(encodedData));

        // confirm the signature
        string expectedSignature;
        using (var hmacsha256 = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
        {
            expectedSignature = ByteToString(hmacsha256.ComputeHash(Encoding.UTF8.GetBytes(jsonStr)));
        }
        if (!SlowEquals(Encoding.UTF8.GetBytes(expectedSignature), Encoding.UTF8.GetBytes(signature)))
        {
            throw new Exception("Bad signed request from BigCommerce!");
        }        

        return JsonConvert.DeserializeObject<BCVerifiedSignedRequest>(jsonStr);
    }

    // from: https://bryanavery.co.uk/cryptography-net-avoiding-timing-attack/
    private  bool SlowEquals(byte[] a, byte[] b)
    {
        uint diff = (uint)a.Length ^ (uint)b.Length;
        for (int i = 0; i < a.Length && i < b.Length; i++)
            diff |= (uint)(a[i] ^ b[i]);
        return diff == 0;
    }

    // from: https://stackoverflow.com/a/12804391/7414734
    private string ByteToString(byte[] buff)
    {
        string sbinary = "";
        for (int i = 0; i < buff.Length; i++)
            sbinary += buff[i].ToString("X2"); /* hex format */
        return sbinary.ToLower();
    }


        public async Task<BCOauthResponse> GetAccessTokenOAuth2(string AppId,string AppSecret,string RedirectUri, string code,string scope, string context)
        {
                 HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "https://login.bigcommerce.com/oauth2/token");
                Dictionary<string, string> body = new Dictionary<string, string>()
                {
                {"client_id", AppId},
                {"client_secret", AppSecret },
                {"redirect_uri", RedirectUri},
                {"grant_type", "authorization_code"},
                {"code", code},
                {"scope", scope},
                {"context",context}
                };
                request.Content = new FormUrlEncodedContent(body);


            using (HttpClient client = new HttpClient())
            {
                HttpResponseMessage response = await client.SendAsync(request);
                string content = await response.Content.ReadAsStringAsync();

                BCOauthResponse oauthResponse = JsonConvert.DeserializeObject<BCOauthResponse>(content);

                AccessToken = oauthResponse.access_token;

                StoreId = oauthResponse.context;

                ClientId = AppId;

                return oauthResponse;

            }

                
        }

         public async Task<long> GetSizeOfImage(string imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl)) return 0;
           
            if (!imageUrl.StartsWith("https:"))
            {
                imageUrl = "https:" + imageUrl;
            }

            System.Net.Http.HttpClient request = new System.Net.Http.HttpClient();
           
        try
        {
 
            var response = await request.GetAsync(imageUrl, System.Net.Http.HttpCompletionOption.ResponseHeadersRead);
      
            // Check the response status
            if (response.StatusCode == HttpStatusCode.OK)
            {
                  
                    // The image exists, you can access the response headers
                var contentLength = response.Content.Headers.ContentLength;// response.Headers["ContentLength"];
                //string contentType = response.ContentType;

              
                    return contentLength.Value / 1024;
            }
            else
            {
                // The image does not exist or there was an error
               throw new Exception("Image not found or error occurred. "+imageUrl);
            }

           // response.Close();
      
        }
        catch (Exception ex)
        {
           throw new Exception("Image not found or error occurred."+imageUrl+"\r\n" +ex.ToString());
  
        }

            
        }

        private string Serialize(object obj)
        {
            Newtonsoft.Json.JsonSerializer serializer = new JsonSerializer();
            serializer.Converters.Add(new BigCommerceAPI.Data.CustomDateTimeConverter());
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
        public  bool CheckImageRequest(string url)
        {
           // return true;
            try
            {


                return GetSizeOfImage(url).Result != 0;

            }
            catch
            {
                return false;
            }
        }
        private ResultJson GetRequest(string url, string jsonData, string method = "GET")
        {
             int rateLimitWaits = 0;
           tooManyRequest:
             string dataApi="";
            ResultJson result = new ResultJson();
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(baseUrl + url);
                req.Credentials = new NetworkCredential(ClientId, AccessToken);
                req.Method = method;
                req.Accept = "application/json";
                req.ContentType = "application/json";
                req.Headers["X-Auth-Token"] = AccessToken;
                req.Headers["Language"] = "en-US";
                

                req.Headers.Add(HttpRequestHeader.AcceptEncoding, "gzip, deflate");

                if (jsonData != null)
                {
                    using (var streamWriter = new StreamWriter(req.GetRequestStream()))
                    {
                        streamWriter.Write(jsonData);
                    }
                }

                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    try
                    {
                        result.xRateLimitRequestsLeft = Int32.Parse(resp.Headers["x-rate-limit-requests-left"]);
                        result.xRateLimitTimeResetMs = Int32.Parse(resp.Headers["x-rate-limit-time-reset-ms"]);
                        result.xRateLimitRequestsQuota = Int32.Parse(resp.Headers["x-rate-limit-requests-quota"]);
                        result.xRateLimitTimeWindowMs = Int32.Parse(resp.Headers["x-rate-limit-time-window-ms"]);
                    }
                    catch { }


                    using (var str = resp.GetResponseStream())
                    using (var gsr = new GZipStream(str, CompressionMode.Decompress))
                    using (var sr = new StreamReader(gsr))
                    {
                        string responseText = sr.ReadToEnd();
                        result.Result = responseText;


                    }
                    result.Status = resp.StatusCode;

                }
            }
            catch (WebException e)
            {
                
                try
                {
                    if(e.Response==null)
                    {
                             throw new Exception("WebException:" + e.ToString() + "\r\n");
                    }
                    using (WebResponse response = e.Response)
                    {
                        dataApi = response.Headers["x-rate-limit-requests-left"] + "/" +
                    response.Headers["x-rate-limit-time-reset-ms"] + "/" +
                    response.Headers["x-rate-limit-requests-quota"] + "/" +
                    response.Headers["x-rate-limit-time-window-ms"];


                        HttpWebResponse resp = (HttpWebResponse)response;
                        using (var str = resp.GetResponseStream())
                        using (var gsr = new GZipStream(str, CompressionMode.Decompress))
                        using (var sr = new StreamReader(gsr))

                        {
                            string responseText = sr.ReadToEnd();

                            result = JsonConvert.DeserializeObject<ResultJson>(responseText);
                            if (result != null)
                            {
                                result.Status = resp.StatusCode;
                            }else
                            {
                                result = new ResultJson() { Status = resp.StatusCode, title = e.Message };
                            }

                            if( ((int)result.Status)==429 && rateLimitWaits < MaxRateLimitWaits)
                            {
                                rateLimitWaits++;
                                if (this.pauseMessage != null)
                                {
                                    this.pauseMessage.Invoke();
                                }

                                // wait as long as the platform says its window needs (capped), at least the configured pause
                                int resetMs;
                                var waitMs = pauseTime;
                                if (int.TryParse(response.Headers["x-rate-limit-time-reset-ms"], out resetMs) && resetMs > waitMs)
                                {
                                    waitMs = Math.Min(resetMs, MaxRateLimitWaitMs);
                                }
                                System.Threading.Thread.Sleep(waitMs);
                                goto tooManyRequest;
                            }

                        }

                    }
                }catch(Exception exx)
                {
                    throw new Exception("WebException:" + e.ToString() + "\r\n" + exx.ToString()+"\r\n"+ dataApi);
                }
            }
            catch (Exception ex)
            {

                result.errors = new Dictionary<string, string>();
                result.errors.Add("exception", ex.Message+" "+dataApi );
            }
            
            LastJsonRequest = result;
            if (result == null)
            {
                result = new ResultJson();
            }

            return result;
        }
        public ProductImageFile ProductImageUpdate(ProductImageFile imfile)
        {
            ProductImageResponse prod = null;

            string jsonData = Serialize(imfile);

            ResultJson data = GetRequest("v3/catalog/products/" + imfile.product_id+ "/images/"+imfile.id, jsonData, "PUT");
            if (data.Status == HttpStatusCode.OK)
            {
                prod = JsonConvert.DeserializeObject<ProductImageResponse>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return prod?.data;
        }
         public bool ProductImageDelete(Image imfile)
        {
          
            string jsonData = Serialize(imfile);

            ResultJson data = GetRequest("v3/catalog/products/" + imfile.product_id + "/images/" + imfile.id, jsonData, "DELETE");
            if (data.Status == HttpStatusCode.NoContent)
            {
                return true;

            }
            else
            {
                ExceptionThrow(data);
            }
            return false;

        }
        public bool ProductImageDelete(ProductImageFile imfile)
        {
          
            string jsonData = Serialize(imfile);

            ResultJson data = GetRequest("v3/catalog/products/" + imfile.product_id + "/images/" + imfile.id, jsonData, "DELETE");
            if (data.Status == HttpStatusCode.NoContent)
            {
                return true;

            }
            else
            {
                ExceptionThrow(data);
            }
            return false;

        }

       


        public ProductReturn ProductUpdate(Product product)
        {
            ProductResponse prod = null;

            string jsonData = Serialize(product);

            ResultJson data = GetRequest("v3/catalog/products/"+ product.id, jsonData, "PUT");
            if (data.Status == HttpStatusCode.OK)
            {
                prod = JsonConvert.DeserializeObject<ProductResponse>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return prod?.data;
        }


        public ProductReturn ProductSkuUpdate(int productId)
        {
            ProductResponse prod = null;

            var payload = new
            {
                sku = "SKU" + productId + "OD" // Set the new SKU for the product
            };

            var jsonPayload = JsonConvert.SerializeObject(payload);
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");


            ResultJson data = GetRequest("v3/catalog/products/" + productId, jsonPayload, "PUT");
            if (data.Status == HttpStatusCode.OK)
            {
                prod = JsonConvert.DeserializeObject<ProductResponse>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return prod?.data;
        }

        public ProductResponse ProductCreate(Product product)
        {
            ProductResponse prod = null;

            string jsonData = Serialize(product);

            ResultJson data = GetRequest("v3/catalog/products", jsonData, "POST");
            if (data.Status == HttpStatusCode.OK)
            {
                prod = JsonConvert.DeserializeObject<ProductResponse>(data.Result);

            }
            else
            {

                ExceptionThrow(data);
            }

            return prod;
        }

         public string CarrierCreate(string carrier_id)
        {
           // ProductResponse prod = null;

           // string jsonData = Serialize(carrier);

           string jsonData = "{  \"carrier_id\" : \"carrier_"+carrier_id+"\",  \"connection\" : {}}";

            ResultJson data = GetRequest("v2/shipping/carrier/connection", jsonData, "POST");
            if (data.Status == HttpStatusCode.NoContent)
            {
                 
                return data.Result;

            }
            else
            {

                ExceptionThrow(data);
            }
            return "";
            //return prod;
        }
        public string CarrierDelete (string carrier_id)
        {
           // ProductResponse prod = null;

           // string jsonData = Serialize(carrier);

           string jsonData = "{  \"carrier_id\" : \"carrier_"+carrier_id+"\",  \"connection\" : {}}";

            ResultJson data = GetRequest("v2/shipping/carrier/connection", jsonData, "DELETE");
            if (data.Status == HttpStatusCode.NoContent)
            {
                 
                return data.Result;

            }
            else
            {

                ExceptionThrow(data);
            }
            return "";
            //return prod;
        }

        public video VideoCreate(video video)
        {
            video prod = null;

            string jsonData = Serialize(video);

            ResultJson data = GetRequest("v3/catalog/products/"+video.product_id+"/videos", jsonData, "POST");
            if (data.Status == HttpStatusCode.OK)
            {
                var resp = JsonConvert.DeserializeObject<VideoResponse>(data.Result);
                prod = resp.data;
            }
            else
            {
                ExceptionThrow(data);
            }

            return prod;
        }


        public ProductResponse ProductCreate(string jsonData)
        {
            ProductResponse prod = null;

            ResultJson data = GetRequest("v3/catalog/products", jsonData, "POST");
            if (data.Status == HttpStatusCode.OK)
            {
                prod = JsonConvert.DeserializeObject<ProductResponse>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return prod;
        }

        /// <summary>
        /// with variants
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public ProductReturn ProductGetById(int id,string include="variants,options,images,videos")
        {
            ProductResponse result = null;

            ResultJson data = GetRequest("v3/catalog/products/" + id + "?include="+include, null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<ProductResponse>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }


            return result?.data;
        }
        public ProductReturn ProductGetByName(string name)
        {
            ProductArrayResponse result = null;

            ResultJson data = GetRequest("v3/catalog/products?include=variants,options,images&name:in=" + name, null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<ProductArrayResponse>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            ProductReturn productReturn = null;
            foreach (var p in result.data)
            {
                if (p.name.ToLower() == name.ToLower())
                {
                    productReturn = p;
                    break;
                }
            }

            return productReturn;
        }
        public ProductReturn ProductGetSku(string sku)
        {
            ProductArrayResponse result = null;

            ResultJson data = GetRequest("v3/catalog/products?include=variants,options,videos,images&sku=" + sku, null, "GET"); //&sku:in

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<ProductArrayResponse>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            ProductReturn productReturn = null;
           foreach (var p in  result.data)
            {
                if(p.sku.ToLower()==sku.Replace("%2F","/").ToLower())
                {
                    productReturn = p;
                    break;
                }
            }

            return productReturn;
        }

        

        public ProductReturnByCategoryResponse ProductGetAllByCategory(int page, int limit,int idcategory)
        {
            ProductReturnByCategoryResponse result = null;//custom_fields

            ResultJson data = GetRequest("v3/catalog/products?include=variants,options,custom_fields,images&categories:in="+idcategory+"&page=" + page + "&limit=" + limit, null, "GET");
          //  ResultJson data = GetRequest("v3/catalog/products?include=variants,options,custom_fields,images&page=" + page + "&limit=" + limit+channels, null, "GET");
            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<ProductReturnByCategoryResponse>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return result;
        }
        /// <summary>
        /// One page (1-based) of the visible products attached directly to a category, with what the filter files need
        /// (options, custom fields, images; no variants).
        /// </summary>
        public ProductReturnByCategoryResponse ProductGetPageByCategory(int page, int limit, int categoryId)
        {
            ResultJson data = GetRequest("v3/catalog/products?include=options,custom_fields,images&is_visible=true&categories:in=" + categoryId + "&page=" + page + "&limit=" + limit, null, "GET");
            if (data.Status != HttpStatusCode.OK)
            {
                ExceptionThrow(data);
            }

            return JsonConvert.DeserializeObject<ProductReturnByCategoryResponse>(data.Result);
        }

        /// <summary>
        /// Ids of the products assigned to at least one sales channel (GET /v3/catalog/products/channel-assignments, every page).
        /// A product with no channel is on no storefront, so no storefront search or listing returns it.
        /// </summary>
        public System.Collections.Generic.HashSet<int> ProductIdsOnAnyChannel()
        {
            var ids = new System.Collections.Generic.HashSet<int>();
            for (var page = 1; ; page++)
            {
                ResultJson data = GetRequest("v3/catalog/products/channel-assignments?limit=250&page=" + page, null, "GET");
                if (data.Status != HttpStatusCode.OK)
                {
                    ExceptionThrow(data);
                }

                var body = Newtonsoft.Json.Linq.JObject.Parse(data.Result);
                var rows = (Newtonsoft.Json.Linq.JArray)body["data"];
                if (rows == null || rows.Count == 0) break;
                foreach (var row in rows) ids.Add((int)row["product_id"]);

                var pagination = body["meta"] == null ? null : body["meta"]["pagination"];
                if (pagination == null || (int)pagination["current_page"] >= (int)pagination["total_pages"]) break;
            }
            return ids;
        }

        public ProductResponse ProductGetAll(int page, int limit)
        {
            ProductResponse result = null;

            ResultJson data = GetRequest("v3/catalog/products?include=variants,options,images&page=" + page + "&limit=" + limit, null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<ProductResponse>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return result;
        }
      

        public void ProductDeleteBySku(string skus)
        {
            ResultJson data = GetRequest("v3/catalog/products?sku:in=" + skus, null, "DELETE");
            if (data.Status == HttpStatusCode.NoContent) //204 No Content
            {

            }
            else
            {
                ExceptionThrow(data);
            }
        }

        public void ProductDelete(string ids)
        {
            ResultJson data = GetRequest("v3/catalog/products?id:in=" + ids, null, "DELETE");
            if (data.Status == HttpStatusCode.NoContent) //204 No Content
            {

            }
            else
            {
                ExceptionThrow(data);
            }
        }
        public void CustomFieldDeleteByProduct(int productid, CustomField custField)
           {
           

            ResultJson data = GetRequest("v3/catalog/products/" + productid + "/custom-fields/"+custField.id, null, "DELETE");

           if (data.Status == HttpStatusCode.NoContent)
            {
             
            }
            else
            {
                ExceptionThrow(data);
            }

        }
        public CustomFieldReturn CustomFieldUpdateByProduct(int productid, CustomField custField)
        {
            CustomFieldReturn result = null;

            string jsonData = Serialize(custField);

            ResultJson data = GetRequest("v3/catalog/products/" + productid + "/custom-fields/"+custField.id, jsonData, "PUT");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<CustomFieldReturn>(data.Result);
            }
            else
            {
                string s = string.Empty;
                if (data.errors != null)
                {
                    s = String.Join(",", data.errors);
                };

                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.title + " " + s);
            }

            return result;
        }
        public CustomFieldReturn CustomFieldCreateByProduct(int productid, CustomField custField)
        {
            CustomFieldReturn result = null;

            string jsonData = Serialize(custField);

            ResultJson data = GetRequest("v3/catalog/products/" + productid + "/custom-fields", jsonData, "POST");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<CustomFieldReturn>(data.Result);
            }
            else
            {
                string s = string.Empty;
                if (data.errors != null)
                {
                    s = String.Join(",", data.errors);
                };

                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.title + " " + s);
            }

            return result;
        }

         public List<CustomField> CustomFieldGetByProduct(int productid)
        {
            CustomFieldResponse result = null;
             
            ResultJson data = GetRequest("v3/catalog/products/" + productid + "/custom-fields", null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<CustomFieldResponse>(data.Result);
            }
            else
            {
                string s = string.Empty;
                if (data.errors != null)
                {
                    s = String.Join(",", data.errors);
                };

                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.title + " " + s);
            }
            if(result!=null)
            {
                return new List<CustomField>(result.data);
            }
             
            return new List<CustomField>();
        }



        public void OptionsDeleteById(int productid, Options options)
        {
            ResultJson data = GetRequest("v3/catalog/products/" + productid + "/options/" + options.id, null, "DELETE");

            if (data.Status == HttpStatusCode.NoContent)
            {
             
            }
            else
            {
                ExceptionThrow(data);
            }

          
        }

        public OptionsResponse OptionsUpdateById(int productid, Options options)
        {
            OptionsResponse result = null;

            string jsonData = Serialize(options);

            ResultJson data = GetRequest("v3/catalog/products/" + productid + "/options/"+ options.id, jsonData, "PUT");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<OptionsResponse>(data.Result);
            }
            else
            {
                ExceptionThrow(data);
            }

            return result;
        }      
        
         public void OptionValuesDeleteProduct(int productid,int options_id,int optionvalueid)
        {
             
            ResultJson data = GetRequest("v3/catalog/products/"+ productid + "/options/"+ options_id + "/values/"+optionvalueid, null, "DELETE");

         
           if (data.Status == HttpStatusCode.NoContent)
            {
             
            }
            else
            {
                ExceptionThrow(data);
            }
 
        }

        public OptionValueReturn OptionValuesUpdateProduct(int productid,int options_id,OptionValue optionvalue)
        {
            OptionValueReturn result = null;
            optionvalue.option_id = options_id;
            string jsonData = Serialize(optionvalue);

            ResultJson data = GetRequest("v3/catalog/products/"+ productid + "/options/"+ options_id + "/values/"+optionvalue.id, jsonData, "PUT");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<OptionValueReturn>(data.Result);
            }
            else
            {
                ExceptionThrow(data);
            }

            return result;
        }

        public OptionValueReturn OptionValuesCreateByProduct(int productid,int options_id,OptionValue optionvalue)
        {
            OptionValueReturn result = null;
            optionvalue.option_id = options_id;

            string jsonData = Serialize(optionvalue);

            ResultJson data = GetRequest("v3/catalog/products/"+ productid + "/options/"+ options_id + "/values", jsonData, "POST");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<OptionValueReturn>(data.Result);
            }
            else
            {
                ExceptionThrow(data);
            }

            return result;
        }

        /// <summary>
        /// not working
        /// </summary>
        /// <param name="productid"></param>
        /// <param name="options"></param>
        /// <returns></returns>
        public ResponseReturnOptionValue OptionValuesGetByProduct(int productid,int optionsid)
        {
            ResponseReturnOptionValue result = null;

            ResultJson data = GetRequest("v3/catalog/products/" + productid + "/options/" + optionsid + "/values", null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<ResponseReturnOptionValue>(data.Result);
            }
            else
            {
                ExceptionThrow(data);
            }

            return result;
        }
     
        public OptionReturn OptionsUpdateByProduct(int productid, Options options)
        {
            OptionReturn result = null;

            string jsonData = Serialize(options);

            ResultJson data = GetRequest("v3/catalog/products/" + productid + "/options/"+options.id, jsonData, "PUT");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<OptionReturn>(data.Result);
            }
            else
            {
                string s = string.Empty;
                if (data.errors != null)
                {
                    s = String.Join(",", data.errors);
                };

                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.title + " " + s);
            }

            return result;
        }

        public OptionReturn OptionsCreateByProduct(int productid,Options options)
        {
            OptionReturn result = null;
            
            string jsonData = Serialize(options);

            ResultJson data = GetRequest("v3/catalog/products/" + productid + "/options", jsonData, "POST");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<OptionReturn>(data.Result);
            }
            else
            {
                string s = string.Empty;
                if (data.errors != null)
                {
                    s = String.Join(",", data.errors);
                };

                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.title+" "+s );
            }

            return result;
        }

        public OptionsResponse OptionsGetByProduct(int productId)
        {
            OptionsResponse result = null;

            ResultJson data = GetRequest("v3/catalog/products/"+ productId + "/options?limit=9999", null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<OptionsResponse>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return result;
        }


        public VariantArrayResponse VariantsGetAll(int productId)
        {
            VariantArrayResponse result = null;

            ResultJson data = GetRequest("v3/catalog/products/"+ productId + "/variants?limit=9999", null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<VariantArrayResponse>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return result;
        }

        public ProductVariant VariantsUpdate(ProductVariant variant)
        {
            VariantResponse result = null;
            string jsonData = Serialize(variant);

            ResultJson data = GetRequest("v3/catalog/products/"+variant.product_id+"/variants/"+variant.id,jsonData, "PUT");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<VariantResponse>(data.Result);
            }
            else
            {
                ExceptionThrow(data);
            }

            return result.data;
        }

        private static void ExceptionThrow(ResultJson data)
        {
            if (data.errors == null)
            {
                throw new BcApiException(data.Status, "HttpStatus:" + (int)data.Status+" "+ data?.title + "\r\n"+ data?.Result );
            }
            else
            {
                throw new BcApiException(data.Status, "HttpStatus:" + (int)data.Status + " " + data?.title + " " + String.Join(",", data.errors));
            }
        }

        public ProductVariant VariantsCreate(ProductVariant variant)
        {
            VariantResponse result = null;
            string jsonData = Serialize(variant);

            ResultJson data = GetRequest("v3/catalog/products/" + variant.product_id + "/variants", jsonData, "POST");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<VariantResponse>(data.Result);
            }
            else
            {
                ExceptionThrow(data);
            }

            return result.data;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="variant"></param>
        /// <returns>error</returns>
        public string VariantsDelete(ProductVariant variant)
        {
           

            ResultJson data = GetRequest("v3/catalog/products/"+ variant.product_id + "/variants/" + variant.id, null, "DELETE");

            if (data.Status == HttpStatusCode.NoContent)
            {
                

            }
            else
            {
                string str = "";
                if( data.errors!=null)
                {
                    str = String.Join(",", data.errors);
                }
        
                if(str.Contains("No variants with id") && str.Contains("found for product id"))
                {
                    return str;
                    //ignore

                }else
                {
                    throw new Exception("HttpStatus:" + (int)data.Status + " " + data.title + str);
                }

                
             
            }
            return null;
            
        }

        public VariantArrayResponse VariantsGet(string sku)
        {
            VariantArrayResponse result = null;

            ResultJson data = GetRequest("v3/catalog/variants?sku=" + sku, null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<VariantArrayResponse>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return result;
        }

        public VariantMetafield VariantsMetafieldCreate(ProductVariant variant,VariantMetafield variantMetafield)
        {
            VariantMetafieldReturn result = null;
            string jsonData = Serialize(variantMetafield);

            jsonData=jsonData.Replace("_namespace", "namespace");

            ResultJson data = GetRequest("v3/catalog/products/" + variant.product_id + "/variants/"+variant.id+"/metafields", jsonData, "POST");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<VariantMetafieldReturn>(data.Result);
            }
            else
            {
                ExceptionThrow(data);
            }

            return result.data;
        }
         public VariantMetafield VariantsMetafieldUpdate(ProductVariant variant,VariantMetafield variantMetafield)
        {
            VariantMetafieldReturn result = null;
            string jsonData = Serialize(variantMetafield);
            jsonData=jsonData.Replace("_namespace", "namespace");
            ResultJson data = GetRequest("v3/catalog/products/" + variant.product_id + "/variants/"+variant.id+"/metafields/"+variantMetafield.id, jsonData, "PUT");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<VariantMetafieldReturn>(data.Result);
            }
            else
            {
                ExceptionThrow(data);
            }

            return result.data;
        }
        public VariantMetafieldResponse VariantsMetafieldsGet(ProductVariant variant)
        {
            VariantMetafieldResponse result = null;

            ResultJson data = GetRequest("v3/catalog/products/" + variant.product_id + "/variants/"+variant.id+"/metafields", null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<VariantMetafieldResponse>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return result;
        }
          public string VariantsMetafieldsDelete(ProductVariant variant,VariantMetafield variantMetafield)
        {
            ResultJson data = GetRequest("v3/catalog/products/"+ variant.product_id + "/variants/" + variant.id+"/metafields/"+variantMetafield.id, null, "DELETE");

            if (data.Status == HttpStatusCode.NoContent)
            {
                

            }
            else
            {
                string str = "";
                if( data.errors!=null)
                {
                    str = String.Join(",", data.errors);
                }
        
                if(str.Contains("No metafield with id") && str.Contains("found for metafield id"))
                {
                    return str;
                    //ignore

                }else
                {
                    throw new Exception("HttpStatus:" + (int)data.Status + " " + data.title + str);
                }

                
             
            }
            return null;
            
        }



        /// <summary>GET /v2/store: domains of the store (domain, secure_url).</summary>
        public StoreInfo StoreGet()
        {
            ResultJson data = GetRequest("v2/store", null, "GET");
            if (data.Status != HttpStatusCode.OK)
            {
                ExceptionThrow(data);
            }

            return JsonConvert.DeserializeObject<StoreInfo>(data.Result);
        }

        /// <summary>
        /// POST /v3/storefront/api-token: read-only token for Storefront GraphQL.
        /// Throws BcApiException with Status 403 when the app has no Storefront API Tokens scope.
        /// </summary>
        public string StorefrontTokenCreate(StorefrontTokenRequest request)
        {
            ResultJson data = GetRequest("v3/storefront/api-token", Serialize(request), "POST");
            if (data.Status != HttpStatusCode.OK && data.Status != HttpStatusCode.Created)
            {
                ExceptionThrow(data);
            }

            var response = JsonConvert.DeserializeObject<StorefrontTokenResponse>(data.Result);
            if (response == null || response.data == null || string.IsNullOrEmpty(response.data.token))
            {
                throw new BcApiException(data.Status, "Storefront token response has no token");
            }

            return response.data.token;
        }

        public ChannelResponse ChannelGetAll()
        {
            ChannelResponse creturn = null;

            ResultJson data = GetRequest("v3/channels", null, "GET");
            if (data.Status == HttpStatusCode.OK)
            {
                creturn = JsonConvert.DeserializeObject<ChannelResponse>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return creturn;
        }

        public bool ChannelAssignments(List<ChannelAssignments> channelAssignments)
        {
            string jsonData = Serialize(channelAssignments);
            ResultJson data = GetRequest("v3/catalog/products/channel-assignments",jsonData, "PUT");
            if (data.Status == HttpStatusCode.NoContent)
            {
                return true;
            }
            else
            {
                ExceptionThrow(data);
            }

            return  true;
        }


        public BrandResponse BrandGetAll()
        {
            List<Brand> brands = new List<Brand>();
            int page=0;
            BrandResponse breturn = null;
            do
            {
                page++;

                ResultJson data = GetRequest("v3/catalog/brands?limit=249&page=" + page, null, "GET");
                if (data.Status == HttpStatusCode.OK)
                {
                  breturn = JsonConvert.DeserializeObject<BrandResponse>(data.Result);
                  
                  if(breturn.data!=null)
                  {
                        brands.AddRange(breturn.data);
                  }
                }
                else
                {
                    ExceptionThrow(data);
                }

            } while (breturn.meta.pagination.total_pages!=breturn.meta.pagination.current_page);

            breturn.data = brands.ToArray();
            return breturn;
        }

        public BrandReturn BrandCreate(Brand brand)
        {
            BrandReturn breturn = null;

            string jsonData = Serialize(brand);

            ResultJson data = GetRequest("v3/catalog/brands", jsonData, "POST");
            if (data.Status == HttpStatusCode.OK)
            {
                breturn = JsonConvert.DeserializeObject<BrandReturn>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return breturn;
        }
        public void BrandDelete(int id)
        {

            ResultJson data = GetRequest("v3/catalog/brands/" + id, null, "DELETE");
            if (data.Status == HttpStatusCode.NoContent)
            {


            }
            else
            {
                ExceptionThrow(data);
            }


        }

        /// <summary>
        /// limit 9999
        /// </summary>
        /// <returns></returns>
        public CategoryResponse CategoryGetAll()
        {
            CategoryResponse returnObj = null;
              int page=0;
            List<Category> cats = new List<Category>();

             do
            {
                 page++;

            ResultJson data = GetRequest("v3/catalog/categories?limit=249&page="+page, null, "GET");
            if (data.Status == HttpStatusCode.OK)
            {
                returnObj = JsonConvert.DeserializeObject<CategoryResponse>(data.Result);
                     if(returnObj.data!=null)
                  {
                        cats.AddRange(returnObj.data);
                        if (returnObj.data.Length == 0) break;
                  }
            }
            else
            {
                 
                ExceptionThrow(data);
            }
            
            } while (returnObj.meta.pagination.total_pages!=returnObj.meta.pagination.current_page);

            returnObj.data = cats.ToArray();

            return returnObj;
        }

        public CategoryReturn CategoryUpdate(Category category)
        {
            CategoryReturn returnObj = null;

            string jsonData = Serialize(category);
            // jsonData = "{\"name\": \"Bath\", \"parent_id\":0,  \"description\": \"<p>We offer a wide variety of products perfect for relaxing</p>\", \"views\": 1050,  \"sort_order\": 3, \"meta_keywords\": [], \"layout_file\": \"category.html\", \"is_visible\": true,\"default_product_sort\": \"use_store_settings\", \"image_url\": \"https://cdn8.bigcommerce.com/s-123456/product_images/d/fakeimage.png\",  \"custom_url\": { \"url\": \"/bath/\",  \"is_customized\": false  }}";
            ResultJson data = GetRequest("v3/catalog/categories/"+category.id, jsonData, "PUT");

            if (data == null)
            {
                ExceptionThrow(data);
            }
            if (data.Status == HttpStatusCode.OK)
            {
                returnObj = JsonConvert.DeserializeObject<CategoryReturn>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return returnObj;
        }

        public CategoryReturn CategoryCreate(Category category)
        {
            CategoryReturn returnObj = null;

            string jsonData = Serialize(category);
            // jsonData = "{\"name\": \"Bath\", \"parent_id\":0,  \"description\": \"<p>We offer a wide variety of products perfect for relaxing</p>\", \"views\": 1050,  \"sort_order\": 3, \"meta_keywords\": [], \"layout_file\": \"category.html\", \"is_visible\": true,\"default_product_sort\": \"use_store_settings\", \"image_url\": \"https://cdn8.bigcommerce.com/s-123456/product_images/d/fakeimage.png\",  \"custom_url\": { \"url\": \"/bath/\",  \"is_customized\": false  }}";
            ResultJson data = GetRequest("v3/catalog/categories", jsonData, "POST");
            if (data.Status == HttpStatusCode.OK)
            {
                returnObj = JsonConvert.DeserializeObject<CategoryReturn>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return returnObj;
        }
        public void CategoryDelete(int id)
        {

            ResultJson data = GetRequest("v3/catalog/categories/" + id, null, "DELETE");
            if (data.Status == HttpStatusCode.NoContent)
            {


            }
            else
            {
                ExceptionThrow(data);
            }


        }


         public WebHookReturn WebHookCreate(WebHook webhook)
        {
            WebHookReturn wbreturn = null;

            string jsonData = Serialize(wbreturn);

            ResultJson data = GetRequest("/v3/hooks", jsonData, "POST");
            if (data.Status == HttpStatusCode.OK)
            {
                wbreturn = JsonConvert.DeserializeObject<WebHookReturn>(data.Result);

            }
            else
            {
                ExceptionThrow(data);
            }

            return wbreturn;
        }


        #region Template
        public ScriptReturn AddScript(Script script)
        {
            ScriptReturn result = null;

            string jsonData = Serialize(script);

            ResultJson data = GetRequest("v3/content/scripts", jsonData, "POST");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<ScriptReturn>(data.Result);
            }
            else
            {
                string s = string.Empty;
                if (data.errors != null)
                {
                    s = String.Join(",", data.errors);
                };

                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.title + " " + s);
            }

            return result;
        }

        public BigCommerceAPI.Data.Script.Data GetOrangeFiltersScript(string name)
        {
            ScriptReturnList result = null;         

            ResultJson data = GetRequest("v3/content/scripts", null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<ScriptReturnList>(data.Result);

               foreach(var script in result.data)
                {
                    if (script.name.ToLower().IndexOf(name.ToLower()) >= 0) return script;
                }
            }
            else
            {
                string s = string.Empty;
                if (data.errors != null)
                {
                    s = String.Join(",", data.errors);
                };

                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.title + " " + s);
            }

            return null;
        }

        /// <summary>
        /// Finds a script of this app by exact name (with its uuid), or null. Script Manager lists only
        /// the scripts created by the calling API client, so tags made by another client are not visible here.
        /// </summary>
        public BigCommerceAPI.Data.Script.Data FindScript(string name)
        {
            ResultJson data = GetRequest("v3/content/scripts?limit=250", null, "GET");
            if (data.Status != HttpStatusCode.OK)
            {
                ExceptionThrow(data);
            }

            var list = JsonConvert.DeserializeObject<ScriptReturnList>(data.Result);
            return ScriptLookup.FindByName(list == null ? null : list.data, name);
        }

        /// <summary>PUT /v3/content/scripts/{uuid}. Fields left null are not sent.</summary>
        public ScriptReturn UpdateScript(string uuid, Script script)
        {
            if (string.IsNullOrWhiteSpace(uuid))
            {
                throw new ArgumentException("Script uuid is required.", nameof(uuid));
            }

            ResultJson data = GetRequest("v3/content/scripts/" + uuid, Serialize(script), "PUT");
            if (data.Status != HttpStatusCode.OK)
            {
                ExceptionThrow(data);
            }

            return JsonConvert.DeserializeObject<ScriptReturn>(data.Result);
        }

        /// <summary>DELETE /v3/content/scripts/{uuid}; throws BcApiException unless the platform confirms.</summary>
        public void DeleteScriptByUuid(string uuid)
        {
            if (string.IsNullOrWhiteSpace(uuid))
            {
                throw new ArgumentException("Script uuid is required.", nameof(uuid));
            }

            ResultJson data = GetRequest("v3/content/scripts/" + uuid, null, "DELETE");
            if (data.Status != HttpStatusCode.NoContent && data.Status != HttpStatusCode.OK)
            {
                ExceptionThrow(data);
            }
        }

        public bool DeleteScript(string name)
        {
            
            var script = GetOrangeFiltersScript(name);

            ResultJson data = GetRequest("v3/content/scripts/" + script.uuid, null, "DELETE");

            return false;
        }



        #endregion

    }
}
