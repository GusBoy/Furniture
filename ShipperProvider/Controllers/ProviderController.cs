using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace ShipperProvider.Controllers
{
    public class ProviderController : Controller
    {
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


            return View();
        }
          public ActionResult check_connection_options()
        {
            
            LogRequest(HttpContext);


            return View();
        }
    }
}