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
       
            private string ClientId = "";
            private string StoreId = "";
            private string AccessToken = "";
        
        private string baseUrl ="";

        public BcApi(string clientId, string storeId, string accessToken)
        {
            
            // https://api.bigcommerce.com/stores/v6qnks6i43/v3}
            baseUrl = "https://api.bigcommerce.com/stores/" + storeId + "/";
            ClientId = clientId;
            StoreId = storeId;
            AccessToken = accessToken;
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

                if (jsonData != null)
                {
                    using (var streamWriter = new StreamWriter(req.GetRequestStream()))
                    {
                        streamWriter.Write(jsonData);
                    }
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

        public ProductReturn ProductCreate(Product product)
        {
            ProductReturn prod = null;

            string jsonData = Serialize(product);

            ResultJson data = GetRequest("v3/catalog/products", jsonData, "POST");
            if (data.Status == HttpStatusCode.OK)
            {
                prod = JsonConvert.DeserializeObject<ProductReturn>(data.Result);

            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.Error);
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

                }else
                {
                   throw new Exception("HttpStatus:" + (int)data.Status + " " + data.Error);
                }
                 
                return prod;
        }

        /// <summary>
        /// with variants
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public ProductReturn ProductGetById(int id)
        {
            ProductReturn result = null;

            ResultJson data = GetRequest("v3/catalog/products/"+id+"?include=variants", null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<ProductReturn>(data.Result);

            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.Error);
            }

            return result;
        }

        public ProductResponse ProductGetAll(int page,int limit)
        {
            ProductResponse result = null;

            ResultJson data = GetRequest("v3/catalog/products?include=variants&page=" + page+"&limit="+limit, null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<ProductResponse>(data.Result);

            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.Error);
            }

            return result;
        }

        public void ProductDelete(int id)
        {
            ResultJson data = GetRequest("v3/catalog/products?id:in="+id, null, "DELETE");
            if (data.Status == HttpStatusCode.NoContent) //204 No Content
            {

            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.Error);
            }
        }

        public VariantResponse VariantsGet(string sku)
        {
            VariantResponse result = null;

            ResultJson data = GetRequest("v3/catalog/variants?sku="+sku, null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<VariantResponse>(data.Result);

            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.Error);
            }

            return result;
        }


        public BrandResponse BrandGetAll()
        {
            BrandResponse breturn = null;

            ResultJson data = GetRequest("v3/catalog/brands", null,"GET");
            if (data.Status == HttpStatusCode.OK)
            {
                breturn = JsonConvert.DeserializeObject<BrandResponse>(data.Result);

            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.Error);
            }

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
                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.Error);
            }

            return breturn;
        }
        public void BrandDelete(int id)
        {
            
            ResultJson data = GetRequest("v3/catalog/brands/"+id, null, "DELETE");
            if (data.Status == HttpStatusCode.NoContent)
            {
               

            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + data.Error);
            }

          
        }



      

    }
}
