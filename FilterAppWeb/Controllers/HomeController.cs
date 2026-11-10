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
using System.Web;
using System.Text;
using BigCommerceAPI;
using BigCommerceAPI.Data;
using System.Web.Caching;


namespace FilterAppWeb.Controllers
{
    public class HomeController : Controller
    {      
        private FilterAppViewModel FilterAppViewModel = new FilterAppViewModel();     

        long interval = 30000; //30 секунд
        static object synclock = new object();

        public async Task<ActionResult> Index()
        {
            string id = "";
           
            try
            {
                var tempSignedayload = TempData["ParentUrl"];


                HttpCookie userCookie = Request.Cookies["UserData"];
                if (userCookie != null)
                {
                    id = userCookie["StoreId"];
                    FilterAppViewModel.IsInStore = true;
                }              
                 
                if (id == "") return View(FilterAppViewModel);

                var db = new FurnitureDatabase.FDatabase();

                FilterAppViewModel.StoreId = id;
                FilterAppViewModel.BigcommerceSetting = await db.GetFilterAppSettingByStoreId(Utils.CleanStoreId(id));

                FilterAppViewModel.WasInstalled = FilterAppViewModel.BigcommerceSetting.LastSync != null;

                FilterAppViewModel.WebDavUser = FilterAppViewModel.BigcommerceSetting.WebDavUser;
                FilterAppViewModel.WebDavPath = FilterAppViewModel.BigcommerceSetting.WebDavPath;
                FilterAppViewModel.WebDavToken = FilterAppViewModel.BigcommerceSetting.WebDavToken; 

                Orange5ServiceAPI api = new Orange5ServiceAPI();
                FilterAppViewModel.WasStarted = await api.GetStatusFilter(id);

                if (FilterAppViewModel.BigcommerceSetting.CurrentStatus == null) { 
                    ViewBag.Message = ""; 
                    return View(FilterAppViewModel);  
                }

                if (!FilterAppViewModel.WasStarted && FilterAppViewModel.WasInstalled)
                {
                    FilterAppViewModel filterAppViewModelLoaded = new FilterAppViewModel();
                    using (StreamReader r = new StreamReader(SSettings.BigcommerceProductJsonPath + FilterAppViewModel.StoreId + "\\settings.json"))
                    {
                        string json2 = r.ReadToEnd();
                        FilterSettings filterSettings = JsonConvert.DeserializeObject<FilterSettings>(json2);
                        FilterAppViewModel.FilterSettings = filterSettings;

                        //  FilterAppViewModel.WasInstalled = true;
                        GenerateSettings(FilterAppViewModel);
                    }

                    // FilterAppViewModel.WasInstalled = true;
                    ViewBag.Message = "Synchronized";
                   
                }
                else
                {
                    Response.Headers.Add("Refresh", "10");
                    ViewBag.Message = "Synchronizing...";
                }
                return View(FilterAppViewModel);
            }
            catch (Exception ex)
            {
                System.IO.File.WriteAllText(SSettings.LogError, ex.Message);
                ViewBag.Message = ex.Message;
                Utils.AddLog("Auth", ex.ToString(), NLog.LogLevel.Error);
                return Redirect("/home/index/");
            }          
        }

        [HttpPost]
        public async Task<ActionResult> Index(FilterAppViewModel model, CheckBoxViewModel[] FiltersViewModels, CheckBoxViewModel[] RangesViewModels)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    HttpCookie userCookie = Request.Cookies["UserData"];
                    if (userCookie != null)
                    {                       
                        FilterAppViewModel.IsInStore = true;
                    }

                    var tempSignedayload = TempData["ParentUrl"];

                    if (!WebDavClient.CreateDirectory(model.WebDavPath, "/content/OrangeFilters", model.WebDavUser, model.WebDavToken))
                    {
                        return RedirectToAction("Index");
                    }

                    var url = Request.Url;
                    var db = new FurnitureDatabase.FDatabase();

                    FilterAppViewModel.BigcommerceSetting = await db.GetFilterAppSettingByStoreId(model.StoreId);

                    FilterAppViewModel.BigcommerceSetting.WebDavPath = model.WebDavPath;
                    FilterAppViewModel.BigcommerceSetting.WebDavUser = model.WebDavUser;
                    FilterAppViewModel.BigcommerceSetting.WebDavToken = model.WebDavToken;                    

                    await db.UpdateFilterAppSettings(FilterAppViewModel.BigcommerceSetting);


                    var fileSettings = SSettings.BigcommerceProductJsonPath + FilterAppViewModel.BigcommerceSetting.StoreId + "\\settings.json";

                    if (System.IO.File.Exists(fileSettings))
                    {
                        GenerateSettings(model);
                        FilterAppViewModel.FilterSettings.On = model.FilterSettings.On;
                        FilterAppViewModel.FilterSettings.SortingValue = model.FilterSettings.SortingValue;

                        var json = JsonConvert.SerializeObject(FilterAppViewModel.FilterSettings);

                        System.IO.File.WriteAllText(fileSettings, json);

                        try
                        {
                            WebDavClient.UploadFile(FilterAppViewModel.BigcommerceSetting.WebDavPath + "/content/OrangeFilters/Category/settings.json",
                                      fileSettings,
                                      FilterAppViewModel.BigcommerceSetting.WebDavUser,
                                      FilterAppViewModel.BigcommerceSetting.WebDavToken);
                        }
                        catch (Exception ex)
                        {
                            Utils.AddLog("Auth", ex.Message.ToString(), NLog.LogLevel.Error);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Utils.AddLog("Auth", ex.ToString(), NLog.LogLevel.Error);
                    ViewBag.Message = ex.Message.ToString().Replace("Invalid URI: The format of the URI could not be determined.", "WebDAV path is incorrect.")
                        .Replace("The remote server returned an error: (401) Unauthorized.", "WebDav Login or Password is incorrect.");
                    return View(FilterAppViewModel);
                }
            }

            return RedirectToAction("Index");
        }      

        private void GenerateSettings(FilterAppViewModel filterAppViewModelLoaded)
        {
            FilterAppViewModel.WebDavPath = filterAppViewModelLoaded.WebDavPath;
            FilterAppViewModel.WebDavUser = filterAppViewModelLoaded.WebDavUser;
            FilterAppViewModel.WebDavToken = filterAppViewModelLoaded.WebDavToken;

            if (filterAppViewModelLoaded.StoreId != null)
            {
                using (StreamReader r = new StreamReader(SSettings.BigcommerceProductJsonPath + filterAppViewModelLoaded.StoreId + "\\settings.json"))
                {
                    string json2 = r.ReadToEnd();
                    FilterSettings filterSettings = JsonConvert.DeserializeObject<FilterSettings>(json2);
                    FilterAppViewModel.FilterSettings = filterSettings;
                }
            }

            if (filterAppViewModelLoaded.FilterSettings.FiltersViewModels != null)
            {
                for (int i = 0; i < filterAppViewModelLoaded.FilterSettings.FiltersViewModels.Count; i++)
                {
                    FilterAppViewModel.FilterSettings.FiltersViewModels[i].IsChecked = filterAppViewModelLoaded.FilterSettings.FiltersViewModels[i].IsChecked;
                }
            }

            for (int i = 0; i < filterAppViewModelLoaded.FilterSettings.RangesViewModels.Count; i++)
            {
                FilterAppViewModel.FilterSettings.RangesViewModels[i].IsChecked = filterAppViewModelLoaded.FilterSettings.RangesViewModels[i].IsChecked;
            }

            foreach (var retingItem in FilterAppViewModel.FilterSettings.RatingList)
            {
                if (retingItem.Value == filterAppViewModelLoaded.FilterSettings.SortingValue)
                {
                    retingItem.Selected = true;
                }
            }         
        }

        public async Task<ActionResult> Auth()
        {
            LogRequest(HttpContext);
            try
            {
                var qry = HttpContext.Request.QueryString;
                string s = "";
               
                HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "https://login.bigcommerce.com/oauth2/token");
                Dictionary<string, string> body = new Dictionary<string, string>()
                {
                {"client_id", SSettings.BigCommerceAppId},
                {"client_secret", SSettings.BigCommerceAppSecretId },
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

                // The success body holds access_token, so only a failure body (error text) is logged.
                System.IO.File.WriteAllText(SSettings.LogUrl, response.IsSuccessStatusCode ? "oauth token exchange ok" : content);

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
                            bigcommerceSetting.ClientId = SSettings.BigCommerceAppId;
                            bigcommerceSetting.UserId = oauthResponse.user.id.ToString();
                            bigcommerceSetting.UserEmail = oauthResponse.user.email;
                            bigcommerceSetting.AccessToken = oauthResponse.access_token;
                            bigcommerceSetting.StoreId = Utils.CleanStoreId(oauthResponse.context);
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

                            s = string.Format("installed: email: {0}, store_hash: {1}", oauthResponse.user.email, oauthResponse.context);



                            string emailBody = @"FiltersApp was installed on the site https://store-" + bigcommerceSetting.StoreId + ".mybigcommerce.com/ by clinet with email " +
                                bigcommerceSetting.UserEmail;

                                 System.IO.File.AppendAllText(SSettings.LogUrl, "\\r\\n add to db");
                                         await Mailer.SendEmailAsync("FiltersApp was installed on the new site", 
                                             emailBody, SSettings.SendEmailNotificationEmails,
                                                 from: SSettings.SmtpSectionMail.From,
                                                 port: SSettings.SmtpSectionMail.Network.Port,
                                                 enableSSL: SSettings.SmtpSectionMail.Network.EnableSsl,
                                                 sendEmailNotification: SSettings.SendEmailNotification,
                                                 smtpUser: SSettings.SmtpSectionMail.Network.UserName,
                                                 smtpPwd: SSettings.SmtpSectionMail.Network.Password,
                                                 smtpserver: SSettings.SmtpSectionMail.Network.Host
                                             );

                            System.IO.File.WriteAllText(SSettings.LogUrl, s);

                            HttpCookie userCookie = new HttpCookie("UserData");
                            userCookie["StoreId"] = bigcommerceSetting.StoreId;
                            userCookie.Expires = DateTime.Now.AddHours(2);
                            Response.Cookies.Add(userCookie);


                            return Redirect("/home/index/");
                        }
                    }
                    return Redirect("/");
                }
            }
            catch (Exception ex)
            {
                System.IO.File.WriteAllText(SSettings.LogError, ex.Message);
                Utils.AddLog("Auth", ex.ToString(), NLog.LogLevel.Error);
            }

            return View();
        }


        private string GetStoreId(string signed_payload)
        {
            string storyId = "";

            VerifiedSignedRequest verifiedSignedRequest = CryptoHelper.VerifySignedRequest(signed_payload, SSettings.BigCommerceAppSecretId);
            if (verifiedSignedRequest != null)
            {
                return Utils.CleanStoreId(verifiedSignedRequest.context);
            }

            return storyId;
        }

        public ActionResult Load(string signed_payload)
        {
            string signedPayload = signed_payload;
            string storeId = "";

            TempData["ParentUrl"] = signed_payload;

            if (signedPayload.Length > 0)
            {
                try
                {
                    VerifiedSignedRequest verifiedSignedRequest = CryptoHelper.VerifySignedRequest(signedPayload, SSettings.BigCommerceAppSecretId);
                    if (verifiedSignedRequest != null)
                    {
                        System.IO.File.WriteAllText(SSettings.LogUrl, verifiedSignedRequest.user.email);
                        HttpContext.Session["user_id"] = verifiedSignedRequest.user.id;
                        HttpContext.Session["user_email"] = verifiedSignedRequest.user.email;
                        HttpContext.Session["owner_id"] = verifiedSignedRequest.owner.id;
                        HttpContext.Session["owner_email"] = verifiedSignedRequest.owner.email;
                        HttpContext.Session["store_hash"] = storeId = Utils.CleanStoreId(verifiedSignedRequest.context);

                        string sessionId = HttpContext.Session.SessionID;
                        HttpContext.Cache.Insert(sessionId, storeId, null, DateTime.Now.AddHours(1), Cache.NoSlidingExpiration);

                        HttpCookie userCookie = new HttpCookie("UserData");

                        userCookie["StoreId"] = storeId;
                        userCookie.Expires = DateTime.Now.AddHours(2);
                        Response.Cookies.Add(userCookie);

                        //var filters = GetFilters();
                        // var json = JsonConvert.SerializeObject(filters);

                        //  System.IO.File.WriteAllText(pathFile, json);
                    }
                    else
                    {
                        return Error("The signed request from BigCommerce could not be validated.");
                    }
                }
                catch(Exception ex)
                {
                    Utils.AddLog("Auth", ex.ToString(), NLog.LogLevel.Error);
                }
            }
            else
            {
                return Error("The signed request from BigCommerce was empty.");
            }

             return Redirect("/home/index/");
        }

        public async Task UnInstall(string signed_payload)
        {
            string storeId = ""; 
            string signedPayload = signed_payload;

            try
            {
                VerifiedSignedRequest verifiedSignedRequest = CryptoHelper.VerifySignedRequest(signedPayload, SSettings.BigCommerceAppSecretId);
                if (verifiedSignedRequest != null)
                {

                    Utils.AddLog("Start UnInstall", storeId, NLog.LogLevel.Info);
                    FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                   
                    storeId = Utils.CleanStoreId(verifiedSignedRequest.context);

                    var settings = await db.GetFilterAppSettingByStoreId(Utils.CleanStoreId(storeId));
                    var bcapi = new BcApi(
                   settings.ClientId,
                   storeId,
                   settings.AccessToken,
                   30000,
                    new Action(() =>
                    {
                       
                    }));

                    try
                    {
                        _ = bcapi.DeleteScript("OrangeFilter");
                    }
                    catch(Exception ex)
                    {
                        Utils.AddLog("UnInstall", ex.Message, NLog.LogLevel.Error);
                    }


                    _ = db.DeleteFilterAppSettings(storeId);
                    Utils.AddLog("UnInstall", storeId, NLog.LogLevel.Info);
                }
            }
            catch(Exception ex)
            {
                System.IO.File.WriteAllText(SSettings.LogError, ex.Message);
                Utils.AddLog("UnInstall", ex.ToString(), NLog.LogLevel.Error);
            }
        }

        public async Task<ActionResult> Start(string id)
        {
            var db = new FurnitureDatabase.FDatabase();
            var settings = await db.GetFilterAppSettingByStoreId(Utils.CleanStoreId(id));
            settings.CurrentStatus = "sync";
            await db.UpdateFilterAppSettings(settings);

            // WebDavClient.CreateDirectory("https://orange5.mybigcommerce.com/dav/content", "OrangeFilters", "usicov@gmail.com", "c5a01edb539d572c0610a879a4fbd7394bf70525");

            try
            {  
                Orange5ServiceAPI api = new Orange5ServiceAPI();
                string result = await api.RunFilter(id, SSettings.SecretKeyToRunFurnitureService);             

                System.IO.File.AppendAllText(SSettings.LogError, "Synchronizing...");
                System.IO.File.AppendAllText(SSettings.LogError, result);
              //  System.IO.File.AppendAllText(SSettings.LogError, HttpContext.Session["WasStarted"].ToString());
            }
            catch (Exception ex)
            {
                System.IO.File.AppendAllText(SSettings.LogError, ex.Message);
                ViewBag.Message = "There is an error.";
                return View();
            }

            return Redirect("/home/index/");
        }  

        private ActionResult Error(string message = "Internal Application Error")
        {
            Response.StatusCode = (int)HttpStatusCode.BadRequest;
            return Content("<h4>An issue has occurred:</h4> <p>" + message + "</p> <a href='https://filterapp.orange5.com/'>Go back to home</a>", "text/html");
        }


        private void LogRequest(HttpContextBase context)
        {
            var requestContent = new StringBuilder();
            var request = context.Request;

            requestContent.AppendLine($"\r\n{request.HttpMethod.ToUpper()} {request.RawUrl}");

            requestContent.AppendLine("--headers");

            foreach (var key in request.Headers.AllKeys)
            {
                requestContent.AppendLine($"{key}:{request.Headers[key]}");
            }

            requestContent.AppendLine("--form headers");

            foreach (var key in request.Form.AllKeys)
            {
                requestContent.AppendLine($"{key}:{request.Form[key]}");
            }

            if (request.InputStream != null && request.InputStream.Length > 0)
            {
                requestContent.AppendLine("-- body");
                using (var reader = new System.IO.StreamReader(request.InputStream))
                {
                    var requestBody = reader.ReadToEnd();
                    requestContent.AppendLine(requestBody);
                }
            }

            Utils.AddLog("LogRequest", requestContent.ToString(), NLog.LogLevel.Info);
        }
    }
}