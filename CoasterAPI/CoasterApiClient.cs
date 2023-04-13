using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.IO;
using System.Text;
using System.Net;
using Newtonsoft.Json;
using System.Net.Http;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using FurnitureCommon;
using System.Web;

namespace CoasterAPI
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

        private ResultJson GetRequestDirect(string url, string jsonData, string method = "GET")
        {
            ResultJson result = new ResultJson();
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(BaseUrl + url);
                req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/96.0.4664.110 Safari/537.36";
                req.Accept = "application/json";
                req.ContentType = "application/json";

                req.Method = method;
                req.Headers["sec-ch-ua"] = "\" Not A;Brand\"; v = \"99\", \"Chromium\"; v = \"96\", \"Google Chrome\"; v = \"96\"";
                req.Headers["Accept-Language"] = "en-US";
                req.Headers["sec-ch-ua-mobile"] = "?0";
                req.Headers["keyCode"] = keyCode;
                req.Headers["sec-ch-ua-platform"] = "Windows";
                req.Headers["Sec-Fetch-Site"] = "cross-site";
                req.Headers["Sec-Fetch-Mode"] = "cors";
                req.Headers["Sec-Fetch-Dest"] = "empty";
                req.Headers.Add(HttpRequestHeader.AcceptEncoding, "gzip, deflate, br");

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
                if (e.Response == null)
                {
                    result.errors = new Dictionary<string, string>();
                    result.errors.Add("exception", e.Message);
                    return result;
                }
                using (WebResponse response = e.Response)
                {
                    HttpWebResponse resp = (HttpWebResponse)response;
                    using (var str = resp.GetResponseStream())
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


        public async Task<string> GetProductAllApiJson(int startRow = 1, int endRow = 100000, string filter = "")
        {
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("Accept-Language", "en");
                client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");
                client.DefaultRequestHeaders.Add("keyCode", keyCode);

                var request = await client.GetAsync(BaseUrl + "product/GetProductList?filters="+filter+"&startRow="+startRow+"&endRow="+endRow);
                var responseText = await request.Content.ReadAsStringAsync();

                return responseText;
            }
        }


        public void Dispose()
        {

        }
    }
}
