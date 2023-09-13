using FurnitureCommon;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web;

namespace ClientWeb.Code
{
    public class Orange5ServiceAPI
    { 
        public async Task<List<DomainsInfo>> GetStatusFilter()
        {
             using (var client = new HttpClient())
            {
                List<DomainsInfo> resultList = new List<DomainsInfo>();
                string responseText = null;
                try
                {
                //client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                //client.DefaultRequestHeaders.Add("Client_Id", ClientId);
                //client.DefaultRequestHeaders.Add("Accept-Language", "en");
                //client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");
                
                
                var request = await client.GetAsync(SSettings.ServiceApiUrl + "/api/Work/StatusFilter");
                
                   responseText = await request.Content.ReadAsStringAsync();
               
                   resultList = JsonConvert.DeserializeObject<List<DomainsInfo>>(responseText);

                }catch(Exception ex)
                {
                       throw new Exception(ex.ToString()+" DATA:"+"\r\n"+responseText);
                }

                return resultList;
            }
        }

         public async Task<string> RunFilter(string domain)
        {
            string responseText = "";
             using (var client = new HttpClient())
            {
                
              
                try
                {
                //client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                //client.DefaultRequestHeaders.Add("Client_Id", ClientId);
                //client.DefaultRequestHeaders.Add("Accept-Language", "en");
                //client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");
                 
                var request = await client.GetAsync(SSettings.ServiceApiUrl + "/api/Work/RunFilter/"+domain);
                
                   responseText = await request.Content.ReadAsStringAsync();

                    return responseText;

                }catch(Exception ex)
                {
                       throw new Exception(ex.ToString()+" DATA:"+"\r\n"+responseText);
                    
                }

               
            }
        }

        public async Task<List<DomainsInfo>> GetDomains()
        {
             using (var client = new HttpClient())
            {
                List<DomainsInfo> resultList = new List<DomainsInfo>();
                string responseText = null;
                try
                {
                //client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                //client.DefaultRequestHeaders.Add("Client_Id", ClientId);
                //client.DefaultRequestHeaders.Add("Accept-Language", "en");
                //client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");
                
                
                var request = await client.GetAsync(SSettings.ServiceApiUrl + "/api/Work/GetFilterDomains");
                
                   responseText = await request.Content.ReadAsStringAsync();
               
                   resultList = JsonConvert.DeserializeObject<List<DomainsInfo>>(responseText);

                }catch(Exception ex)
                {
                       throw new Exception(ex.ToString()+" DATA:"+"\r\n"+responseText);
                }

                return resultList;
            }
        }
    }
}