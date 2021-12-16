using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Net;
using FurnitureWebApp.Models;
using Newtonsoft.Json;

namespace FurnitureWebApp.Code
{
    public class FurnitureAPI
    {
        public string BaseUrl = "https://apigw3.ashleyfurniture.com/productinformation/products?";
        public string Customer = "Customer=3753000";
        public string ClientId = "965d5befdb76472c9ef1ef436dc50e4d";
        //public string UserPassword = "AD_3753000:Gr33nh!lls";
          public string UserPassword = "AD_3753000:Greenhills50";

        public EntityList  GetList(int page=0,int limit=100)
        {
            WebRequest req = WebRequest.Create(BaseUrl  + Customer
                + "&Query=Sofa"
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
                        
                        elist.JsonData = responseText;

                        elist = JsonConvert.DeserializeObject<EntityList>(responseText);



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
