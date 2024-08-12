using FurnitureCommon;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ClientWeb.Code
{
    public class Orange5ServiceAPI
    { 
           public async Task<Stats> GetUrlStats(string webdavurl)
        {
             using (var client = new HttpClient())
            {
                Stats resultStats = new Stats();
                string responseText = null;
                try
                {
                    //client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                    //client.DefaultRequestHeaders.Add("Client_Id", ClientId);
                    //client.DefaultRequestHeaders.Add("Accept-Language", "en");
                    //client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");

                  // webdavurl = webdavurl.Replace("/dav", "/content/Filter/AllProducts/stats.json");
                   webdavurl = Regex.Replace(webdavurl,@"\/dav$", "/content/OrangeFilters/AllProducts/stats.json");

                    var request = await client.GetAsync(webdavurl);
                    if (request.IsSuccessStatusCode)
                    {
                        responseText = await request.Content.ReadAsStringAsync();
                    }else
                    {
                        throw new Exception("Can't access to stats. Status Code "+request.StatusCode.ToString());
                    }
               
                   resultStats = JsonConvert.DeserializeObject<Stats>(responseText);

                }catch(Exception ex)
                {
                       throw new Exception(webdavurl+"\r\n"+ex.ToString()+"\r\nDATA:"+"\r\n"+responseText);
                }

                return resultStats;
            }
        }

        public async Task<List<DomainsInfo>> GetStatusFilter(string login)
        {
             using (var client = new HttpClient())
            {
                List<DomainsInfo> resultList = new List<DomainsInfo>();
                string responseText = null;
                try
                {
                //client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                client.DefaultRequestHeaders.Add("Login", login);
                client.DefaultRequestHeaders.Add("Client_Id", WebSettings.SecretKeyToRunFurnitureService);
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

         public async Task<string> RunFilter(string domain,string login)
        {
            string responseText = "";
             using (var client = new HttpClient())
            {
                
              
                try
                {
                //client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                  client.DefaultRequestHeaders.Add("Client_Id", WebSettings.SecretKeyToRunFurnitureService);
                    client.DefaultRequestHeaders.Add("Login", login);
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

        public async Task<List<DomainsInfo>> GetDomains(string login)
        {
             using (var client = new HttpClient())
            {
                List<DomainsInfo> resultList = new List<DomainsInfo>();
                string responseText = null;
                try
                {
                //client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                    client.DefaultRequestHeaders.Add("Client_Id", WebSettings.SecretKeyToRunFurnitureService);
                    client.DefaultRequestHeaders.Add("Login", login);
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