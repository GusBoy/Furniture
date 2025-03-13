using System;
using System.Threading.Tasks;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using System.Net.Http;
using Newtonsoft.Json.Converters;
using FurnitureCommon;
using FreightClubApi.Data;
using System.Net.Http.Headers;

namespace FreightClubAPI
{   
    public class FreightClubApiClient : IDisposable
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
        private string authorization = "";
        public FreightClubApiClient(string baseurl, string authorization)
        {
            BaseUrl = baseurl;
            this.authorization = authorization;
        }

        

        public static T Deserialize<T>(string json)
        {
            return JsonConvert.DeserializeObject<T>(json);
        }

        public string Serialize(object obj,NullValueHandling IsNullSetts=NullValueHandling.Ignore,DefaultValueHandling IsDefaultSetts=DefaultValueHandling.Ignore)
        {
            Newtonsoft.Json.JsonSerializer serializer = new JsonSerializer();
            serializer.Converters.Add(new CustomDateTimeConverter());
            serializer.NullValueHandling = IsNullSetts;
            serializer.DefaultValueHandling = IsDefaultSetts;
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
                client.DefaultRequestHeaders.Add("ContentType", "application/json");
                client.DefaultRequestHeaders.Add("Authorization", "Bearer " + authorization);

                var request = await client.GetAsync(BaseUrl + urlWithParameters);
                return await request.Content.ReadAsStringAsync();
            }
        }
        private async Task<string> ProcessWebRequest(string urlWithParameters,string jsonData)
        {
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("Accept-Language", "en");
                client.DefaultRequestHeaders.Add("ContentType", "application/json");
                client.DefaultRequestHeaders.Add("Authorization", "Bearer " + authorization);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));//ACCEPT header

                
                HttpRequestMessage requestMessage = new HttpRequestMessage(HttpMethod.Post,BaseUrl + urlWithParameters);
          

                requestMessage.Content=new StringContent(jsonData,Encoding.UTF8, 
                                    "application/json");
                  
                var request = await client.SendAsync(requestMessage);

                return await request.Content.ReadAsStringAsync();
            }
        }
        //public async Task<CoasterInventoryAPI[]> GetOrdersList(DateTime from, DateTime to)
        //{
        //    var jsonResult = await ProcessWebRequest("/orders/export/" + from.ToString("yyyy-MM-dd") + "/" + to.ToString("yyyy-MM-dd"));
        //    return JsonConvert.DeserializeObject<CoasterInventoryAPI[]>(jsonResult);
        //}

         public async Task<GetRateResponse> GetRate(GetRateRequest req,int maxTime)
        {
            var jsonResult = await ProcessWebRequest("/Rate/GetRates?maxTime="+maxTime, Serialize(req));
             if(jsonResult != null)
            {
                if (jsonResult.StartsWith("\"Error Code"))
                {
                    return new GetRateResponse() { Error = jsonResult.Trim('"') };
                }
            }

            return JsonConvert.DeserializeObject<GetRateResponse>(jsonResult);
        }

         public async Task<GetRateResponse> GetRates(GetRateRequest req,int maxTime)
        {
            var jsonResult = await ProcessWebRequest("/Rate/GetRates?maxTime="+maxTime, Serialize(req));
             if(jsonResult != null)
            {
                if (jsonResult.StartsWith("\"Error Code"))
                {
                    return new GetRateResponse() { Error = jsonResult.Trim('"') };
                }
            }

            return JsonConvert.DeserializeObject<GetRateResponse>(jsonResult);
        }

        public async Task<GetRateResponse> GetRate(string req,int maxTime)
        {
            var jsonResult = await ProcessWebRequest("/Rate/GetRate?maxTime="+maxTime,  req);
            if(jsonResult != null)
            {
              if (jsonResult.StartsWith("\"Error Code"))
                {
                    return new GetRateResponse() { Error = jsonResult.Trim('"') };
                }
            }
            return JsonConvert.DeserializeObject<GetRateResponse>(jsonResult);
        }

        public void Dispose()
        {

        }
    }
}
