using FurnitureCommon;
using FurnitureService;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;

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
                    webdavurl = Regex.Replace(webdavurl, @"\/dav$", "/content/Filter/AllProducts/stats.json");

                    var request = await client.GetAsync(webdavurl);
                    if (request.IsSuccessStatusCode)
                    {
                        responseText = await request.Content.ReadAsStringAsync();
                    }
                    else
                    {
                        throw new Exception("Can't access to stats. Status Code " + request.StatusCode.ToString());
                    }

                    resultStats = JsonConvert.DeserializeObject<Stats>(responseText);

                }
                catch (Exception ex)
                {
                    throw new Exception(webdavurl + "\r\n" + ex.ToString() + "\r\nDATA:" + "\r\n" + responseText);
                }

                return resultStats;
            }
        }

        public async Task<bool> GetStatusFilter(string id)
        {
            using (var client = new HttpClient())
            {
                List<DomainsInfo> resultList = new List<DomainsInfo>();
                string responseText = null;
                try
                {
                    //client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                    client.DefaultRequestHeaders.Add("Client_Id", SSettings.SecretKeyToRunFurnitureService);
                    //client.DefaultRequestHeaders.Add("Accept-Language", "en");
                    //client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");


                    var request = await client.GetAsync(SSettings.ServiceApiUrl + "/api/Work/StatusFilter/" + id);

                    responseText = await request.Content.ReadAsStringAsync();

                    if (responseText.IndexOf("Not running") < 0) return true;                  
                }
                catch (Exception ex)
                {
                    throw new Exception(ex.ToString() + " DATA:" + "\r\n" + responseText);
                }

                return false;
            }
        }

        public async Task<string> RunFilter(string storeId, string secretKeyToRunFurnitureService)
        {
            string responseText = "";
            using (var client = new HttpClient())
            {


                try
                {
                    //client.DefaultRequestHeaders.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes(UserPassword)));
                    client.DefaultRequestHeaders.Add("Client_Id", secretKeyToRunFurnitureService);
                    //client.DefaultRequestHeaders.Add("Accept-Language", "en");
                    //client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");

                    var request = await client.GetAsync(SSettings.ServiceApiUrl + "/api/Work/RunFilter/" + storeId);

                    responseText = await request.Content.ReadAsStringAsync();

                    return responseText;

                }
                catch (Exception ex)
                {
                    throw new Exception(ex.ToString() + " DATA:" + "\r\n" + responseText);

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
                    client.DefaultRequestHeaders.Add("Client_Id", login);
                    //client.DefaultRequestHeaders.Add("Accept-Language", "en");
                    //client.DefaultRequestHeaders.Add("ContentType", "application/x-www-form-urlencoded");


                    var request = await client.GetAsync(SSettings.ServiceApiUrl + "/api/Work/GetFilterDomains");

                    responseText = await request.Content.ReadAsStringAsync();

                    resultList = JsonConvert.DeserializeObject<List<DomainsInfo>>(responseText);

                }
                catch (Exception ex)
                {
                    throw new Exception(ex.ToString() + " DATA:" + "\r\n" + responseText);
                }

                return resultList;
            }
        }
    }
}