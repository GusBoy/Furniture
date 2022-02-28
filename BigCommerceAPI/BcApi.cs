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

    public class BcApi
    {

        private string ClientId = "";
        private string StoreId = "";
        private string AccessToken = "";

        private string baseUrl = "";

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

        private ResultJson GetRequest(string url, string jsonData, string method = "GET")
        {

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
                    using (WebResponse response = e.Response)
                    {
                        HttpWebResponse resp = (HttpWebResponse)response;
                        using (var str = resp.GetResponseStream())
                        using (var gsr = new GZipStream(str, CompressionMode.Decompress))
                        using (var sr = new StreamReader(gsr))

                        {
                            string responseText = sr.ReadToEnd();

                            result = JsonConvert.DeserializeObject<ResultJson>(responseText);

                            result.Status = resp.StatusCode;


                        }

                    }
                }catch(Exception exx)
                {
                    throw new Exception("WebException:" + e.ToString() + "\r\n" + exx.ToString());
                }
            }
            catch (Exception ex)
            {

                result.errors = new Dictionary<string, string>();
                result.errors.Add("exception", ex.Message );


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
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
            }

            return prod?.data;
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
            } 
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " +  String.Join(",", data.errors));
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

            ResultJson data = GetRequest("v3/catalog/products/" + id + "?include=variants,options,images", null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<ProductReturn>(data.Result);

            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " +  String.Join(",", data.errors));
            }

            return result;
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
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

            ResultJson data = GetRequest("v3/catalog/products?include=variants,options,images&sku:in=" + sku, null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<ProductArrayResponse>(data.Result);

            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
            }

            ProductReturn productReturn = null;
           foreach (var p in  result.data)
            {
                if(p.sku.ToLower()==sku.ToLower())
                {
                    productReturn = p;
                    break;
                }
            }

            return productReturn;
        }

        public ProductReturn ProductGetName(string name)
        {
            ProductArrayResponse result = null;

            ResultJson data = GetRequest("v3/catalog/products?name=" + name + "&include=variants,options,images", null, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<ProductArrayResponse>(data.Result);

            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " +  String.Join(",", data.errors));
            }

            return result;
        }
      

        public void ProductDelete(int id)
        {
            ResultJson data = GetRequest("v3/catalog/products?id:in=" + id, null, "DELETE");
            if (data.Status == HttpStatusCode.NoContent) //204 No Content
            {

            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " +  String.Join(",", data.errors));
            }
        }

        public void OptionsDeleteById(int productid, Options options)
        {
            ResultJson data = GetRequest("v3/catalog/products/" + productid + "/options/" + options.id, null, "DELETE");

            if (data.Status == HttpStatusCode.NoContent)
            {
             
            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
            }

            return result;
        }      
        
        public OptionValue OptionValuesCreateByProduct(int productid,Options options)
        {
            OptionValue result = null;
            
            string jsonData = Serialize(options);

            ResultJson data = GetRequest("v3/catalog/products/"+ productid + "/options/"+ options.id + "/values", jsonData, "POST");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<OptionValue>(data.Result);
            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
            }

            return result;
        }

        /// <summary>
        /// not working
        /// </summary>
        /// <param name="productid"></param>
        /// <param name="options"></param>
        /// <returns></returns>
        public OptionValue OptionValuesGetByProduct(int productid, Options options)
        {
            OptionValue result = null;

            string jsonData = Serialize(options);

            ResultJson data = GetRequest("v3/catalog/products/" + productid + "/options/" + options.id + "/values", jsonData, "GET");

            if (data.Status == HttpStatusCode.OK)
            {
                result = JsonConvert.DeserializeObject<OptionValue>(data.Result);
            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
            }

            return result.data;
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " + String.Join(",", data.errors));
            }

            return result.data;
        }
        public void VariantsDelete(ProductVariant variant)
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

                
                throw new Exception("HttpStatus:" + (int)data.Status + " " +data.title+str );
            }

            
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " +  String.Join(",", data.errors));
            }

            return result;
        }


        public BrandResponse BrandGetAll()
        {
            BrandResponse breturn = null;

            ResultJson data = GetRequest("v3/catalog/brands?limit=99999", null, "GET");
            if (data.Status == HttpStatusCode.OK)
            {
                breturn = JsonConvert.DeserializeObject<BrandResponse>(data.Result);

            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " +  String.Join(",", data.errors));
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " +  String.Join(",", data.errors));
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " +  String.Join(",", data.errors));
            }


        }

        /// <summary>
        /// limit 9999
        /// </summary>
        /// <returns></returns>
        public CategoryResponse CategoryGetAll()
        {
            CategoryResponse returnObj = null;

            ResultJson data = GetRequest("v3/catalog/categories?limit=9999", null, "GET");
            if (data.Status == HttpStatusCode.OK)
            {
                returnObj = JsonConvert.DeserializeObject<CategoryResponse>(data.Result);

            }
            else
            {
                throw new Exception("HttpStatus:" + (int)data.Status + " " +  String.Join(",", data.errors));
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " +  String.Join(",", data.errors));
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
                throw new Exception("HttpStatus:" + (int)data.Status + " " +  String.Join(",", data.errors));
            }


        }



    }
}
