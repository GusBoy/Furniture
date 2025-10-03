using Azure.Core;
using BigCommerceAPI;
using BigCommerceAPI.Data;
using FreightClubApi.Data;
using FreightClubAPI;
using FurnitureCommon;
using Newtonsoft.Json;
using ShipperProviderIndependence.Models;
using System;
using System.Collections.Generic;
using System.IO; 
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Hosting;
using System.Web.Mvc;
using System.Runtime.Caching;

namespace ShipperProviderIndependence.Controllers
{
    public class ProviderController : Controller
    {
  
        private FileStorageService _file;
       

        public ProviderController()
        {
            _file = new FileStorageService(App_Data);
        }

        private string  App_Data
        {
            get
            {
             var   _dataPath = HostingEnvironment.MapPath("~/App_Data");
                return _dataPath;
            }
        }
        
      



        private BCVerifiedSignedRequest CurrUser
        {
            set { HttpContext.Session["user"] = value; }
            get {
                    if(HttpContext.Session["user"]!=null)
                    {
                    return HttpContext.Session["user"] as BCVerifiedSignedRequest;
                    }
                    return null;
                    }
        }

        private void LogRequest(HttpContextBase context)
    {
        var requestContent = new StringBuilder();
                   var request = context.Request;
       
        requestContent.AppendLine($"\r\n{request.HttpMethod.ToUpper()} {request.RawUrl}");

         requestContent.AppendLine("--headers");
            
   

         foreach(var key in request.Headers.AllKeys)
         { 
            requestContent.AppendLine($"{key}:{request.Headers[key]}");
         }

        requestContent.AppendLine("--form headers");
            
 

         foreach(var key in request.Form.AllKeys)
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

        Utils.AddLog("LogRequest", requestContent.ToString(),NLog.LogLevel.Info);
    }
         public async Task<ActionResult> Alive()
        {

           
           return Content("/*!\r\n * alive\r\n */", "text/css");
        }

        public async Task<ActionResult> Index()
        {
           
            //  FreightClubApiClient fcClient = new FreightClubApiClient(WebSettings.FreightClubAppUrl,WebSettings.FreightClubSecretId);

            //FreightClubApi.Data.GetRateRequest req = new FreightClubApi.Data.GetRateRequest();

            //req.OrderReferenceID = "test1";
            //req.PickupDate = "2024-04-30";
            //req.PickupLocation = new FreightClubApi.Data.Pickuplocation();
            //req.PickupLocation.ZipCode = "45218";//b&b
            //req.PickupLocation.Country = "US";
            //req.PickupLocation.LocationType = "Commercial";
          
            //req.DropOffLocation = new FreightClubApi.Data.Dropofflocation();
            //req.DropOffLocation.LocationType = "Residential";
            //req.DropOffLocation.ZipCode = "59002";//Louisiana,Gonzales 70737  Dis=45018
            //req.DropOffLocation.Address1 = "5678 Destination Street";
            //req.DropOffLocation.Address2 = "Unit 101";
            //req.DropOffLocation.Country = "US";


          
            //req.TotalDeclaredValue = new FreightClubApi.Data.Totaldeclaredvalue();
            //req.TotalDeclaredValue.Value = 300;
            //req.TotalDeclaredValue.Unit = "USD";
            //req.Boxes = new FreightClubApi.Data.Box[1];
            //req.Boxes[0] = new FreightClubApi.Data.Box();
            //req.Boxes[0].Description = "Round Table Ashley";
            //req.Boxes[0].Sku = "sku01";
            //req.Boxes[0].Quantity = 1;
            //req.Boxes[0].Category = new FreightClubApi.Data.Category() { ID = "610" };
            //req.Boxes[0].DeclaredValue = new FreightClubApi.Data.Declaredvalue() { Unit = "USD", Value = 300 };
            //req.Boxes[0].Dimension=new FreightClubApi.Data.Dimension() { Unit="Inch", Height=50.1F, Width=30.2F,Length=30.3F };
            //req.Boxes[0].Weight = new FreightClubApi.Data.Weight() { Unit = "LB", Value = 30.2F };
            //req.ServiceLevel = "RoomOfChoice";//354 Room of choise 

            //var result =  await  fcClient.GetRate(req,30);

          //  string s = System.IO.File.ReadAllText(App_Data + "\\GetRate.json");
      
          //  var result =  await  fcClient.GetRate(s,30);



            return View();
        }

        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";

            return View();
        }

        public  ActionResult Contact(string id="A4000577,A4000578")
        {
            ViewBag.Message = "Your contact page.";
         
           
            
            return View();
        }

        public async Task<ActionResult> Auth()
        {
            LogRequest(HttpContext);

            try
            {
                var bcapi = new BcApi(WebSettings.BigCommerceAppId, null, null, 3000, new Action(() =>
                {
                    Utils.AddLog("ProviderController.Auth", "PAUSE", NLog.LogLevel.Info);
                }));

                var r = Request.QueryString;



                var response = await bcapi.GetAccessTokenOAuth2(WebSettings.BigCommerceAppId,
                    WebSettings.BigCommerceAppSecretId, WebSettings.BigCommerceAppRedirectUri,
                    r["code"], r["scope"], r["context"]);

                if (response != null)
                {


                    //var appDataPath = Path.Combine(env.ContentRootPath, "App_Data");


                    var Shipps = new ShippingAppSettingsBigCommerce()
                    {
                        UserId = response.user.id,
                        AccessToken = response.access_token,
                        StoreId = response.context.Replace("stores/", ""),
                        UserEmail = response.user.email
                    };

                   _file.WriteShippingSettings(Shipps);

                    var bcapi1 = new BcApi(WebSettings.BigCommerceAppId, Shipps.StoreId, Shipps.AccessToken, 30, new Action(() =>
                    {
                        Utils.AddLog("ProviderController.Auth", "PAUSE", NLog.LogLevel.Info);
                    }));

                    //{  "carrier_id" : "auspost",  "connection" : {  "auth_key" : "yourAusPostAuthKey",  "test_mode" : false  }}
                    bcapi1.CarrierCreate(WebSettings.CarrierName);

                }
            }
            catch(Exception ex)
            {
                Utils.AddLog("ProviderController.Auth", ex.ToString(), NLog.LogLevel.Error);
            }


            return View();
        }

    
        private string verify(string signed_payload)
         {
              string signedPayload = signed_payload;

            if (signedPayload.Length > 0)
            {              
              var bcapi = new BcApi( null,null,null,3000,    new Action( () =>{
                  Utils.AddLog("ProviderController.Load", "PAUSE",NLog.LogLevel.Info);
                     })
                    );

                var verifiedSignedRequest = bcapi.VerifySignedRequest(signedPayload, WebSettings.BigCommerceAppSecretId);

                if (verifiedSignedRequest != null)
                {
                   
                    CurrUser=verifiedSignedRequest;
                    CurrUser.context = CurrUser.context.Replace("stores/", "");
                    
                }
                else
                {
                    return "The signed request from BigCommerce could not be validated.";
                
                }
            }
            else
            {
               return  "The signed request from BigCommerce was empty.";
            }

            return null;
         }


        [HttpPost]
        public ActionResult Load([System.Web.Http.FromBody]LoadSkusViewModel model)
        {
            LogRequest(HttpContext);
             

            if (CurrUser==null) { return Content("User not found", "text/plain", System.Text.Encoding.UTF8); }

            if (string.IsNullOrWhiteSpace(model.SkusInput))
            {
                ViewBag.ErrorLoaded = "Can't find the SKUs";

                return View(model);
            }

            ViewBag.User = CurrUser.user.email;

            var skus = model.SkusInput
                    .Split(new[] { ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())      // убираем лишние пробелы и символы перевода строки
                    .ToList();

            var shipping =  _file.ReadShippingSettings(CurrUser);

            var bcapi = new BigCommerceAPI.BcApi(WebSettings.BigCommerceAppId, CurrUser.context, shipping.AccessToken, 10,
                         new Action(() => {
                             Utils.AddLog("ProviderController.Load", "pause", NLog.LogLevel.Info);
                         })
                         );
            

            string error = string.Empty;
            List<ProductReturn> products = new List<ProductReturn>();
            foreach (var sku in skus)
            {
                ProductReturn product = bcapi.ProductGetSku(sku);
                if(product == null)
                {
                    error += "Product with SKU " + sku + " not found.<br/>";
                    continue;
                }
                products.Add(product);
            }
            ViewBag.ErrorLoaded = error;

            List<ProductViewModel> productsView = new List<ProductViewModel>();

            foreach (var prodreturn in products)
            {
                productsView.Add(prodreturn.ToViewModel());
            }

            _file.WriteProducts(CurrUser.context, productsView);

            model.Products = productsView;

            return View(model);
        }
   
        [HttpGet]
        public ActionResult Load(string signed_payload)
        {
             LogRequest(HttpContext);

            string error = verify(signed_payload);
            if( error == null)
            {
                ViewBag.User = CurrUser.user.email;


            }else
            {
                ViewBag.Error = error;
            }


           var products = _file.ReadProducts(CurrUser.context);


            LoadSkusViewModel model = new LoadSkusViewModel();

            model.SkusInput = string.Join(",", products.Select(p => p.sku).ToArray());
            model.Products = products;


            return View(model);
        }

           public ActionResult Uninstall(string signed_payload)
        {
             LogRequest(HttpContext);
             string error = verify(signed_payload);
            if( error == null)
            {
                ViewBag.User = CurrUser.user.email;

              

                var Shipps = new ShippingAppSettingsBigCommerce()
                {
                    UserId = CurrUser.user.id,
                    //AccessToken =CurrUser.,
                    StoreId =CurrUser.context,
                    UserEmail=CurrUser.user.email
                };

               _file.RenameShippingSettings(Shipps);

            }
            else
            {
                ViewBag.Error = error;
            }
            return View();
        }

        public async Task<ActionResult> test()
        {
            string testreq=  System.IO.File.ReadAllText(App_Data + "\\RateRequestExample1.json");

             
            var req =  JsonConvert.DeserializeObject<BigCommerceAPI.Data.ShippingRate.ShippingRateRequest>(testreq);
            
            return await rate(req);
        }

        public async Task<ActionResult> rate([System.Web.Http.FromBody] BigCommerceAPI.Data.ShippingRate.ShippingRateRequest request)
        {
            try {
                LogRequest(HttpContext);
                //  const string json1 = "{\"quote_id\":\"969414353\",\"messages\":[{\"text\":\"Delivery time starts from the day the goods are shipped.\",\"type\":\"INFO\"}],\"carrier_quotes\":[{\"carrier_info\":{\"code\":\"carrier_412\",\"display_name\":\"BB Shipping\"},\"quotes\":[{\"code\":\"AITWDS\",\"rate_id\":\"114\",\"display_name\":\"Threshold First Dry area Garage/Covered Porch. Not Inside Delivery\",\"cost\":{\"currency\":\"USD\",\"amount\":214.105331},\"transit_time\":{\"units\":\"BUSINESS_DAYS\",\"duration\":20},\"dispatch_date\":\"2025-06-02T01:38:27-04:00\"},{\"code\":\"MWBD\",\"rate_id\":\"115\",\"display_name\":\"Delivery to room ≤2 stairs,unpack,30min basic assembly.No mounting/hookups.Pre-assembled items only\",\"cost\":{\"currency\":\"USD\",\"amount\":362.4872},\"transit_time\":{\"units\":\"BUSINESS_DAYS\",\"duration\":26},\"dispatch_date\":\"2025-06-02T01:38:27-04:00\"}]}]}";
                //
               // return this.Content(ShippingConstants.QuoteJson, "application/json", System.Text.Encoding.UTF8);


                //if (_cache.Contains("rate"))
                //{
                //    Utils.AddLog("ProviderController.rate", "Cache return", NLog.LogLevel.Error);
                //    return this.Content((string)_cache.Get("rate"), "application/json", System.Text.Encoding.UTF8);
                //}


                string storeId = string.Empty;
                if(HttpContext.Request.Headers.AllKeys.Contains("X-Store-Id"))
                {
                   storeId = HttpContext.Request.Headers["X-Store-Id"];
                }else
                {
                    Utils.AddLog("ProviderController.rate", "X-Store-Id is empty", NLog.LogLevel.Error);

                    return this.Content("", "application/json", System.Text.Encoding.UTF8);
                }

                FreightClubApiClient fcClient = new FreightClubApiClient(WebSettings.FreightClubAppUrl, WebSettings.FreightClubSecretId);


                var errors = new List<BigCommerceAPI.Data.ShippingRate.Message>();
                errors.Add(new BigCommerceAPI.Data.ShippingRate.Message() {
                    text = "Delivery time starts from the day the goods are shipped.", type = "INFO"
                });
                 
                FreightClubApi.Data.GetRateRequest req = new FreightClubApi.Data.GetRateRequest();

                req.OrderReferenceID = request.base_options.destination.zip + " " + request.base_options.destination.street_1;
                req.PickupDate = DateTime.Now.AddDays(WebSettings.DispatchDays).ToShortDateString();
                req.PickupLocation = new FreightClubApi.Data.Pickuplocation();
                req.PickupLocation.City = request.base_options.origin.city;//"45218";//b&b

                req.PickupLocation.ZipCode = request.base_options.origin.zip;//"45218";//b&b
                req.PickupLocation.Country = request.base_options.origin.country_iso2;
                req.PickupLocation.Address1 = request.base_options.origin.street_1;
                req.PickupLocation.Address2 = request.base_options.origin.street_2;
                req.PickupLocation.LocationType = Utils.FirstCharToUpper(request.base_options.origin.address_type);

                req.DropOffLocation = new FreightClubApi.Data.Dropofflocation();
                req.DropOffLocation.LocationType = Utils.FirstCharToUpper(request.base_options.destination.address_type);
                req.DropOffLocation.ZipCode = request.base_options.destination.zip; //"59002";//Louisiana,Gonzales 70737  Dis=45018
                req.DropOffLocation.Address1 = request.base_options.destination.street_1?.Trim();// "5678 Destination Street";
                req.DropOffLocation.Address2 = request.base_options.destination.street_2?.Trim(); //"Unit 101";
                req.DropOffLocation.Country = request.base_options.destination.country_iso2;
                req.DropOffLocation.City = request.base_options.destination.city;


                var skus = request.base_options.items.Select(item => item.sku).ToArray();

                var productsFile = _file.ReadProducts(storeId);

                List<ProductViewModel> foundProds = new List<ProductViewModel>();

                foreach(var sku in skus)
                {
                    var prod = productsFile.FirstOrDefault(p => p.sku == sku);
                    if (prod != null)
                    {
                        foundProds.Add(prod);
                    }
                }

                if(foundProds.Count==0)
                {
                    Utils.AddLog("ProviderController.rate", "not foundprod", NLog.LogLevel.Info);

                    return  this.Content("", "application/json", System.Text.Encoding.UTF8);
                }

                 

                List<FreightClubApi.Data.Pallet> freightPalleteList = new List<FreightClubApi.Data.Pallet>();
                float sumPrice = 0;
                float sumWeight = 0;
                string currencyUnit = string.Empty;

                foreach (var foundProd in foundProds)
                {
                   

                   var prodCart = request.base_options.items.FirstOrDefault(p => p.sku == foundProd.sku);
                    currencyUnit= prodCart.declared_value.currency.ToUpper();
                    var pallet = new FreightClubApi.Data.Pallet()
                    {
                       Quantity= prodCart.quantity,
                        Description = foundProd.name,
                        Sku = foundProd.sku,
                        Dimension = new FreightClubApi.Data.Dimension()
                        {
                            Unit = (prodCart.height.units == "in") ? ("Inch") : (prodCart.height.units),
                            Height = float.Parse(prodCart.height.value), //35.0F,//
                            Width =  float.Parse(prodCart.width.value),// 96F,//
                            Length =  float.Parse(prodCart.length.value)//125.0F//
                        },
                        Categories = new string[] { "347" },
                        Condition = "New",
                        UPCCode = "",
                        FreightClass = "85",
                        CartonCount = 1,
                        DoNotStack = true,
                        DeclaredValue = new FreightClubApi.Data.Declaredvalue()
                        {
                            Unit = prodCart.declared_value.currency,
                            Value = float.Parse(prodCart.declared_value.amount)
                        },
                        Weight = new FreightClubApi.Data.Weight()
                        {
                            Unit = prodCart.weight.units.ToUpper(),
                            Value = float.Parse(prodCart.weight.value)
                        }
                    };

                    sumPrice += pallet.DeclaredValue.Value*pallet.Quantity;
                    sumWeight += pallet.Weight.Value * pallet.Quantity;
                    freightPalleteList.Add(pallet);
                }

                req.Pallets = freightPalleteList.ToArray();

                if (WebSettings.IgnoreAdditionalProducts)
                {
                    List<FreightClubApi.Data.Box> freightBoxList = new List<FreightClubApi.Data.Box>();

                    foreach (var it in request.base_options.items)
                    {
                        if (freightPalleteList.FirstOrDefault(p => p.Sku == it.sku) != null)
                        {
                            continue;
                        }

                        Box box = new Box();

                        box.Description = it.name;
                        box.Sku = it.sku;
                        box.Quantity = it.quantity;
                        box.UPCCode = "";
                        box.Category = new FreightClubApi.Data.Category() { ID = "347" };
                        box.Dimension = new FreightClubApi.Data.Dimension()
                        {
                            Unit = (it.height.units == "in") ? ("Inch") : (it.height.units),
                            Height = float.Parse(it.height.value), // 35.0F,
                            Width = float.Parse(it.width.value),// 96F
                            Length = float.Parse(it.length.value)//125.0F
                        };

                        box.DeclaredValue = new Declaredvalue() { Unit = it.declared_value.currency.ToUpper(), Value = float.Parse(it.declared_value.amount) };

                        box.Weight = new FreightClubApi.Data.Weight()
                        {
                            Unit = it.weight.units.ToUpper(),
                            Value = float.Parse(it.weight.value)
                        };

                        sumWeight += box.Weight.Value * box.Quantity;

                        sumPrice += box.DeclaredValue.Value * box.Quantity;


                        if (box.Dimension.Height * box.Dimension.Width * box.Dimension.Length == 0)
                        {
                            errors.Add(new BigCommerceAPI.Data.ShippingRate.Message()
                            {
                                text = "There isn't dimensions of the product " + it.sku + ". Can't calculate delivery",
                                type = "ERROR"
                            });
                            continue;
                        }

                        freightBoxList.Add(box);
                    }

                    req.Boxes = freightBoxList.ToArray();
                }

                req.ServiceLevel = WebSettings.ServiceLevelGetRate; // "CurbsideLiftGate"; //Curbside Delivery

                req.TotalDeclaredValue = new FreightClubApi.Data.Totaldeclaredvalue();
                req.TotalDeclaredValue.Value = sumPrice;
                req.TotalDeclaredValue.Unit = currencyUnit;
              //  req.Accessorials = WebSettings.Accessorials;


                Utils.AddLog("Provider.rate","FreightClubApi.Data.GetRateRequest\r\n"+fcClient.Serialize(req), NLog.LogLevel.Info);

             GetRateResponse result = null;
            if (WebSettings.RunMethodFCGetRates)
            {
                    result = await fcClient.GetRates(req, WebSettings.MaxTimeForRequestFreightClub);
            }
             else
            {
                 result = await fcClient.GetRate(req, WebSettings.MaxTimeForRequestFreightClub);
            }

             Utils.AddLog("Provider.rate", "FreightClubApi.Data.FreightClubResponse "+ (WebSettings.RunMethodFCGetRates==true? "GetRates": "GetRate") + " \r\n" + fcClient.Serialize(result), NLog.LogLevel.Info);

                var sh = new BigCommerceAPI.Data.ShippingRate.ShippingRateResponse();

            if (result.Error != null)
            { 
                    Guid id=Guid.NewGuid();
                    Utils.AddLog("Provider.rate","ErrorId:"+id+" "+result.Error, NLog.LogLevel.Error);
                    sh.quote_id = "error"+id;
                    sh.messages = new BigCommerceAPI.Data.ShippingRate.Message[] {
                    new BigCommerceAPI.Data.ShippingRate.Message() {
                       text="Error Retrieving Data, please contact the store administrator ID of the error:" + id,
                        type="ERROR"
                    } };

                    sh.carrier_quotes=new BigCommerceAPI.Data.ShippingRate.Carrier_Quotes[0];

                 string jsons = fcClient.Serialize(sh,NullValueHandling.Include,DefaultValueHandling.Include);
              return this.Content(jsons , "application/json", System.Text.Encoding.UTF8);
            }

            string[] ServiceLevelsNeedToGo = WebSettings.ServiceLevel;

            //if( skuBoxesDto.FirstOrDefault(cc=>cc.IsAssembly==1)==null)
            //{
            //ServiceLevelsNeedToGo = WebSettings.ServiceLevelNotAssembly;
            //}
            

            sh.quote_id =result.Quote;
            sh.messages = errors.ToArray();

                var QuotesObj = result.CompositeRateQuote.FirstOrDefault();
                if (QuotesObj != null)
                {
                    sh.carrier_quotes = new BigCommerceAPI.Data.ShippingRate.Carrier_Quotes[1];
                    sh.carrier_quotes[0] = new BigCommerceAPI.Data.ShippingRate.Carrier_Quotes();
                    sh.carrier_quotes[0].carrier_info = new BigCommerceAPI.Data.ShippingRate.Carrier_Info()
                    {
                        code = WebSettings.CarrierName,
                        display_name = "Boats Shipping" 
                    };

                   // sh.carrier_quotes[0].quotes = new BigCommerceAPI.Data.ShippingRate.Quote[QuotesObj.Quotes.Length];

                    List<BigCommerceAPI.Data.ShippingRate.Quote> listQ = new List<BigCommerceAPI.Data.ShippingRate.Quote>();
                    if (WebSettings.AddLocalPickup)
                    {
                        var q1 = new BigCommerceAPI.Data.ShippingRate.Quote();
                        q1.code = "own";
                        q1.rate_id = "1";
                        q1.display_name = WebSettings.PickupLocal;
                        q1.cost = new BigCommerceAPI.Data.ShippingRate.Cost()
                        {
                            currency = result.TotalNetCharge.Unit.ToUpper(),
                            amount = 0
                        };
                        q1.transit_time = new BigCommerceAPI.Data.ShippingRate.Transit_Time() { units = "BUSINESS_DAYS", duration = WebSettings.DispatchDays };
                        q1.dispatch_date = DateTime.Now.AddDays(WebSettings.DispatchDays).ToString("yyyy-MM-ddTHH:mm:sszzz");

                        listQ.Add(q1);
                    }

                    bool ignorePreferDeliveryService = WebSettings.PreferDeliveryService.Count==0?true:false;
                    do {
                        for (int i = 0; i < QuotesObj.Quotes.Length/*sh.carrier_quotes[0].quotes.Length*/; i++)
                        {

                            if (WebSettings.IgnoreDeliveryService.Length > 0 && WebSettings.IgnoreDeliveryService.Contains(QuotesObj.Quotes[i].CarrierScacCode))
                            {
                                continue;
                            }

                            if (!ServiceLevelsNeedToGo.Contains(QuotesObj.Quotes[i].ServiceLevel))
                            {
                                continue;
                            }

                            var q = new BigCommerceAPI.Data.ShippingRate.Quote();

                            q.code = QuotesObj.Quotes[i].CarrierScacCode;

                            q.rate_id = "" + QuotesObj.Quotes[i].CarrierId;


                            if (!ignorePreferDeliveryService && !WebSettings.PreferDeliveryService.Contains(q.code))
                            {
                                continue;
                            }


                            string servLevelDescription = WebSettings.ServiceLevelCustomName(QuotesObj.Quotes[i].ServiceLevel, QuotesObj.Quotes[i].ServiceLevelDescription);
                            if (WebSettings.CarrierShowName)
                            {
                                q.display_name = QuotesObj.Quotes[i].CarrierName.TrimEnd('.') + " - " + servLevelDescription + " ";
                            }
                            else
                            {
                                q.display_name = servLevelDescription; // +"<br/>"+QuotesObj.Quotes[i].CarrierDescription;
                            }


                            q.cost = new BigCommerceAPI.Data.ShippingRate.Cost()
                            {
                                currency = result.TotalNetCharge.Unit.ToUpper(),
                                amount = QuotesObj.Quotes[i].NetCharge.Value
                            };

                            if (WebSettings.DeliveryAddPercent != 0)    //can add % for charge
                            {
                                q.cost.amount = q.cost.amount * WebSettings.DeliveryAddPercent;
                            }

                            q.cost.amount= (float)Math.Round(q.cost.amount);

                            q.transit_time = new BigCommerceAPI.Data.ShippingRate.Transit_Time() { units = "BUSINESS_DAYS", duration = Convert.ToInt32(QuotesObj.Quotes[i].TransitDays.Value + WebSettings.DispatchDays) };
                            q.dispatch_date = DateTime.Now.AddDays(WebSettings.DispatchDays).ToString("yyyy-MM-ddTHH:mm:sszzz");
                            q.ServiceLevel = QuotesObj.Quotes[i].ServiceLevel;


                            //sh.carrier_quotes[0].quotes[i] = q;

                            //if(listQ.FirstOrDefault(pp=>pp.code==q.code)==null)
                            //{ 
                            listQ.Add(q);
                            if (listQ.Count() == WebSettings.MaxCarrierProvidersCount)
                            {
                                break;
                            }
                            //}

                        }
                        if(listQ.Count>0)
                        {
                            break;
                        }

                        ignorePreferDeliveryService = true;

                    } while (listQ.Count > 0);

                    listQ = listQ.OrderBy(pp => pp.cost.amount).ToList();

                     List<BigCommerceAPI.Data.ShippingRate.Quote> listQQ = new List<BigCommerceAPI.Data.ShippingRate.Quote>();

                    //foreach (var sl in ServiceLevelsNeedToGo)  //skuBoxesDto
                    //{
                    //    var qServiceLevel = listQ.FirstOrDefault(cc => cc.ServiceLevel == sl);
                    //    if(qServiceLevel!=null)
                    //    {
                    //        listQQ.Add(qServiceLevel);
                    //    }
                    //}

                    // sh.carrier_quotes[0].quotes = listQQ.ToArray();
                    sh.carrier_quotes[0].quotes = listQ.ToArray();
                }

                string json = fcClient.Serialize(sh,NullValueHandling.Include,DefaultValueHandling.Include);
                 
                Utils.AddLog("ProviderController.rate","BigCommerceAPI.Data.ShippingRate.ShippingRateResponse\r\n"+json, NLog.LogLevel.Info);
              

                return this.Content(json , "application/json", System.Text.Encoding.UTF8);
           }
            catch(Exception ex)
            {
                Utils.AddLog("ProviderController.rate", ex.ToString(), NLog.LogLevel.Error);
                
                return this.Content("" , "application/json", System.Text.Encoding.UTF8);
            }

         //   return View();
        }
          public ActionResult check_connection_options()
        {
            
            LogRequest(HttpContext);
            //Request
            /*
            X-Auth-Token: {{ACCESS_TOKEN}}
            Content-Type: application/json
            Accept: application/json
            {  "connection_options": {    "account_id": "a1ty"  }}
            */

              // return error:  {   "valid": false,   "messages": [    {      "text": "Your account ID is invalid",      "type": "ERROR"    }  ]}



            //Request example {\r\n  \"connection_options\": {}\r\n}

         
            return this.Content(System.IO.File.ReadAllText(App_Data + "\\check_connection_options.json") , "application/json", System.Text.Encoding.UTF8);
           // return View();
        }
         public ActionResult  connection()
        {
            
            LogRequest(HttpContext);
           


         
            return this.Content(System.IO.File.ReadAllText(App_Data + "\\connection.json") , "application/json", System.Text.Encoding.UTF8);
           // return View();
        }

    }
}