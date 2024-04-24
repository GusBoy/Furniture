using BigCommerceAPI;
using BigCommerceAPI.Data;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using static System.Net.Mime.MediaTypeNames;

namespace ShipperProvider.Controllers
{
    public class ProviderController : Controller
    {
        private string  App_Data
        {
            get
            {
                return   Path.Combine(HttpContext.Request.PhysicalApplicationPath, "App_Data"); 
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


        public ActionResult Index()
        {
           

            return View();
        }

        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";

            return View();
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";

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

                var prod = bcapi1.ProductGetById(137474);

                  
                //{  "carrier_id" : "auspost",  "connection" : {  "auth_key" : "yourAusPostAuthKey",  "test_mode" : false  }}
                bcapi1.CarrierCreate("carrier_400");
                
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

                db.ShippingAppSettingsBigCommerceDelete(Shipps);
            

            }else
            {
                ViewBag.Error = error;
            }

            return View();
        }

   
 
         public ActionResult rate()
        {
            LogRequest(HttpContext);

           
            return this.Content(System.IO.File.ReadAllText(App_Data + "\\RateResponse1.json") , "application/json", System.Text.Encoding.UTF8);
           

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