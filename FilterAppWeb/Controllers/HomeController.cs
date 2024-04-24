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

namespace FilterAppWeb.Controllers
{

    public class HomeController : Controller
    {
      
        private FilterAppViewModel FilterAppViewModel = new FilterAppViewModel();
        private string fileName = "vxysi4y4gosettings.json";
        private string path = "vxysi4y4gosettings.json";


        long interval = 30000; //30 секунд
        static object synclock = new object();

        public async Task<ActionResult> Index(string id)
        {
            try
            {
                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                db.GetListMapCategoryDTO();

                if (id == null) return View(FilterAppViewModel);

                string domainName = "orange5";

                List<DomainsInfo> domains = new List<DomainsInfo>();
                Orange5ServiceAPI api = new Orange5ServiceAPI();
                FilterAppViewModel.WasInstalled = true;

                FilterAppViewModel.StoreId = id;
              
                FilterAppViewModel.BigcommerceSetting = await db.GetFilterAppSettingByStoreIdAsync(Utils.CleanStoreId(id));

                FilterAppViewModel.WebDavUser = FilterAppViewModel.BigcommerceSetting.WebDavUser;
                FilterAppViewModel.WebDavPath = FilterAppViewModel.BigcommerceSetting.WebDavPath;               
                FilterAppViewModel.WebDavToken = FilterAppViewModel.BigcommerceSetting.WebDavToken;

                FilterAppViewModel filterAppViewModelLoaded = new FilterAppViewModel();
                using (StreamReader r = new StreamReader(SSettings.BigcommerceFiltersSettingsPath + FilterAppViewModel.StoreId + "settings.json"))
                {
                    string json2 = r.ReadToEnd();
                    FilterSettings filterSettings = JsonConvert.DeserializeObject<FilterSettings>(json2);
                    FilterAppViewModel.FilterSettings = filterSettings;

                    FilterAppViewModel.WasInstalled = true;
                    GenerateSettings(FilterAppViewModel);

                }

                FilterAppViewModel.WasInstalled = true;
                ViewBag.Message = "Synchronized";/*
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
            catch (Exception ex)
            {
                System.IO.File.WriteAllText(SSettings.LogError, ex.Message);
                ViewBag.Message = ex.Message;
            }

            return View(FilterAppViewModel);
        }


        [HttpPost]
        public async Task<ActionResult> Index(FilterAppViewModel model, CheckBoxViewModel[] FiltersViewModels, CheckBoxViewModel[] RangesViewModels)
        {
            if (ModelState.IsValid)
            {

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

                db.GetBrandsListDirect();
                FilterAppViewModel.BigcommerceSetting = await db.GetFilterAppSettingByStoreIdAsync(model.StoreId);

                FilterAppViewModel.BigcommerceSetting.WebDavPath = model.WebDavPath;
                FilterAppViewModel.BigcommerceSetting.WebDavUser = model.WebDavUser;
                FilterAppViewModel.BigcommerceSetting.WebDavToken = model.WebDavToken;


                await db.UpdateFilterAppSettings(FilterAppViewModel.BigcommerceSetting);

                GenerateSettings(model);
                FilterAppViewModel.FilterSettings.On = model.FilterSettings.On;
                FilterAppViewModel.FilterSettings.SortingValue = model.FilterSettings.SortingValue;

                var json = JsonConvert.SerializeObject(FilterAppViewModel.FilterSettings);
                var fileSettings = SSettings.BigcommerceFiltersSettingsPath + model.StoreId + "settings.json";

                System.IO.File.WriteAllText(fileSettings, json);

                WebDavClient.UploadFile(FilterAppViewModel.BigcommerceSetting.WebDavPath + "/content/Filter/settings.json",
                          fileSettings,
                          FilterAppViewModel.BigcommerceSetting.WebDavUser,
                          FilterAppViewModel.BigcommerceSetting.WebDavToken);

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
                using (StreamReader r = new StreamReader(SSettings.BigcommerceFiltersSettingsPath + filterAppViewModelLoaded.StoreId + "settings.json"))
                {
                    string json2 = r.ReadToEnd();
                    FilterSettings filterSettings = JsonConvert.DeserializeObject<FilterSettings>(json2);
                    FilterAppViewModel.FilterSettings = filterSettings;
                }
            }          

            for (int i = 0; i < filterAppViewModelLoaded.FilterSettings.FiltersViewModels.Count; i++)
            {
                FilterAppViewModel.FilterSettings.FiltersViewModels[i].IsChecked = filterAppViewModelLoaded.FilterSettings.FiltersViewModels[i].IsChecked;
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

          /*  if (filterAppViewModelLoaded.SortingValue != null)
            {
                FilterAppViewModel.FilterSettings.SortingValue = filterAppViewModelLoaded.SortingValue;
            }*/
        }

        public async Task<ActionResult> Auth()
        {
            LogRequest(HttpContext);
            try
            {
                var qry = HttpContext.Request.QueryString;
                string s = "";

                System.IO.File.WriteAllText(SSettings.LogUrl, "start -" +  DateTime.Now.ToString());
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

                System.IO.File.WriteAllText(SSettings.LogUrl, content);

              //  if (response.IsSuccessStatusCode)
          //      {
               //     if (response.StatusCode == HttpStatusCode.OK)
               //     {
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

                            s = string.Format("access_token: {0} ,email: {1},store_hash: {2} ", oauthResponse.access_token, oauthResponse.user.email, oauthResponse.context);

                    
                            System.IO.File.AppendAllText(SSettings.LogUrl, "\\r\\n add to db");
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

                            return Redirect("/home/index/" + bigcommerceSetting.StoreId);
                        }
                //    }
                    return Redirect("/");
           //     }

                if (qry.HasKeys())
                {
                }
            }
            catch (Exception ex)
            {
                System.IO.File.WriteAllText(SSettings.LogError, ex.Message);
                Utils.AddLog("Auth", ex.ToString(), NLog.LogLevel.Error);
               
            }

            return View();
        }

        public ActionResult Load(string signed_payload)
        {
            string signedPayload = signed_payload;
            string storeId = "";

            if (signedPayload.Length > 0)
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
                    FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

               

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

             return Redirect("/home/index/" + storeId);
        }          

        public async Task<ActionResult> Start(FilterAppViewModel model)
        {

            WebDavClient.CreateDirectory("https://orange5.mybigcommerce.com/dav/content", "OrangeFilters", "usicov@gmail.com", "c5a01edb539d572c0610a879a4fbd7394bf70525");

            try
            {
            /*    FilterAppViewModel filterAppViewModelLoaded = new FilterAppViewModel();
                using (StreamReader r = new StreamReader(SSettings.BigcommerceSettingsAppPath))
                {
                    string json2 = r.ReadToEnd();
                    r.Close();
                    filterAppViewModelLoaded = JsonConvert.DeserializeObject<FilterAppViewModel>(json2);
                    filterAppViewModelLoaded.WasStarted = true;

                    var json = JsonConvert.SerializeObject(filterAppViewModelLoaded);
                    System.IO.File.WriteAllText(SSettings.BigcommerceSettingsAppPath, json);
                }*/

                System.IO.File.AppendAllText(SSettings.LogError, "Start");
                Orange5ServiceAPI api = new Orange5ServiceAPI();
                string result = await api.RunFilter(model.BigcommerceSetting.StoreId, SSettings.SecretKeyToRunFurnitureService);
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