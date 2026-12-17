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

        private static readonly InstallNotifier InstallNotifier =
            new InstallNotifier(log: m => Utils.AddLog("Auth", m, NLog.LogLevel.Warn));

        // The app has no daily run: tokens live 12 months and are renewed when less than 30 days remain.
        private static readonly FurnitureService.Filter.StorefrontTokenService TokenService =
            new FurnitureService.Filter.StorefrontTokenService(
                m => { try { Utils.AddLog("Token", m, NLog.LogLevel.Warn); } catch { } },
                lifetime: FurnitureService.Filter.TokenLifetime.App);

        private static readonly FurnitureService.Filter.FilterConfigPublisher ConfigPublisher =
            new FurnitureService.Filter.FilterConfigPublisher();

        // Admin events for the analytics (openspec/changes/filter-analytics, design decision 23). Sent in the background: the admin
        // works the same when the ingest is slow, down or not configured.
        private static readonly AdminTracker AdminTracker = new AdminTracker(SSettings.AnalyticsEndpoint, SSettings.AnalyticsAdminKey,
            log: m => { try { Utils.AddLog("Analytics", m, NLog.LogLevel.Warn); } catch { } });

        // The store's own domain (what its pages send as Origin) changes rarely; one BigCommerce call per store every few hours.
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Tuple<string, DateTime>> StoreDomains =
            new System.Collections.Concurrent.ConcurrentDictionary<string, Tuple<string, DateTime>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Builds and sends admin events off the request thread. <paramref name="build"/> gets the store's shop block (domain and the
        /// analytics settings of its settings.json as they are now), or null when the domain is not known. Never throws.
        /// </summary>
        private static void TrackAdmin(BigcommerceSetting setting, Func<Newtonsoft.Json.Linq.JObject, IEnumerable<Newtonsoft.Json.Linq.JObject>> build)
        {
            if (!AdminTracker.Enabled || setting == null || string.IsNullOrEmpty(setting.StoreId)) return;
            Task.Run(async () =>
            {
                try
                {
                    var events = build(AdminShop(setting));
                    if (events != null) await AdminTracker.Send(events).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    LogError("TrackAdmin", ex);
                }
            });
        }

        private static Newtonsoft.Json.Linq.JObject AdminShop(BigcommerceSetting setting)
        {
            var domain = StoreDomain(setting);
            if (domain == null) return null;
            FilterSettings settings = null;
            var path = SSettings.BigcommerceProductJsonPath + setting.StoreId + "\\settings.json";
            if (System.IO.File.Exists(path)) settings = JsonConvert.DeserializeObject<FilterSettings>(System.IO.File.ReadAllText(path));
            return AdminEvents.Shop(domain, settings == null ? AnalyticsModes.Off : settings.CurrentAnalyticsMode(),
                settings == null ? null : settings.AnalyticsKey, settings == null ? null : settings.AnalyticsSample);
        }

        private static string StoreDomain(BigcommerceSetting setting)
        {
            Tuple<string, DateTime> cached;
            if (StoreDomains.TryGetValue(setting.StoreId, out cached) && cached.Item2 > DateTime.UtcNow) return cached.Item1;
            if (string.IsNullOrEmpty(setting.AccessToken)) return null;
            try
            {
                var store = new BcApi(setting.ClientId, setting.StoreId, setting.AccessToken, 10000).StoreGet();
                var domain = store == null ? null : (store.secure_url ?? "").Trim();
                if (string.IsNullOrEmpty(domain)) return null;
                StoreDomains[setting.StoreId] = Tuple.Create(domain, DateTime.UtcNow.AddHours(6));
                return domain;
            }
            catch (Exception ex)
            {
                // no domain: the event still goes for a store the ingest knows, an unknown store is refused (404, logged)
                LogError("StoreDomain", ex);
                return null;
            }
        }

        private string AdminUser()
        {
            try { return Convert.ToString(Session == null ? null : Session["user_id"]); } catch { return null; }
        }

        /// <summary>
        /// Writes the store's settings and token to its page (Script Manager tags). Does nothing until a script
        /// version is configured. Tags are created only when <paramref name="createIfMissing"/> is set (install or the
        /// explicit migration): on a store still using the old script a plain save must not add a second client.
        /// Never throws; a failed publish is logged and the next save or token renewal tries again.
        /// </summary>
        private static void PublishConfig(BigcommerceSetting setting, bool createIfMissing)
        {
            try
            {
                if (setting == null || string.IsNullOrEmpty(setting.StoreId) || string.IsNullOrEmpty(setting.AccessToken)) return;
                var baseUrl = SSettings.FilterScriptBaseUrl;
                var version = SSettings.FilterScriptVersion;
                if (baseUrl == "" || version == "") return;

                var path = SSettings.BigcommerceProductJsonPath + setting.StoreId + "\\settings.json";
                if (!System.IO.File.Exists(path)) return;
                var filterSettings = JsonConvert.DeserializeObject<FilterSettings>(System.IO.File.ReadAllText(path));
                if (filterSettings == null) return;

                var api = new BcApi(setting.ClientId, setting.StoreId, setting.AccessToken, 30000);
                ConfigPublisher.Publish(api, filterSettings, version,
                    FurnitureService.Filter.FilterConfigPublisher.ScriptUrl(baseUrl, version), createIfMissing,
                    analyticsEndpoint: SSettings.AnalyticsEndpoint);
            }
            catch (Exception ex)
            {
                LogError("PublishConfig", ex);
            }
        }

        /// <summary>
        /// Gives a newly installed store its first settings file (defaults, filters off). An existing file is never
        /// touched, so a reinstall keeps the merchant's choices. Never throws.
        /// </summary>
        private static void EnsureInitialSettings(string storeId)
        {
            try
            {
                if (string.IsNullOrEmpty(storeId)) return;
                var path = SSettings.BigcommerceProductJsonPath + storeId + "\\settings.json";
                if (System.IO.File.Exists(path)) return;

                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                System.IO.File.WriteAllText(path, JsonConvert.SerializeObject(FilterSettings.ForNewStore(storeId)));
            }
            catch (Exception ex)
            {
                LogError("EnsureInitialSettings", ex);
            }
        }

        private const string MissingScopeMessage =
            "The filters need additional permissions in your store. Please remove the app and install it again " +
            "from your BigCommerce control panel, then approve the requested permissions.";

        /// <summary>
        /// Makes sure the store has a valid Storefront token in its settings file. Returns a message for the
        /// merchant when the app lacks the permission to issue one, otherwise null. Never throws.
        /// </summary>
        private static string EnsureStorefrontToken(BigcommerceSetting setting)
        {
            try
            {
                if (setting == null || string.IsNullOrEmpty(setting.StoreId) || string.IsNullOrEmpty(setting.AccessToken))
                {
                    return null;
                }

                var api = new BcApi(setting.ClientId, setting.StoreId, setting.AccessToken, 30000);
                var path = SSettings.BigcommerceProductJsonPath + setting.StoreId + "\\settings.json";
                var outcome = TokenService.EnsureTokenInFile(api, setting.StoreId, path);
                if (outcome == FurnitureService.Filter.StorefrontTokenOutcome.MissingScope)
                {
                    TrackAdmin(setting, shop => new[] { AdminEvents.TokenProblem(setting.StoreId, "missing_scope", shop) });
                }
                if (outcome == FurnitureService.Filter.StorefrontTokenOutcome.Issued)
                {
                    // The page must carry the new token; existing tags are updated, none are created here.
                    PublishConfig(setting, createIfMissing: false);
                }
                return outcome == FurnitureService.Filter.StorefrontTokenOutcome.MissingScope ? MissingScopeMessage : null;
            }
            catch (Exception ex)
            {
                LogError("EnsureStorefrontToken", ex);
                TrackAdmin(setting, shop => new[] { AdminEvents.TokenProblem(setting.StoreId, ex.GetType().Name, shop) });
                return null;
            }
        }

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

                if (FilterAppViewModel.BigcommerceSetting == null)
                {
                    return ErrorPage("The app is not installed on this store. Please install it again from your BigCommerce control panel.",
                        HttpStatusCode.NotFound);
                }


                // The page depends only on the database and the settings file, never on the update service:
                // whether settings can be shown is decided by the file, not by a status the service writes.
                var settingsPath = SSettings.BigcommerceProductJsonPath + FilterAppViewModel.StoreId + "\\settings.json";

                // Opening the app issues or renews the Storefront token when needed.
                var tokenMessage = EnsureStorefrontToken(FilterAppViewModel.BigcommerceSetting) ?? TempData["TokenMessage"] as string;

                FilterAppViewModel.WasInstalled = System.IO.File.Exists(settingsPath);

                if (FilterAppViewModel.WasInstalled)
                {
                    using (StreamReader r = new StreamReader(settingsPath))
                    {
                        string json2 = r.ReadToEnd();
                        FilterSettings filterSettings = JsonConvert.DeserializeObject<FilterSettings>(json2);
                        FilterAppViewModel.FilterSettings = filterSettings;

                        GenerateSettings(FilterAppViewModel);
                    }
                }
                else
                {
                    ViewBag.Message = "The filter settings are not ready yet.";
                }

                if (!string.IsNullOrEmpty(tokenMessage))
                {
                    ViewBag.Message = tokenMessage;
                }

                var user = AdminUser();
                var ready = FilterAppViewModel.WasInstalled;
                var openedStore = FilterAppViewModel.BigcommerceSetting.StoreId;
                TrackAdmin(FilterAppViewModel.BigcommerceSetting, shop => AdminEvents.Opened(openedStore, user, ready, shop));

                return View(FilterAppViewModel);
            }
            catch (Exception ex)
            {
                // Show the error instead of redirecting to this same page, which looped the browser.
                LogError("Index", ex);
                return ErrorPage("The app could not be opened. Please try again later or contact support.", HttpStatusCode.InternalServerError);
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

                    var url = Request.Url;
                    var db = new FurnitureDatabase.FDatabase();

                    FilterAppViewModel.BigcommerceSetting = await db.GetFilterAppSettingByStoreId(model.StoreId);


                    var fileSettings = SSettings.BigcommerceProductJsonPath + FilterAppViewModel.BigcommerceSetting.StoreId + "\\settings.json";

                    if (System.IO.File.Exists(fileSettings))
                    {
                        GenerateSettings(model);
                        FilterAppViewModel.FilterSettings.On = model.FilterSettings.On;
                        FilterAppViewModel.FilterSettings.SortingValue = model.FilterSettings.SortingValue;
                        FilterAppViewModel.FilterSettings.SearchSynonyms = model.FilterSettings.SearchSynonyms;
                        // A missing or unknown value keeps the mode; a store that starts collecting gets its ingest key here.
                        FilterAppViewModel.FilterSettings.ApplyAnalyticsMode(model.FilterSettings.AnalyticsMode);

                        // Synonyms over the limits: the form comes back with what the merchant typed and the reason; nothing is saved or published.
                        List<List<string>> synonymGroups;
                        string synonymsError;
                        if (!SearchSynonymParser.TryParse(model.FilterSettings.SearchSynonyms, out synonymGroups, out synonymsError))
                        {
                            FilterAppViewModel.StoreId = model.StoreId;
                            FilterAppViewModel.WasInstalled = true;
                            ViewBag.Message = "The settings were not saved.";
                            ViewBag.SynonymsError = synonymsError;
                            var failedUser = AdminUser();
                            TrackAdmin(FilterAppViewModel.BigcommerceSetting,
                                shop => new[] { AdminEvents.SaveFailed(FilterAppViewModel.BigcommerceSetting.StoreId, failedUser, "synonyms", shop) });
                            return View(FilterAppViewModel);
                        }

                        var json = JsonConvert.SerializeObject(FilterAppViewModel.FilterSettings);
                        var previous = System.IO.File.ReadAllText(fileSettings);

                        System.IO.File.WriteAllText(fileSettings, json);

                        var savedUser = AdminUser();
                        var savedStore = FilterAppViewModel.BigcommerceSetting.StoreId;
                        TrackAdmin(FilterAppViewModel.BigcommerceSetting, shop => AdminEvents.Saved(savedStore, savedUser, previous, json, shop));

                        // The page gets the new settings and the token the file already holds.
                        PublishConfig(FilterAppViewModel.BigcommerceSetting, createIfMissing: false);
                    }
                }
                catch (Exception ex)
                {
                    Utils.AddLog("Auth", ex.ToString(), NLog.LogLevel.Error);
                    ViewBag.Message = "The settings could not be saved. Please try again later.";
                    var errorUser = AdminUser();
                    var errorSetting = FilterAppViewModel.BigcommerceSetting;
                    if (errorSetting != null)
                        TrackAdmin(errorSetting, shop => new[] { AdminEvents.SaveFailed(errorSetting.StoreId, errorUser, "exception", shop) });
                    return View(FilterAppViewModel);
                }
            }

            return RedirectToAction("Index");
        }      

        private void GenerateSettings(FilterAppViewModel filterAppViewModelLoaded)
        {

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
                            bigcommerceSettingsList.Clear();

                            bigcommerceSettingsList.Add(bigcommerceSetting);
                            SSettings.BigcommerceSettings = bigcommerceSettingsList;

                            // adding setting to the database
                            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                            var upsert = await db.AddFilterAppSettings(
                                Guid.NewGuid(), "", "", bigcommerceSetting.ClientId, bigcommerceSetting.StoreId, bigcommerceSetting.AccessToken,
                                "", "", "",
                                bigcommerceSetting.UserId, bigcommerceSetting.UserEmail, false, false, "", "");

                            // A new store has no settings file yet (the generator used to write it): create the defaults.
                            EnsureInitialSettings(bigcommerceSetting.StoreId);

                            // Issue the Storefront token right at install; a missing scope is shown to the merchant on the next page.
                            TempData["TokenMessage"] = EnsureStorefrontToken(bigcommerceSetting);

                            // Install is the one place that creates the page tags (when a script version is configured).
                            PublishConfig(bigcommerceSetting, createIfMissing: true);

                            // The ingest learns the store, its domain and its key here, so the store's pages are counted at once.
                            TrackAdmin(bigcommerceSetting, shop => new[] { AdminEvents.Installed(bigcommerceSetting.StoreId, bigcommerceSetting.UserId, shop) });

                            s = string.Format("installed: email: {0}, store_hash: {1}", oauthResponse.user.email, oauthResponse.context);



                            string emailBody = @"FiltersApp was installed on the site https://store-" + bigcommerceSetting.StoreId + ".mybigcommerce.com/ by clinet with email " +
                                bigcommerceSetting.UserEmail;

                                 System.IO.File.AppendAllText(SSettings.LogUrl, "\\r\\n add to db");
                            // One email per install: not for a repeated callback with the same token, not twice within 10 minutes.
                            await InstallNotifier.NotifyAsync(bigcommerceSetting.StoreId, upsert, () =>
                                Mailer.SendEmailAsync("FiltersApp was installed on the new site",
                                    emailBody, SSettings.SendEmailNotificationEmails,
                                    from: SSettings.SmtpSectionMail.From,
                                    port: SSettings.SmtpSectionMail.Network.Port,
                                    enableSSL: SSettings.SmtpSectionMail.Network.EnableSsl,
                                    sendEmailNotification: SSettings.SendEmailNotification,
                                    smtpUser: SSettings.SmtpSectionMail.Network.UserName,
                                    smtpPwd: SSettings.SmtpSectionMail.Network.Password,
                                    smtpserver: SSettings.SmtpSectionMail.Network.Host
                                ));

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


        /// <summary>
        /// The settings form was changed and its tab closed without saving (the form's beacon, task 4.4). The store comes from the
        /// app's own cookie, as for the form itself; the request carries nothing else. Always answers 204.
        /// </summary>
        [HttpPost]
        public async Task<ActionResult> LeftUnsaved()
        {
            try
            {
                var cookie = Request.Cookies["UserData"];
                var store = cookie == null ? "" : cookie["StoreId"];
                if (!string.IsNullOrEmpty(store) && AdminTracker.Enabled)
                {
                    var setting = await new FurnitureDatabase.FDatabase().GetFilterAppSettingByStoreId(Utils.CleanStoreId(store));
                    var user = AdminUser();
                    if (setting != null) TrackAdmin(setting, shop => new[] { AdminEvents.LeftUnsaved(setting.StoreId, user, shop) });
                }
            }
            catch (Exception ex)
            {
                LogError("LeftUnsaved", ex);
            }

            return new HttpStatusCodeResult(HttpStatusCode.NoContent);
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

                    var settings = await db.GetFilterAppSettingByStoreId(storeId);

                    // Remove the page tags first (the settings and token live there), then the store record.
                    // A failing tag removal is logged and must not keep the record: the app is gone either way.
                    if (settings != null && !string.IsNullOrEmpty(settings.AccessToken))
                    {
                        try
                        {
                            var bcapi = new BcApi(settings.ClientId, storeId, settings.AccessToken, 30000);
                            var removed = FurnitureService.Filter.FilterConfigPublisher.RemoveTags(bcapi);
                            Utils.AddLog("UnInstall", "tags removed: " + string.Join(",", removed), NLog.LogLevel.Info);
                        }
                        catch (Exception ex)
                        {
                            Utils.AddLog("UnInstall", ex.Message, NLog.LogLevel.Error);
                        }
                    }

                    await db.DeleteFilterAppSettings(storeId);
                    Utils.AddLog("UnInstall", storeId, NLog.LogLevel.Info);

                    // The ingest stops taking the store's events and deletes its data after the retention period (design, decision 12).
                    await AdminTracker.SendAsync(AdminEvents.Uninstalled(storeId));
                }
            }
            catch(Exception ex)
            {
                System.IO.File.WriteAllText(SSettings.LogError, ex.Message);
                Utils.AddLog("UnInstall", ex.ToString(), NLog.LogLevel.Error);
            }
        }

        private ActionResult Error(string message = "Internal Application Error")
        {
            return ErrorPage(message, HttpStatusCode.BadRequest);
        }

        /// <summary>Shows a message page. Never redirects, so an error cannot send the browser into a loop.</summary>
        private ActionResult ErrorPage(string message, HttpStatusCode status)
        {
            Response.StatusCode = (int)status;
            return Content("<h4>An issue has occurred:</h4> <p>" + HttpUtility.HtmlEncode(message) + "</p> <a href='https://filterapp.orange5.com/'>Go back to home</a>", "text/html");
        }

        /// <summary>Logging must never be the thing that fails inside a catch block.</summary>
        private static void LogError(string source, Exception ex)
        {
            try { Utils.AddLog(source, ex.ToString(), NLog.LogLevel.Error); } catch { }
            try { System.IO.File.WriteAllText(SSettings.LogError, ex.Message); } catch { }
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