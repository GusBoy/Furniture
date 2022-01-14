using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Drawing;
using System.Threading.Tasks;
using System.Web.Http;
using System.Drawing.Printing;
using System.Net;
using FurnitureService;

namespace FurnitureService.Controllers
{
    
   public class WorkController : ApiController
    {

        private void Message(string message)
        {
            if (Environment.UserInteractive)
            {
                Console.WriteLine(message);
            }
        }

        [HttpGet] //http://localhost:8090/api/Print/Barcode/*FM%201001
        public HttpResponseMessage Barcode(string barcodes,string printer,int cpy)
        {
            try
            {
              

                Console.WriteLine("Barcode for print:" + barcodes);

            }catch(Exception ex)
            {
                if (Environment.UserInteractive)
                {
                    Console.WriteLine(ex.ToString());
                }

                return Request.CreateResponse(HttpStatusCode.OK, ex.Message, Configuration.Formatters.JsonFormatter);
            }

            return Request.CreateResponse(HttpStatusCode.OK,"NO", Configuration.Formatters.JsonFormatter);
        }

        [HttpGet]
        public HttpResponseMessage GetPrinters()
        {
            try
            {
                List<string> printers = new List<string>();

            foreach (var p in PrinterSettings.InstalledPrinters)
            {
                printers.Add(p as string);
            }

            Console.WriteLine("Get printers:" + String.Join(",",printers));
             
            return Request.CreateResponse(HttpStatusCode.OK, printers.ToArray(), Configuration.Formatters.JsonFormatter);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }

            return Request.CreateResponse(HttpStatusCode.OK, "Can't find printers", Configuration.Formatters.JsonFormatter);

        }

    }
}
