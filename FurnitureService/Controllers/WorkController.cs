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
using FurnitureFilter;

namespace FurnitureService.Controllers
{
    
   public class WorkController : ApiController
    {
        private static Dictionary<string, FSTask> fstasks = new Dictionary<string, FSTask>();

        public WorkController()
        {
            string log = "WorkController";
            try
            {
                var bigcs = SSettings.BigcommerceSettings;

                foreach (var bigc in bigcs)
                {
                    if (!fstasks.ContainsKey(bigc.Domain))
                    {
                        FSTask BigCommerceFilters = new FSTask(TimeSpan.MaxValue);
                        BigCommerceFilters.action = new Action(() =>
                        {
                            new FilterBuilder().Start(bigc.Domain, log);
                            Program.LogIt(Program.LogType.Info, "WorkController.Loaded: " + bigc.Domain, log);
                        });
                        fstasks.Add(bigc.Domain, BigCommerceFilters);
                    }
                }
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "WorkController.Loaded: " + ex.ToString(), log);

            }
        }
       

        [HttpGet] //http://localhost:8090/api/Work/RunFilter/nashcofurniture
        public HttpResponseMessage RunFilter(string id)
        {
            string log = "WorkController";
            try
            {
                Program.LogIt(Program.LogType.Info, "WorkController.Run "+id,log );

                if (fstasks.ContainsKey(id))
                {
                    if (fstasks[id].BusySince!=DateTime.MinValue)
                    {

                        return Request.CreateResponse(HttpStatusCode.OK,"Running since "+fstasks[id].BusySince, Configuration.Formatters.JsonFormatter);
                    }
                    else
                    {
                        fstasks[id].ExecuteBegin(null, null);
                        return Request.CreateResponse(HttpStatusCode.OK,"Executed", Configuration.Formatters.JsonFormatter);
                    }
                    
                     
                }
            
                return Request.CreateResponse(HttpStatusCode.OK,"Can not find domain", Configuration.Formatters.JsonFormatter);
     

                 
            }catch(Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "WorkController.RunFilter: "+id+"\r\n"+ex.ToString(),log );

                return Request.CreateResponse(HttpStatusCode.OK, ex.Message, Configuration.Formatters.JsonFormatter);
            }

         }

        [HttpGet]
        public HttpResponseMessage GetDomains()
        {
            try
            {
                 
            return Request.CreateResponse(HttpStatusCode.OK, "GetDomains", Configuration.Formatters.JsonFormatter);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }

            return Request.CreateResponse(HttpStatusCode.OK, "Can't find GetDomains", Configuration.Formatters.JsonFormatter);

        }

    }
}
