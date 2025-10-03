using BigCommerceAPI;
using BigCommerceAPI.Data;
 
using FreightClubAPI;
using FurnitureCommon;
using FurnitureDatabase.Model;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Hosting;
using System.Web.Http;
using System.Web.Mvc;
using System.Web.Routing;
using System.Web.Services;
using System.Web.UI;
using static System.Net.Mime.MediaTypeNames;
using static System.Net.WebRequestMethods;

namespace ShipperProvider.Controllers
{
    public class ProviderController : Controller
    {
        FileStorageService _file;
        public ProviderController()
        {
            _file = new FileStorageService(App_Data);
        }

        private string App_Data
        {
            get
            {
                var _dataPath = HostingEnvironment.MapPath("~/App_Data");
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
         
            ProductSizeRepository productSizeRepository = new ProductSizeRepository();
            var skus= id.Split(',');
            var skuBoxesDto = productSizeRepository.GetCachedAllDTO(skus).Result;

            ViewBag.Message = JsonConvert.SerializeObject(skuBoxesDto);
            
            return View();
        }

        public async Task<ActionResult> Auth()
        {
            LogRequest(HttpContext);

            
            var bcapi = new BcApi( WebSettings.BigCommerceAppId,null,null,3000,    new Action( () =>{
                  Utils.AddLog("ProviderController.Auth", "PAUSE",NLog.LogLevel.Info);
                     }));
            
            var r = Request.QueryString;



            var  response = await bcapi.GetAccessTokenOAuth2(WebSettings.BigCommerceAppId,
                WebSettings.BigCommerceAppSecretId, WebSettings.BigCommerceAppRedirectUri,
                r["code"], r["scope"],r["context"]);

            if (response != null)
            {
                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

                var Shipps = new FurnitureDatabase.Model.ShippingAppSettingsBigCommerce()
                {
                    UserId = response.user.id,
                    AccessToken = response.access_token,
                    StoreId = response.context.Replace("stores/",""),
                    UserEmail = response.user.email
                };

                db.ShippingAppSettingsBigCommerceInsert(Shipps);

                var bcapi1 = new BcApi(WebSettings.BigCommerceAppId, Shipps.StoreId, Shipps.AccessToken, 30, new Action(() => {
                    Utils.AddLog("ProviderController.Auth", "PAUSE", NLog.LogLevel.Info);
                }));
                 
                //{  "carrier_id" : "auspost",  "connection" : {  "auth_key" : "yourAusPostAuthKey",  "test_mode" : false  }}
                bcapi1.CarrierCreate(WebSettings.CarrierName);
                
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
                    //HttpContext.Session["user_email"] = verifiedSignedRequest.user.email;
                    //HttpContext.Session["owner_id"] = verifiedSignedRequest.owner.id;
                    //HttpContext.Session["owner_email"] = verifiedSignedRequest.owner.email;
                    //HttpContext.Session["store_hash"] = verifiedSignedRequest.context;
 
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

            return View();
        }

           public ActionResult Uninstall(string signed_payload)
        {
             LogRequest(HttpContext);
             string error = verify(signed_payload);
            if( error == null)
            {
                ViewBag.User = CurrUser.user.email;

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

                var Shipps = new FurnitureDatabase.Model.ShippingAppSettingsBigCommerce()
                {
                    UserId = CurrUser.user.id,
                    //AccessToken =CurrUser.,
                    //StoreId =CurrUser.context,
                    UserEmail=CurrUser.user.email
                };

                var shipping = db.ShippingAppSettingsBigCommerceGet(Shipps.UserId, CurrUser.context);

                db.ShippingAppSettingsBigCommerceDelete(Shipps);
                 

            }else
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
 
         public async Task<ActionResult> rate([FromBody] BigCommerceAPI.Data.ShippingRate.ShippingRateRequest request)
        {
            try { 
            LogRequest(HttpContext);

                if (WebSettings.LocalDeliveryCostBasePayment >= 0)
                {
                   var qty = request.base_options.items.Sum(it => it.quantity);

                    //LocalDelivery(request);
                    //if  (qty<=3) // (request.base_options.items.Length <= 3)
                    //{
                        (bool flowControl, ActionResult value) = LocalDelivery(request,qty);
                        if (!flowControl)
                        {
                            return value;
                        }

                   // }
                }
                 
                FreightClubApiClient fcClient = new FreightClubApiClient(WebSettings.FreightClubAppUrl,WebSettings.FreightClubSecretId);


                var errors = new List<BigCommerceAPI.Data.ShippingRate.Message>();
                errors.Add(new BigCommerceAPI.Data.ShippingRate.Message() {
                   text = "Delivery time starts from the day the goods are shipped.", type = "INFO"
                });

             
            FreightClubApi.Data.GetRateRequest req = new FreightClubApi.Data.GetRateRequest();

            req.OrderReferenceID = "c" + request.base_options.customer.customer_id;
            req.PickupDate = DateTime.Now.AddDays(WebSettings.DispatchDays).ToShortDateString();
            req.PickupLocation = new FreightClubApi.Data.Pickuplocation();
            req.PickupLocation.City = request.base_options.origin.city;//"45218";//b&b
                
            req.PickupLocation.ZipCode = request.base_options.origin.zip;//"45218";//b&b
            req.PickupLocation.Country =request.base_options.origin.country_iso2;
            req.PickupLocation.Address1 =request.base_options.origin.street_1;
            req.PickupLocation.Address2 =request.base_options.origin.street_2;
            req.PickupLocation.LocationType = Utils.FirstCharToUpper(request.base_options.origin.address_type);
          
            req.DropOffLocation = new FreightClubApi.Data.Dropofflocation();
            req.DropOffLocation.LocationType =Utils.FirstCharToUpper(request.base_options.destination.address_type);
            req.DropOffLocation.ZipCode = request.base_options.destination.zip; //"59002";//Louisiana,Gonzales 70737  Dis=45018
            req.DropOffLocation.Address1 = request.base_options.destination.street_1;// "5678 Destination Street";
            req.DropOffLocation.Address2 = request.base_options.destination.street_2; //"Unit 101";
            req.DropOffLocation.Country = request.base_options.destination.country_iso2;
            req.DropOffLocation.City = request.base_options.destination.city;
                 
            for(int i = 0; i < request.base_options.items.Length; i++)
            {
                    int idx = request.base_options.items[i].sku.IndexOf('[');
                    if(idx>0)
                    {
                        request.base_options.items[i].sku= request.base_options.items[i].sku.Substring(0, idx);
                    }
            }

            var skus = request.base_options.items.Select(item => item.sku).ToArray();



            ProductSizeRepository productSizeRepository = new ProductSizeRepository();

            var skuBoxesDto = await productSizeRepository.GetCachedAllDTO(skus);
          
            if (skuBoxesDto == null || skuBoxesDto.Count==0)
            {
                    skuBoxesDto = productSizeRepository.GetAllDTO(skus);
            }

            var uniqSkuDB = skuBoxesDto.Select(c => c.ComplexSku).Distinct();
            var difference = skus.Except(uniqSkuDB);
            if( difference.Count()!=0)
            {
              Utils.AddLog("ProviderController.rate","Skus BC:"+String.Join(",",skus)+"  DB:"+String.Join(",",uniqSkuDB)+
                  " InitDB mlsec:"+productSizeRepository.InitTime.TotalMilliseconds,NLog.LogLevel.Error);
            }
            
               
                var  skuBoxes = productSizeRepository.GetAll(skuBoxesDto);
               
                List<FreightClubApi.Data.Box> freightBoxList = new List<FreightClubApi.Data.Box>();
                float sumPrice = 0;
                string currencyUnit = "";

               // req.Boxes 
                for (int i = 0; i < request.base_options.items.Length; i++)
                {
                     var it = request.base_options.items[i];


                    var foundSkusBoxes =  skuBoxes.FindAll(b => b.Sku == it.sku);

                    if(foundSkusBoxes.Count()==0)
                    {
                        foundSkusBoxes.Add(new Algo.SkuBoxes()
                        {
                            Sku = it.sku,
                            Category = productSizeRepository.GetSmartCategory(it.sku),
                            Boxes = new Algo.Box[] { new Algo.Box() {
                            Width= float.Parse( it.width.value),
                            Height= float.Parse( it.height.value),
                            Depth= float.Parse( it.length.value),
                            BasePrice = float.Parse( it.declared_value.amount),
                            Weight = float.Parse(it.weight.value)
                           
                            } }
                        });
                    }


                    if (foundSkusBoxes.Count > 0)
                    {
                        for (int j = 0; j < foundSkusBoxes[0].Boxes.Length; j++)
                        {
                            var fsbox = foundSkusBoxes[0].Boxes[j];
                            var box = new FreightClubApi.Data.Box();
                            box.Description = it.name;
                            int cnt = j + 1;
                            box.Sku = it.sku + "[" + cnt + "]";
                            box.Quantity = it.quantity;
                            box.Category = new FreightClubApi.Data.Category() { ID = foundSkusBoxes[0].Category }; //new FreightClubApi.Data.Category() { ID = "610" }; //???

                            float price =(float)FurnitureCommon.Utils.RoundDownToNintyNine(fsbox.BasePrice * Utils.GetPriceMultiplier( box.Sku )); ;// float.Parse(it.declared_value.amount);
                            sumPrice += price;
                            currencyUnit = it.declared_value.currency.ToUpper();
                            box.DeclaredValue = new FreightClubApi.Data.Declaredvalue()
                            {
                                Unit = currencyUnit,
                                Value = price
                            };

                            box.Dimension = new FreightClubApi.Data.Dimension()
                            {
                                Unit = (it.height.units == "in") ? ("Inch") : (it.height.units),
                                Height = fsbox.Height,//it.height.value
                                Width = fsbox.Width,
                                Length = fsbox.Depth
                            };

                            box.Weight = new FreightClubApi.Data.Weight()
                            {
                                Unit = it.weight.units.ToUpper(),
                                Value = fsbox.Weight
                            };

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
                            // req.Boxes[i] = box;
                        }//foundSkusBoxes
                    }
                }

            req.Boxes = freightBoxList.ToArray();

            req.ServiceLevel = WebSettings.RunMethodFCGetRates? "None" :"Threshold";//354 Room of choise 

            req.TotalDeclaredValue = new FreightClubApi.Data.Totaldeclaredvalue();
            req.TotalDeclaredValue.Value = sumPrice;
            req.TotalDeclaredValue.Unit = currencyUnit;
            req.Accessorials = WebSettings.Accessorials;



            Utils.AddLog("Provider.rate","FreightClubApi.Data.GetRateRequest\r\n"+fcClient.Serialize(req), NLog.LogLevel.Info);

            FreightClubApi.Data.GetRateResponse result = WebSettings.RunMethodFCGetRates ? await fcClient.GetRates(req, WebSettings.MaxTimeForRequestFreightClub):
                        await fcClient.GetRate(req, WebSettings.MaxTimeForRequestFreightClub); 
                    

            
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

            if( skuBoxesDto.FirstOrDefault(cc=>cc.IsAssembly==1)==null)
            {
              ServiceLevelsNeedToGo = WebSettings.ServiceLevelNotAssembly;
            }
            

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
                        display_name = "BB Shipping"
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

                    for (int i = 0; i < QuotesObj.Quotes.Length/*sh.carrier_quotes[0].quotes.Length*/; i++)
                    {
                        
                        if( WebSettings.IgnoreDeliveryService.Length>0 &&  WebSettings.IgnoreDeliveryService.Contains(QuotesObj.Quotes[i].CarrierScacCode))
                        {
                            continue;
                        }

                        if(! ServiceLevelsNeedToGo.Contains(QuotesObj.Quotes[i].ServiceLevel))
                        {
                            continue;
                        }

                        var q = new BigCommerceAPI.Data.ShippingRate.Quote();

                        q.code = QuotesObj.Quotes[i].CarrierScacCode;

                        q.rate_id = ""+QuotesObj.Quotes[i].CarrierId;

                        string servLevelDescription = WebSettings.ServiceLevelCustomName(QuotesObj.Quotes[i].ServiceLevel, QuotesObj.Quotes[i].ServiceLevelDescription);
                        if(WebSettings.CarrierShowName)
                        {
                            q.display_name = QuotesObj.Quotes[i].CarrierName.TrimEnd('.') + " - "+servLevelDescription+" ";  
                        }
                        else
                        {
                            q.display_name = servLevelDescription; // +"<br/>"+QuotesObj.Quotes[i].CarrierDescription;
                        }
                        

                       q.cost = new BigCommerceAPI.Data.ShippingRate.Cost() { 
                           currency =  result.TotalNetCharge.Unit.ToUpper(),
                           amount = QuotesObj.Quotes[i].NetCharge.Value  };

                        if (WebSettings.DeliveryAddPercent != 0)    //can add % for charge
                        {
                            q.cost.amount = q.cost.amount * WebSettings.DeliveryAddPercent;
                        }
                         
                        
                       q.transit_time = new BigCommerceAPI.Data.ShippingRate.Transit_Time() { units = "BUSINESS_DAYS", duration = Convert.ToInt32( QuotesObj.Quotes[i].TransitDays.Value+WebSettings.DispatchDays )};
                       q.dispatch_date = DateTime.Now.AddDays(WebSettings.DispatchDays).ToString("yyyy-MM-ddTHH:mm:sszzz");
                       q.ServiceLevel = QuotesObj.Quotes[i].ServiceLevel;


                        //sh.carrier_quotes[0].quotes[i] = q;

                        //if(listQ.FirstOrDefault(pp=>pp.code==q.code)==null)
                        //{ 
                            listQ.Add(q);
                            //if (listQ.Count() == WebSettings.MaxCarrierProvidersCount)
                            //{
                            //    break;
                            //}
                        //}
                        
                    }

                    listQ = listQ.OrderBy(pp => pp.cost.amount).ToList();

                     List<BigCommerceAPI.Data.ShippingRate.Quote> listQQ = new List<BigCommerceAPI.Data.ShippingRate.Quote>();

                    foreach (var sl in ServiceLevelsNeedToGo)  //skuBoxesDto
                    {
                        var qServiceLevel = listQ.FirstOrDefault(cc => cc.ServiceLevel == sl);
                        if(qServiceLevel!=null)
                        {
                            listQQ.Add(qServiceLevel);
                        }
                    }

                    sh.carrier_quotes[0].quotes = listQQ.ToArray();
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
 
        private (bool flowControl, ActionResult value) LocalDelivery(BigCommerceAPI.Data.ShippingRate.ShippingRateRequest request,int qty)
        {
            var listzips = _file.ReadProducts("ziprange.txt");

            if (listzips.Contains(request.base_options.destination.zip))
            {
                var shipLocal = new BigCommerceAPI.Data.ShippingRate.ShippingRateResponse();
                shipLocal.quote_id = "local"+Guid.NewGuid();
                shipLocal.messages = new BigCommerceAPI.Data.ShippingRate.Message[] {
                    new BigCommerceAPI.Data.ShippingRate.Message() {
                       text="Local delivery available",
                        type="INFO"
                    } };
                shipLocal.carrier_quotes = new BigCommerceAPI.Data.ShippingRate.Carrier_Quotes[1];
                shipLocal.carrier_quotes[0] = new BigCommerceAPI.Data.ShippingRate.Carrier_Quotes();
                shipLocal.carrier_quotes[0].carrier_info = new BigCommerceAPI.Data.ShippingRate.Carrier_Info()
                {
                    code = WebSettings.CarrierName,
                    display_name = "BB Shipping"
                };
                List<BigCommerceAPI.Data.ShippingRate.Quote> listQ = new List<BigCommerceAPI.Data.ShippingRate.Quote>();
                var q1 = new BigCommerceAPI.Data.ShippingRate.Quote();

                var costLocal = WebSettings.LocalDeliveryCostBasePayment;
                if (qty > WebSettings.LocalDeliveryCostBaseLimit )
                {
                    costLocal += (qty - WebSettings.LocalDeliveryCostBaseLimit) * WebSettings.LocalDeliveryCostForExtraProduct;
                }


                q1.code = "own";
                q1.rate_id = "1";
                q1.display_name = "Local(20 mil)";
                q1.cost = new BigCommerceAPI.Data.ShippingRate.Cost()
                {
                    currency = "USD",
                    amount = costLocal
                };
                q1.transit_time = new BigCommerceAPI.Data.ShippingRate.Transit_Time() { units = "BUSINESS_DAYS", duration = WebSettings.DispatchDays };
                q1.dispatch_date = DateTime.Now.AddDays(WebSettings.DispatchDays).ToString("yyyy-MM-ddTHH:mm:sszzz");



                listQ.Add(q1);
                shipLocal.carrier_quotes[0].quotes = listQ.ToArray();

                string jsonlocal = new FreightClubApiClient("", "").Serialize(shipLocal, NullValueHandling.Include, DefaultValueHandling.Include);

                Utils.AddLog("ProviderController.rate Local", "BigCommerceAPI.Data.ShippingRate.ShippingRateResponse\r\n" + jsonlocal, NLog.LogLevel.Info);

                return (flowControl: false, value: this.Content(jsonlocal, "application/json", System.Text.Encoding.UTF8));
            }

            return (flowControl: true, value: null);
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