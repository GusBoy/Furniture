using FurnitureService;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Mvc;
using FurnitureFilter;
using ClientWeb.Code;
using FurnitureCommon;
using FilterAppWeb.ViewModel;
using FilterAppWeb.Models;
using FilterAppWeb.Helper;
using FurnitureCommon.Filters;

namespace FilterAppWeb.Controllers
{

    public class HomeController : Controller
    {
        private string FilterAppId = "1ei6oftjr3e43lgognmaxl0ruiuyjm3";
        private string FilterAppSecret = "91d0aac5cc73bc19c5ec373a471af186c1661270724f6af4b4129762dee77d45";
        private FilterAppViewModel FilterAppViewModel = new FilterAppViewModel();
        private string path = "C:\\Temp\\BigcommerceFiltersSettings\\vxysi4y4gosettings.json";


        long interval = 30000; //30 секунд
        static object synclock = new object();

        public async Task<ActionResult> Index()
        {            
            try
            {
                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                db.GetListMapCategoryDTO();

                string domainName = "orange5";

                List<DomainsInfo> domains = new List<DomainsInfo>();
                Orange5ServiceAPI api = new Orange5ServiceAPI();
              //  domains = await api.GetStatusFilter(domainName);

                bool wasStarted = false;
            /*    using (StreamReader r = new StreamReader(path))
                {
                    string json2 = r.ReadToEnd();
                    FilterAppViewModel = JsonConvert.DeserializeObject<FilterAppViewModel>(json2);   
                }

                if (FilterAppViewModel.WasStarted)
                {  */                
                   // foreach (var domain in domains)
                  //  {                      
                      //  if (domain.Domain == domainName)
                       // {
                            System.IO.File.AppendAllText(SSettings.LogError, domainName);
                            //    System.IO.File.AppendAllText(domainName, "Start");,,
                           // if (domain.Status == "Not running")
                          //  {
                              //  System.IO.File.WriteAllText(SSettings.LogError, domain.Domain);
                            //    System.IO.File.WriteAllText(SSettings.LogError, domain.Status);

                                FilterAppViewModel filterAppViewModelLoaded = new FilterAppViewModel();
                                using (StreamReader r = new StreamReader(path))
                                {
                                    string json2 = r.ReadToEnd();
                                    FilterSettings filterSettings = JsonConvert.DeserializeObject<FilterSettings>(json2);
                    FilterAppViewModel.FiltersViewModels = filterSettings.FiltersViewModels;
                    FilterAppViewModel.RangesViewModels = GetRanges();
                    FilterAppViewModel.RatingList = GetRating();
                    FilterAppViewModel.WasInstalled = true;

                                 /*   GenerateSettings(filterAppViewModelLoaded,
                                        filterAppViewModelLoaded.FiltersViewModels,
                                        filterAppViewModelLoaded.RangesViewModels);*/
                                }
                                FilterAppViewModel.WasInstalled = true;
                                ViewBag.Message = "Synchronized";
                          //  }
                          //  else
                          //  {
                             /*   FilterAppViewModel.WasInstalled = false;
                                Response.Headers.Add("Refresh", "10");
                                ViewBag.Message = "Synchronizing...";*/
                          //  }
                      //  }
                    //}
              //  }
            }
            catch(Exception ex)
            {
                System.IO.File.WriteAllText(SSettings.LogError, ex.Message);
                ViewBag.Message = ex.Message;
            }

            return View(FilterAppViewModel);
        }


        private IList<CheckBoxViewModel> GetRanges()
        {
            return new List<CheckBoxViewModel>
            {
                new CheckBoxViewModel { Id = 1, Text = "Price", IsChecked = true },
                new CheckBoxViewModel { Id = 2, Text = "Width", IsChecked = true },
                new CheckBoxViewModel { Id = 2, Text = "Height", IsChecked = true },
                new CheckBoxViewModel { Id = 2, Text = "Depth ", IsChecked = true },
                new CheckBoxViewModel { Id = 2, Text = "Weight ", IsChecked = true },
            };
        }

        private IList<SelectListItem> GetRating()
        {
            return new List<SelectListItem>
            {
                new SelectListItem { Text = "Featured Items", Value = "featured" },
                new SelectListItem { Text = "Best Selling", Value = "bestselling" },
                new SelectListItem { Text = "A to Z", Value = "alphaasc" },
                new SelectListItem { Text = "Z to A", Value = "alphadesc" },
                new SelectListItem { Text = "Price: Ascending", Value = "priceasc" },
                new SelectListItem { Text = "Price: Descending", Value = "pricedesc" }
            };
        }

        [HttpPost]
        public ActionResult Index(FilterAppViewModel model, CheckBoxModel[] FiltersViewModels, CheckBoxModel[] RangesViewModels)
        {
            if (ModelState.IsValid)
            {
                FilterAppViewModel.On = model.On;
                FilterAppViewModel.SortingValue = model.SortingValue;
                using (StreamReader r = new StreamReader(path))
                {
              //  GenerateSettings(model, FiltersViewModels.ToList(), RangesViewModels.ToList());
                
                    var json = JsonConvert.SerializeObject(FilterAppViewModel);
                    System.IO.File.WriteAllText(path, json);

                 /*   UploadFileToWebDavAsync2("https://orange5.mybigcommerce.com/dav/content/Filter/settings.json",
                           SSettings.BigcommerceSettingsAppPath,
                           "s.roscovan@gmail.com",
                           "6fd4f8394e1515b4c0109c9ec65228a9c069749b");*/
                }
            }            

            return RedirectToAction("Index");
        }

        public async Task<ActionResult> Auth()
        {
            try
            {
                var qry = HttpContext.Request.QueryString;
                string s = "";

                //  Key: account_uuid, value: c3fd59c8 - b143 - 472a - 98f8 - 5ac03afb7e49
                //  Key:code, value: ix0smmprux71gbfof0cz6s37vacuzx8
                //  Key:context, value: stores / bazcprnli8
                //  Key: scope, value: store_v2_default users_basic_information
                /*
                "client_id": { CLIENT_ID},
  "client_secret": { CLIENT_SECRET},
  "code": "qr6h3thvbvag2ffq",
  "context": "stores/g5cd38",
  "scope": "store_v2_orders store_channel_listings_read_only",
  "grant_type": "authorization_code",
  "redirect_uri": "https://your_app.example.com/auth"
                */

                System.IO.File.WriteAllText(SSettings.LogUrl, "start");
                HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "https://login.bigcommerce.com/oauth2/token");
                Dictionary<string, string> body = new Dictionary<string, string>()
                {
                {"client_id", FilterAppId},
                {"client_secret", FilterAppSecret },
                {"redirect_uri", SSettings.RedirectUri},
                {"grant_type", "authorization_code"},
                {"code", qry["code"]},
                {"scope", qry["scope"]},
                {"context", qry["context"]}
                };
                request.Content = new FormUrlEncodedContent(body);
                System.IO.File.WriteAllText(SSettings.LogUrl, "start2");

                HttpClient client = new HttpClient();
                HttpResponseMessage response = await client.SendAsync(request);
                string content = await response.Content.ReadAsStringAsync();

                System.IO.File.WriteAllText(SSettings.LogUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    if (response.StatusCode == HttpStatusCode.OK)
                    {
                        var bigcommerceSettingsList = SSettings.BigcommerceSettings;

                        OauthResponseDto oauthResponse = JsonConvert.DeserializeObject<OauthResponseDto>(content);
                        HttpContext.Session["store_hash"] = oauthResponse.context;
                        HttpContext.Session["access_token"] = oauthResponse.access_token;
                        HttpContext.Session["user_id"] = oauthResponse.user.id;
                        HttpContext.Session["user_email"] = oauthResponse.user.email;

                        // If the merchant installed the app via an external link, redirect back to the 
                        // BC installation success page for this app

                        if (qry["external_install"] != "")
                        {
                            var bigcommerceSetting = new BigcommerceSetting();
                            bigcommerceSetting.ClientId = FilterAppId;
                            bigcommerceSetting.UserId = oauthResponse.user.id.ToString();
                            bigcommerceSetting.UserEmail = oauthResponse.user.email;
                            bigcommerceSetting.AccessToken = oauthResponse.access_token;
                            bigcommerceSetting.StoreId = oauthResponse.context;
                            bigcommerceSetting.WebDavPath = FilterAppViewModel.WebDavPath;
                            bigcommerceSetting.WebDavToken = FilterAppViewModel.WebDavToken;
                            bigcommerceSetting.WebDavUser = FilterAppViewModel.WebDavUser;
                            bigcommerceSettingsList.Clear();

                            bigcommerceSettingsList.Add(bigcommerceSetting);
                            SSettings.BigcommerceSettings = bigcommerceSettingsList;

                            // adding setting to the database
                            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                            await db.AddFilterAppSettings(
                                Guid.NewGuid(), "", "", bigcommerceSetting.ClientId, bigcommerceSetting.StoreId, bigcommerceSetting.AccessToken,
                                bigcommerceSetting.WebDavPath, bigcommerceSetting.WebDavToken, bigcommerceSetting.WebDavUser,
                                bigcommerceSetting.UserId, bigcommerceSetting.UserEmail, false, false, "", "");

                            s = string.Format("access_token: {0} ,email: {1},store_hash: {2} ", oauthResponse.access_token, oauthResponse.user.email, oauthResponse.context);
                            await Mailer.SendEmailAsync("FiltersApp was installed on the new site", 
                                @"FiltersApp was installed on the new site and you need to set up admin parameter for it", SSettings.SendEmailNotificationEmails,
                from: SSettings.SmtpSectionMail.From,
                port: SSettings.SmtpSectionMail.Network.Port,
                enableSSL: SSettings.SmtpSectionMail.Network.EnableSsl,
                 sendEmailNotification: SSettings.SendEmailNotification,
                smtpUser: SSettings.SmtpSectionMail.Network.UserName,
                smtpPwd: SSettings.SmtpSectionMail.Network.Password,
                smtpserver: SSettings.SmtpSectionMail.Network.Host
                );


                            System.IO.File.WriteAllText(SSettings.LogUrl, s);

                            //  return Redirect("https://login.bigcommerce.com/app/" + client_id + "/install/succeeded");

                            return Redirect("/");
                        }
                    }
                    return Redirect("/");
                }

                if (qry.HasKeys())
                {
                }
            }
            catch (Exception ex)
            {
                System.IO.File.WriteAllText(SSettings.LogUrl, ex.Message);
            }

            return View();
        }

        public ActionResult Load(string signed_payload)
        {
            string signedPayload = signed_payload;
            if (signedPayload.Length > 0)
            {              

                VerifiedSignedRequest verifiedSignedRequest = CryptoHelper.VerifySignedRequest(signedPayload, FilterAppSecret);
                if (verifiedSignedRequest != null)
                {
                    System.IO.File.WriteAllText(SSettings.LogUrl, verifiedSignedRequest.user.email);
                    HttpContext.Session["user_id"] = verifiedSignedRequest.user.id;
                    HttpContext.Session["user_email"] = verifiedSignedRequest.user.email;
                    HttpContext.Session["owner_id"] = verifiedSignedRequest.owner.id;
                    HttpContext.Session["owner_email"] = verifiedSignedRequest.owner.email;
                    HttpContext.Session["store_hash"] = verifiedSignedRequest.context;


                    //var filters = GetFilters();
                   // var json = JsonConvert.SerializeObject(filters);

                  //  System.IO.File.WriteAllText(pathFile, json);
                }
                else
                {
                    return Error("The signed request from BigCommerce could not be validated.");
                }
            }
            else
            {
                return Error("The signed request from BigCommerce was empty.");
            }

            return Redirect("/");         
        }  

        private BigcommerceResultJson GetRequest(string url, string jsonData, string method = "GET")
        {

            var t = "https://api.bigcommerce.com/stores/v6qnks6i43/" + url;
         
            string dataApi = "";
            BigcommerceResultJson result = new BigcommerceResultJson();
           
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(t); ;
                req.Credentials = new NetworkCredential(FilterAppId, "8que0fwi40bz3u6rk1hzbmeq8n94dw");
                req.Method = method;
                req.Accept = "application/json";
                req.ContentType = "application/json";
                req.Headers["X-Auth-Token"] = "8que0fwi40bz3u6rk1hzbmeq8n94dw";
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
                    if (e.Response == null)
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

                        /*    result = JsonConvert.DeserializeObject<ResultJson>(responseText);
                            if (result != null)
                            {
                                result.Status = resp.StatusCode;
                            }
                            else
                            {
                                result = new ResultJson() { Status = resp.StatusCode, title = e.Message };
                            }

                            if (((int)result.Status) == 429)
                            {
                                this.pauseMessage.Invoke();
                                System.Threading.Thread.Sleep(pauseTime);
                                goto tooManyRequest;
                            }*/

                        }

                    }
                }
                catch (Exception exx)
                {
                    throw new Exception("WebException:" + e.ToString() + "\r\n" + exx.ToString() + "\r\n" + dataApi);
                }
            }
            catch (Exception ex)
            {

                result.errors = new Dictionary<string, string>();
                result.errors.Add("exception", ex.Message + " " + dataApi);
            }
          
            if (result == null)
            {
                result = new BigcommerceResultJson();
            }

            return result;
        }

        public async Task<ActionResult> Start(string storeId)
        {
            try
            {
                FilterAppViewModel filterAppViewModelLoaded = new FilterAppViewModel();
                using (StreamReader r = new StreamReader(SSettings.BigcommerceSettingsAppPath))
                {
                    string json2 = r.ReadToEnd();
                    r.Close();
                    filterAppViewModelLoaded = JsonConvert.DeserializeObject<FilterAppViewModel>(json2);
                    filterAppViewModelLoaded.WasStarted = true;

                    var json = JsonConvert.SerializeObject(filterAppViewModelLoaded);
                    System.IO.File.WriteAllText(SSettings.BigcommerceSettingsAppPath, json);
                }

                System.IO.File.AppendAllText(SSettings.LogError, "Start");
                Orange5ServiceAPI api = new Orange5ServiceAPI();
                string result = await api.RunFilter(storeId, SSettings.SecretKeyToRunFurnitureService);
                HttpContext.Session["WasStarted"] = true;

                System.IO.File.AppendAllText(SSettings.LogError, "Synchronizing...");
                System.IO.File.AppendAllText(SSettings.LogError, result);
                System.IO.File.AppendAllText(SSettings.LogError, HttpContext.Session["WasStarted"].ToString());
            }
            catch (Exception ex)
            {
                System.IO.File.AppendAllText(SSettings.LogError, ex.Message);
                ViewBag.Message = "There is an error.";
                return View();
            }

            return RedirectToAction("Index");
        }  

        private ActionResult Error(string message = "Internal Application Error")
        {
            Response.StatusCode = (int)HttpStatusCode.BadRequest;
            return Content("<h4>An issue has occurred:</h4> <p>" + message + "</p> <a href='https://filterapp.orange5.com/'>Go back to home</a>", "text/html");
        }

        //access_token: 8que0fwi40bz3u6rk1hzbmeq8n94dw ,email: disarea@gmail.com,store_hash: stores/v6qnks6i43          

    }
}