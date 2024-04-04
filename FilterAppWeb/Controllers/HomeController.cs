using FurnitureService;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using FurnitureFilter;
using System.ComponentModel;
using ClientWeb.Code;
using FurnitureCommon;
using System.Threading;
using BigCommerceAPI;
using FurnitureService.BitcommerceThreme;
using FilterAppWeb.BitcommerceThreme;

namespace FilterAppWeb.Controllers
{
    
    public class FilterAppViewModel
    {
        public bool On { get; set; } = false;
        public bool WasInstalled { get; set; } = false;
        public bool WasStarted { get; set; } = false;
        public string SortingValue { get; set; }
        public string WebDavUser { get; set; } = "usicov@gmail.com";
        public string WebDavToken { get; set; } = "c5a01edb539d572c0610a879a4fbd7394bf70525";
        public string WebDavPath { get; set; } = "https://orange5.mybigcommerce.com/dav";
        public IList<CheckBoxViewModel> FiltersViewModels;
        public IList<CheckBoxViewModel> RangesViewModels;
        public IList<SelectListItem> RatingList;

        public FilterAppViewModel()
        {
            FiltersViewModels = new List<CheckBoxViewModel>();
            RangesViewModels  = new List<CheckBoxViewModel>();
            RatingList = new List<SelectListItem>();
        }    
    }

    public class CheckBoxViewModel
    {
        public int Id { get; set; }
        public string Text { get; set; }
        public bool IsChecked { get; set; }
    }
  

    public class HomeController : Controller
    {
        private string ClientId = "1ei6oftjr3e43lgognmaxl0ruiuyjm3";
        private string ClientSecret = "91d0aac5cc73bc19c5ec373a471af186c1661270724f6af4b4129762dee77d45";
        private string RedirectUri = "https://filterapp.orange5.com/home/auth";
        private FilterAppViewModel FilterAppViewModel = new FilterAppViewModel();

        static Timer timer;
        long interval = 30000; //30 секунд
        static object synclock = new object();

        public async Task<ActionResult> Index()
        {            
            try
            {
                string domainName = "orange5";

                List<DomainsInfo> domains = new List<DomainsInfo>();
                Orange5ServiceAPI api = new Orange5ServiceAPI();
                domains = await api.GetStatusFilter(domainName);

                bool wasStarted = false;
                using (StreamReader r = new StreamReader(SSettings.BigcommerceSettingsAppPath))
                {
                    string json2 = r.ReadToEnd();
                    FilterAppViewModel = JsonConvert.DeserializeObject<FilterAppViewModel>(json2);   
                }

                if (FilterAppViewModel.WasStarted)
                {                  
                    foreach (var domain in domains)
                    {                      
                        if (domain.Domain == domainName)
                        {
                            System.IO.File.AppendAllText(SSettings.LogError, domainName);
                            //    System.IO.File.AppendAllText(domainName, "Start");,,
                            if (domain.Status == "Not running")
                            {
                                System.IO.File.WriteAllText(SSettings.LogError, domain.Domain);
                                System.IO.File.WriteAllText(SSettings.LogError, domain.Status);

                                FilterAppViewModel filterAppViewModelLoaded = new FilterAppViewModel();
                                using (StreamReader r = new StreamReader(SSettings.BigcommerceSettingsAppPath))
                                {
                                    string json2 = r.ReadToEnd();
                                    filterAppViewModelLoaded = JsonConvert.DeserializeObject<FilterAppViewModel>(json2);
                                    filterAppViewModelLoaded.WasInstalled = true;

                                    GenerateSettings(filterAppViewModelLoaded,
                                        filterAppViewModelLoaded.FiltersViewModels,
                                        filterAppViewModelLoaded.RangesViewModels);
                                }
                                FilterAppViewModel.WasInstalled = true;
                                ViewBag.Message = "Synchronized";
                            }
                            else
                            {
                                FilterAppViewModel.WasInstalled = false;
                                Response.Headers.Add("Refresh", "10");
                                ViewBag.Message = "Synchronizing...";
                            }
                        }
                    }
                }
            }
            catch(Exception ex)
            {
                System.IO.File.WriteAllText(SSettings.LogError, ex.Message);
                ViewBag.Message = ex.Message;
            }

            return View(FilterAppViewModel);
        }

        [HttpPost]
        public ActionResult Index(FilterAppViewModel model, CheckBoxViewModel[] FiltersViewModels, CheckBoxViewModel[] RangesViewModels)
        {
            if (ModelState.IsValid)
            {
                FilterAppViewModel.On = model.On;
                FilterAppViewModel.SortingValue = model.SortingValue;
                using (StreamReader r = new StreamReader(SSettings.BigcommerceSettingsAppPath))
                {
                GenerateSettings(model, FiltersViewModels.ToList(), RangesViewModels.ToList());
                
                    var json = JsonConvert.SerializeObject(FilterAppViewModel);
                    System.IO.File.WriteAllText(SSettings.BigcommerceSettingsAppPath, json);

                    UploadFileToWebDavAsync2("https://orange5.mybigcommerce.com/dav/content/Filter/settings.json",
                           SSettings.BigcommerceSettingsAppPath,
                           "s.roscovan@gmail.com",
                           "6fd4f8394e1515b4c0109c9ec65228a9c069749b");
                }
            }            

            return RedirectToAction("Index");
        }

        public async Task<ActionResult> Start(string id)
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
                string result = await api.RunFilter(id, "orange5");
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

            return RedirectToAction("Index");        }

              

     

        public List<HtmlThreame> GetJsonWithHtmk()
        {
            List<HtmlThreame> htmlThreames = new List<HtmlThreame>();


            var path = @"C:\Users\Gus\Downloads\Cornerstone+Orange5-6.4.1\templatesf7142a30-6ad3-4b71-b8f2-09de2cef47b3";
            DirectoryInfo d = new DirectoryInfo(path); //Assuming Test is your Folder

            FileInfo[] Files = d.GetFiles("*.html"); //Getting Text files
         
            foreach (FileInfo file in Files)
            {
                using (StreamReader r = new StreamReader(file.FullName))
                {
                    HtmlThreame htmlThreame = new HtmlThreame();
                    htmlThreame.FileName = file.Name;
                    htmlThreame.Json = r.ReadToEnd();

                    htmlThreames.Add(htmlThreame);
                }
            }

            string jsonhtmlThreames = JsonConvert.SerializeObject(htmlThreames);

            System.IO.File.WriteAllText(path + "\\htmlThreames.json", jsonhtmlThreames);

            return htmlThreames;
        }

        public void GenerateTree(ThremeComponent thremeComponentMain, string path, string guid, string treePath)
        {
            try
            {
                var branchPath = (path + guid).Replace("components_products", "");

                if (!Directory.Exists(branchPath))
                {
                    Directory.CreateDirectory(branchPath);
                }

                var thremeManager = new ThremeManager();
                foreach (var thremeComponentlocal in thremeComponentMain.ThremesComponent)
                {
                    thremeComponentlocal.HandlebarsHTML = thremeManager.GetThremeComponent(thremeComponentlocal.HandlebarsHTML, path, thremeComponentlocal);

                    var fileName = thremeComponentlocal.HandlebarsHTMLUrl.Replace("/", "_");

                    System.IO.File.WriteAllText(branchPath + "\\" + fileName.Trim() + ".html", thremeComponentlocal.HandlebarsHTML);

                    if (thremeComponentlocal.ThremesComponent.Count > 0)
                    {
                        GenerateTree(thremeComponentlocal, path, guid, "");
                    }
                }
            }
            catch(Exception e)
            {

            }
        }

       

        private void UploadFileToWebDavAsync2(string path, string sourceFilePath, string login, string password)
        {
            string log = "filterUpload";

            try
            {
                var webClient = new WebClient();
                webClient.Credentials = new NetworkCredential(login, password);
                webClient.UploadFile(path, "PUT", sourceFilePath);
                webClient.Dispose();

              //  Program.LogIt(Program.LogType.Info, "Uploaded -  " + cnt + " of " + all + " " + path, log);
            }
            catch (Exception ex)
            {
              //  Program.LogIt(Program.LogType.Error, "func UploadFileToWebDavAsyn " + sourceFilePath + "\r\n" + ex.ToString(), log);
            }
        }


        private void GenerateSettings(FilterAppViewModel filterAppViewModelLoaded, IList<CheckBoxViewModel> filtersViewModels, 
            IList<CheckBoxViewModel> rangesViewModels)
        {

            FilterAppViewModel.On = filterAppViewModelLoaded.On;
            FilterAppViewModel.WebDavPath = filterAppViewModelLoaded.WebDavPath;
            FilterAppViewModel.WebDavUser = filterAppViewModelLoaded.WebDavUser;
            FilterAppViewModel.WebDavToken = filterAppViewModelLoaded.WebDavToken;

            FilterAppViewModel.FiltersViewModels = GetFilters();
            FilterAppViewModel.RangesViewModels = GetRanges();

            FilterAppViewModel.RatingList.Add(new SelectListItem { Text = "Featured Items", Value = "featured" });           
            FilterAppViewModel.RatingList.Add(new SelectListItem { Text = "Best Selling", Value = "bestselling" });
            FilterAppViewModel.RatingList.Add(new SelectListItem { Text = "A to Z", Value = "alphaasc" });
            FilterAppViewModel.RatingList.Add(new SelectListItem { Text = "Z to A", Value = "alphadesc" });            
            FilterAppViewModel.RatingList.Add(new SelectListItem { Text = "Price: Ascending", Value = "priceasc" });
            FilterAppViewModel.RatingList.Add(new SelectListItem { Text = "Price: Descending", Value = "pricedesc" });

            for (int i = 0; i < filtersViewModels.Count; i++)
            {
                FilterAppViewModel.FiltersViewModels[i].IsChecked = filtersViewModels[i].IsChecked;
            }

            for (int i = 0; i < rangesViewModels.Count; i++)
            {
                FilterAppViewModel.RangesViewModels[i].IsChecked = rangesViewModels[i].IsChecked;
            }

            foreach (var retingItem in FilterAppViewModel.RatingList)
            {
                if (retingItem.Value == filterAppViewModelLoaded.SortingValue)
                {
                    retingItem.Selected = true;
                }
            }
        }
        
        private IList<CheckBoxViewModel> GetFilters()
        {
            return new List<CheckBoxViewModel>
            {
                new CheckBoxViewModel { Id = 1, Text = "Category", IsChecked = true },
                new CheckBoxViewModel { Id = 3, Text = "Size", IsChecked = true },
                new CheckBoxViewModel { Id = 2, Text = "Brand", IsChecked = true },                
                new CheckBoxViewModel { Id = 4, Text = "Type", IsChecked = true },
                new CheckBoxViewModel { Id = 5, Text = "Features", IsChecked = true },
                new CheckBoxViewModel { Id = 6, Text = "Material", IsChecked = true },
                new CheckBoxViewModel { Id = 7, Text = "Style", IsChecked = true },
                new CheckBoxViewModel { Id = 8, Text = "Power Source", IsChecked = true },
                new CheckBoxViewModel { Id = 9, Text = "Movement", IsChecked = true },
                new CheckBoxViewModel { Id = 10, Text = "Display Type", IsChecked = true },
                new CheckBoxViewModel { Id = 11, Text = "Color", IsChecked = true },
                new CheckBoxViewModel { Id = 12, Text = "Frame Material", IsChecked = true },
                new CheckBoxViewModel { Id = 13, Text = "Room", IsChecked = true },
                new CheckBoxViewModel { Id = 14, Text = "Finish", IsChecked = true },
                new CheckBoxViewModel { Id = 15, Text = "MPN", IsChecked = true },
                new CheckBoxViewModel { Id = 16, Text = "Model", IsChecked = true },
                new CheckBoxViewModel { Id = 17, Text = "Direct to your Door", IsChecked = true },
                new CheckBoxViewModel { Id = 18, Text = "Pattern", IsChecked = true },
                new CheckBoxViewModel { Id = 19, Text = "Shape", IsChecked = true },
                new CheckBoxViewModel { Id = 20, Text = "Department", IsChecked = true }
            };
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

        public async Task<ActionResult> Auth()
        {
            try
            {
             /*   var bigcommerceSettingsList2 = SSettings.BigcommerceSettings;
                var bigcommerceSetting1 = new BigcommerceSetting();
                bigcommerceSetting1.UserId = "ss";
                bigcommerceSetting1.UserEmail = "sdd";
                bigcommerceSetting1.AccessToken = "sdsds";
                bigcommerceSetting1.StoreId = "fdfdf";

                bigcommerceSettingsList2.Add(bigcommerceSetting1);

                SSettings.BigcommerceSettings = bigcommerceSettingsList2;*/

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
                {"client_id", ClientId},
                {"client_secret", ClientSecret },
                {"redirect_uri", RedirectUri},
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


                        var qry2 = HttpContext.Request.QueryString;
                        if (qry2["external_install"] != "")
                        {
                            var bigcommerceSetting = new BigcommerceSetting();
                            bigcommerceSetting.ClientId = ClientId;                          
                            bigcommerceSetting.UserId = oauthResponse.user.id.ToString();
                            bigcommerceSetting.UserEmail = oauthResponse.user.email;
                            bigcommerceSetting.AccessToken = oauthResponse.access_token;
                            bigcommerceSetting.StoreId = oauthResponse.context;
                            bigcommerceSetting.WebDavPath = FilterAppViewModel.WebDavPath;
                            bigcommerceSetting.WebDavToken = FilterAppViewModel.WebDavPath;
                            bigcommerceSetting.WebDavUser = FilterAppViewModel.WebDavUser;
                            bigcommerceSettingsList.Clear();

                            bigcommerceSettingsList.Add(bigcommerceSetting);

                            SSettings.BigcommerceSettings = bigcommerceSettingsList;

                            s = string.Format("access_token: {0} ,email: {1},store_hash: {2} ", oauthResponse.access_token, oauthResponse.user.email, oauthResponse.context);

                            System.IO.File.WriteAllText(SSettings.LogUrl, s);
                            
                            //  return Redirect("https://login.bigcommerce.com/app/" + client_id + "/install/succeeded");
                            
                            return Redirect("/");
                        }
                    }
                    return Redirect("/");
                }

                if (qry.HasKeys())
                {
                  /*  foreach (var key in qry)
                    {
                        if (key != null)
                        {
                            s += string.Format("Key:{0}, value:{1} ", key, qry.Get(key.ToString()));
                        }
                    }

                    System.IO.File.WriteAllText(SSettings.LogUrl, s);*/
                }
            }
            catch(Exception ex)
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

                VerifiedSignedRequest verifiedSignedRequest = VerifySignedRequest(signedPayload);
                if (verifiedSignedRequest != null)
                {
                    System.IO.File.WriteAllText(SSettings.LogUrl, verifiedSignedRequest.user.email);
                    HttpContext.Session["user_id"] = verifiedSignedRequest.user.id;
                    HttpContext.Session["user_email"] = verifiedSignedRequest.user.email;
                    HttpContext.Session["owner_id"] = verifiedSignedRequest.owner.id;
                    HttpContext.Session["owner_email"] = verifiedSignedRequest.owner.email;
                    HttpContext.Session["store_hash"] = verifiedSignedRequest.context;


                    var filters = GetFilters();
                    var json = JsonConvert.SerializeObject(filters);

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

        public CategoryResponse CategoryGetAll()
        {
            CategoryResponse returnObj = null;
            int page = 0;
            List<Category> cats = new List<Category>();

            do
            {
                page++;

                ResultJson data = GetRequest("v3/catalog/categories?limit=249&page=" + page, null, "GET");
                if (data.Status == HttpStatusCode.OK)
                {
                    returnObj = JsonConvert.DeserializeObject<CategoryResponse>(data.Result);
                    if (returnObj.data != null)
                    {
                        cats.AddRange(returnObj.data);
                    }
                }
                else
                {
                  //  ExceptionThrow(data);
                }

            } while (returnObj.meta.pagination.total_pages != returnObj.meta.pagination.current_page);

            returnObj.data = cats.ToArray();

            return returnObj;
        }

        private ResultJson GetRequest(string url, string jsonData, string method = "GET")
        {

            var t = "https://api.bigcommerce.com/stores/v6qnks6i43/" + url;
         
            string dataApi = "";
            ResultJson result = new ResultJson();
           
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(t); ;
                req.Credentials = new NetworkCredential(ClientId, "8que0fwi40bz3u6rk1hzbmeq8n94dw");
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
                result = new ResultJson();
            }

            return result;
        }

        private ActionResult Error(string message = "Internal Application Error")
        {
            Response.StatusCode = (int)HttpStatusCode.BadRequest;
            return Content("<h4>An issue has occurred:</h4> <p>" + message + "</p> <a href='https://filterapp.orange5.com/'>Go back to home</a>", "text/html");
        }


        //access_token: 8que0fwi40bz3u6rk1hzbmeq8n94dw ,email: disarea@gmail.com,store_hash: stores/v6qnks6i43 

        private VerifiedSignedRequest VerifySignedRequest(string signedRequest)
        {
            string[] parts = signedRequest.Split('.');
            string encodedData = parts[0];
            string encodedSignature = parts[1];

            // decode the data
            string signature = Encoding.UTF8.GetString(Convert.FromBase64String(encodedSignature));
            string jsonStr = Encoding.UTF8.GetString(Convert.FromBase64String(encodedData));

            // confirm the signature
            string expectedSignature;
            using (var hmacsha256 = new HMACSHA256(Encoding.UTF8.GetBytes("91d0aac5cc73bc19c5ec373a471af186c1661270724f6af4b4129762dee77d45")))
            {
                expectedSignature = ByteToString(hmacsha256.ComputeHash(Encoding.UTF8.GetBytes(jsonStr)));
            }
            if (!SlowEquals(Encoding.UTF8.GetBytes(expectedSignature), Encoding.UTF8.GetBytes(signature)))
            {
                Console.Error.WriteLine("Bad signed request from BigCommerce!");
                return null;
            }
          
            return JsonConvert.DeserializeObject<VerifiedSignedRequest>(jsonStr);
        }

        // from: https://bryanavery.co.uk/cryptography-net-avoiding-timing-attack/
        private static bool SlowEquals(byte[] a, byte[] b)
        {
            uint diff = (uint)a.Length ^ (uint)b.Length;
            for (int i = 0; i < a.Length && i < b.Length; i++)
                diff |= (uint)(a[i] ^ b[i]);
            return diff == 0;
        }

        // from: https://stackoverflow.com/a/12804391/7414734
        static string ByteToString(byte[] buff)
        {
            string sbinary = "";
            for (int i = 0; i < buff.Length; i++)
                sbinary += buff[i].ToString("X2"); /* hex format */
            return sbinary.ToLower();
        }

        class OauthResponseDto
        {
            public string context { get; set; }
            public string access_token { get; set; }
            public OauthUserDto user { get; set; }
        }

        class OauthUserDto
        {
            public int id { get; set; }
            public string username { get; set; }
            public string email { get; set; }
        }

        class VerifiedSignedRequest
        {
            public string context { get; set; }
            public OauthUserDto user { get; set; }
            public OauthUserDto owner { get; set; }
        }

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

            public int xRateLimitRequestsLeft { get; set; }
            public int xRateLimitTimeResetMs { get; set; }

            public int xRateLimitRequestsQuota { get; set; }

            public int xRateLimitTimeWindowMs { get; set; }
        }

        public class Meta
        {
            public Pagination pagination { get; set; }
        }

        public class Pagination
        {
            public int total { get; set; }
            public int count { get; set; }
            public int per_page { get; set; }
            public int current_page { get; set; }
            public int total_pages { get; set; }           
            public bool too_many { get; set; }
        }

        public class CategoryResponse
        {
            public Category[] data { get; set; }
            public Meta meta { get; set; }
        }

        public class CategoryReturn
        {
            public Category data { get; set; }
            public Meta meta { get; set; }
        }

        public class Category
        {
            public int id { get; set; }
            public int? parent_id { get; set; }
            public string name { get; set; }
            public string description { get; set; }
            public int views { get; set; }
            public int sort_order { get; set; }
            public string page_title { get; set; }
            public string[] meta_keywords { get; set; }
            public string meta_description { get; set; }
            public string layout_file { get; set; }
            public string image_url { get; set; }
            public bool is_visible { get; set; }
            public string search_keywords { get; set; }
            public string default_product_sort { get; set; }
        }
    }
}