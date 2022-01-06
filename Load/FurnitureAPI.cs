using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Net;

using Newtonsoft.Json;

namespace Load
{
    public class FurnitureAPI
    {
        

         public string BaseUrl = "https://apigw3.ashleyfurniture.com/productinformation/products?";
        public string Customer = "Customer=3753000";
        public string ClientId = "965d5befdb76472c9ef1ef436dc50e4d";
        //public string UserPassword = "AD_3753000:Gr33nh!lls";
          public string UserPassword = "AD_3753000:Greenhills50";


        public string GetProductDetails(string sku)
        {
            WebRequest req = WebRequest.Create("https://apigw3.ashleyfurniture.com/ashley-direct-catalog-experience/Catalog/product-detail/" + sku);

            req.Method = "POST";
            req.Headers["sec-ch-ua"] = "\" Not A;Brand\"; v = \"99\", \"Chromium\"; v = \"96\", \"Google Chrome\"; v = \"96\"";
            req.Headers["DBT"] = "1";
            req.Headers["Accept-Language"] = "en-US";
            req.Headers["sec-ch-ua-mobile"] = "?0";
            req.Headers["User-Agent"] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/96.0.4664.110 Safari/537.36";
            req.ContentType = "application/json";
            req.Headers.Add(HttpRequestHeader.Accept, "application/json");
            req.Headers["apikey"] = "2503838c02de4480979988aa635a096e";
            req.Headers["client-id"] = "8baab116aed24d008865a31b8df5b679";
            req.Headers["sec-ch-ua-platform"] = "Windows";
            req.Headers["Origin"] = "https://catalog.ashleydirect.com";
            req.Headers["Sec-Fetch-Site"] = "cross-site";
            req.Headers["Sec-Fetch-Mode"] = "cors";
            req.Headers["Sec-Fetch-Dest"] = "empty";
            req.Headers.Add(HttpRequestHeader.AcceptEncoding, "gzip, deflate, br");

            string jsonData = "{  \"customerDetails\": {     \"customerNumber\": \"3753000\",    \"shipTo\": \"\",    \"allShipTo\": true,    \"environment\": \"AFI\",    \"warehouse\": [ \"ECR\" ],    \"checkWarehouseOverrides\": true,    \"noShowPricing\": false,    \"securityAccesses\": {      \"customerEdiAuthorization\": true,      \"customerServiceAuthorization\": false,      \"marketingSpecialistAuthorization\": false,      \"homeStoreAuthorization\": false,      \"aTPAuthorization\": true,      \"mSEdiAuthorization\": false,      \"hasPricingAuthorization\": true,      \"isITAdmin\": false,      \"wishListAuthorization\": false,      \"isMasterUser\": false    }  },  \"includePrice\": true,  \"includeATP\": true,  \"includeTags\": true,  \"includeVideo\": false}";
            if (jsonData != null)
            {
                using (var streamWriter = new StreamWriter(req.GetRequestStream()))
                {
                    streamWriter.Write(jsonData);
                }
            }


            try
            { 
                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    using (var str = resp.GetResponseStream())
                    {
                        using (var sr = new StreamReader(str))

                        {
                            string responseText = sr.ReadToEnd();

                            return responseText;

                            // elist = JsonConvert.DeserializeObject<EntityList>(responseText);

                            // elist.JsonData = responseText;

                        }
                    }
                }



                return "";


            }
            catch (WebException e)
            {
                using (WebResponse response = e.Response)
                {
                    HttpWebResponse resp = (HttpWebResponse)response;
                    using (var str = resp.GetResponseStream())
                    using (var gsr = new GZipStream(str, CompressionMode.Decompress))
                    using (var sr = new StreamReader(gsr))

                    {
                        string responseText = sr.ReadToEnd();

                        return responseText;
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }

        }

        public EntityList  GetList(int page=0,int limit=100)
        {
            WebRequest req = WebRequest.Create(BaseUrl  + Customer
                
          +    /*  "&Skus&Series" +
                "&Type=kit" +
                "&Status=current" +
                "&ExpressShip=false" +
                "&Exclusive=false" +
                "&Commodity=false" +
                "&StartUtcLastModifiedDateTime=2017-03-22T09:40:15Z" +
                "&EndUtcLastModifiedDateTime=2018-03-22T09:40:15Z" +
                "&Warehouse=5" +
                "&Environment" +
                "&ShipTo=480" + */
                "&Page="+page +
                "&Limit="+limit
                
           );

            req.Method = "GET";
            req.Headers["client_id"] = ClientId;
            req.Headers["Authorization"] = "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword));
            req.Headers["Language"] = "en-US";
            req.ContentType = "application/x-www-form-urlencoded";
            req.Headers.Add(HttpRequestHeader.AcceptEncoding, "gzip, deflate");

            try
            {
                 
                EntityList elist = null;

                using (var resp = req.GetResponse())
                {
                    using (var str = resp.GetResponseStream())
                    using (var gsr = new GZipStream(str, CompressionMode.Decompress))
                    using (var sr = new StreamReader(gsr))

                    {
                        string responseText = sr.ReadToEnd();
                        
                       

                        elist = JsonConvert.DeserializeObject<EntityList>(responseText);

                        elist.JsonData = responseText;

                    }
                }



                return elist;


            }
            catch (Exception ex)
            {
                throw ex;
            }

        }

    }
}
