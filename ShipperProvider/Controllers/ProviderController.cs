using BigCommerceAPI;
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

        public ActionResult Auth()
        {
            LogRequest(HttpContext);

               //var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause
               //     ,  new Action( () =>{
               //         Program.LogIt(Program.LogType.Info, "Pause Req:" + SSettings.ExportBigCommercePause + " Threads:" + SSettings.ExportBigCommerceThreadCount, log);
               //      })
               //     );
            var bcapi = new BcApi( null,null,null,3000,
                  Utils.AddLog("BCRequest", "message",NLog.LogLevel.Info);
                       
                     })
                    );
           

            return View();
        }

          public ActionResult Load()
        {
             LogRequest(HttpContext);


            return View();
        }

           public ActionResult Uninstall()
        {
             LogRequest(HttpContext);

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