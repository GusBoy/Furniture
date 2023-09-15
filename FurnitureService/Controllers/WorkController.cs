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
using FurnitureCommon;

namespace FurnitureService.Controllers
{
    
   public class WorkController : ApiController
    {
        private static Dictionary<string, FSTask> fstasks = new Dictionary<string, FSTask>();

        private string GetLogin()
        {
            var headers = Request.Headers;
                string login = "";
                if (headers.Contains("Client_Id"))
                {
                    login = headers.GetValues("Client_Id").First();
                }
            return login;
        }

        private bool HasAccess(string domain)
        {
             var login = GetLogin();

                bool access = false;
                foreach(var d in SSettings.BigcommerceSettings)
                {
                    if(d.ContainsLogin(login) && domain ==d.Domain)
                    {
                        access = true;break;
                    }
                }
            return access;
        }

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
                Program.LogIt(Program.LogType.Info, "WorkController.RunFilter "+id,log );
               
                if( HasAccess(id)== false)
                {
                    Program.LogIt(Program.LogType.Error, "WorkController.RunFilter "+id +" access denied.",log );
                    return Request.CreateResponse(HttpStatusCode.OK,"Access denied for this domain", Configuration.Formatters.JsonFormatter);
                }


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
        [HttpGet] //http://localhost:8090/api/Work/StatusFilter/orange5
        public HttpResponseMessage StatusFilter(string id)
        {
            string log = "WorkController";
            try
            {
                

                Program.LogIt(Program.LogType.Info, "WorkController.StatusFilter "+id,log );
                if(HasAccess(id)== false)
                {
                    Program.LogIt(Program.LogType.Error, "WorkController.StatusFilter "+id +" access denied.",log );
                    return Request.CreateResponse(HttpStatusCode.OK,"Access denied for this domain", Configuration.Formatters.JsonFormatter);
                }


                if (fstasks.ContainsKey(id))
                {
                    if (fstasks[id].BusySince!=DateTime.MinValue)
                    {
                        return Request.CreateResponse(HttpStatusCode.OK,"Running since "+fstasks[id].BusySince, Configuration.Formatters.JsonFormatter);
                    }
                    else
                    {
                        return Request.CreateResponse(HttpStatusCode.OK,"Not running", Configuration.Formatters.JsonFormatter);
                    }
                }
                return Request.CreateResponse(HttpStatusCode.OK,"Can not find domain", Configuration.Formatters.JsonFormatter);
            }catch(Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "WorkController.StatusFilter: "+id+"\r\n"+ex.ToString(),log );
                return Request.CreateResponse(HttpStatusCode.OK, ex.Message, Configuration.Formatters.JsonFormatter);
            }
         }

         [HttpGet] //http://localhost:8090/api/Work/StatusFilter/orange5
        public HttpResponseMessage StatusFilter()
        {
            string log = "WorkController";
            try
            {
                var login = GetLogin();

                Program.LogIt(Program.LogType.Info, "WorkController.StatusFilter ",log );
                List<DomainsInfo> domains = new List<DomainsInfo>();

                foreach (var dom in SSettings.BigcommerceSettings)
                {
                    if (fstasks.ContainsKey(dom.Domain) && dom.ContainsLogin(login) )
                    {
                        DomainsInfo newdom = new DomainsInfo();
                        newdom.Domain = dom.Domain;
                        newdom.Name = dom.Name;
                        newdom.WebDavPath = dom.WebDavPath;
                        if(fstasks[dom.Domain].BusySince != DateTime.MinValue)
                        {
                            newdom.Status = "Running since " + fstasks[dom.Domain].BusySince.ToString();                          
                        }else
                        {
                            newdom.Status = "Not running";
                        }
                        newdom.LastUpdated = "---";
                        domains.Add(newdom);
                    }

                } 
                return Request.CreateResponse(HttpStatusCode.OK,domains, Configuration.Formatters.JsonFormatter);
            }catch(Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "WorkController.StatusFilter: "+"\r\n"+ex.ToString(),log );
                return Request.CreateResponse(HttpStatusCode.OK, ex.Message, Configuration.Formatters.JsonFormatter);
            }
         }

        [HttpGet]
        public HttpResponseMessage GetFilterDomains()
        {
              string log = "WorkController";
            try
            {
                  var login = GetLogin();

                List<DomainsInfo> domains = new List<DomainsInfo>();
                 foreach(var d in SSettings.BigcommerceSettings)
                {
                    if (d.ContainsLogin(login))
                    {
                        domains.Add(new DomainsInfo()
                        {
                            Name = d.Name,
                            Domain = d.Domain,
                            WebDavPath = d.WebDavPath,
                            DontAddCatsToFilter = d.DontAddCatsToFilter,
                            DontLoadProductsFromSubCats = d.DontLoadProductsFromSubCats
                        });
                    }
                }
               
                Program.LogIt(Program.LogType.Info, "WorkController.GetDomains",log );

                return Request.CreateResponse(HttpStatusCode.OK,domains, Configuration.Formatters.JsonFormatter);
            }
            catch (Exception ex)
            {
                   Program.LogIt(Program.LogType.Error, "WorkController.GetDomains "+ex.ToString() ,log );
            }

            return Request.CreateResponse(HttpStatusCode.OK, "Can't find GetDomains", Configuration.Formatters.JsonFormatter);

        }

    }
}
