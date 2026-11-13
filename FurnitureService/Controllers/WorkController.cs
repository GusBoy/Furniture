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

        public static List<FurnitureDatabase.Model.SkuBoxesDTO> skuBoxesDTOs = null;

        private string GetLogin()
        {
            var headers = Request.Headers;
                string login = "";
                if (headers.Contains("login"))
                {
                    login = headers.GetValues("login").First();
                }
            return login;
        }  

        private string GetClientId()
        {
            var headers = Request.Headers;
                string login = "";
                if (headers.Contains("Client_Id"))
                {
                    login = headers.GetValues("Client_Id").First();
                }
            return login;
        }


        private bool HasAccess()
        {

            var clientId = GetClientId();

            bool access = false;
            if (clientId == SSettings.SecretKeyToRunFurnitureService)
            {
                access = true;
            }
            return access;
        }

        public WorkController()
        {
            string log = "WorkController";
            try
            {
                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                var bigcs = db.GetAllFilterAppSetting(); //SSettings.BigcommerceSettings;

                foreach (var bigc in bigcs)
                {
                    if (!fstasks.ContainsKey(bigc.StoreId))
                    {
                        FSTask BigCommerceFilters = new FSTask(TimeSpan.MaxValue);
                        BigCommerceFilters.action = new Action(() =>
                        {
                            FurnitureService.Filter.FeedRun.Start(bigc.StoreId, log);
                            Program.LogIt(Program.LogType.Info, "WorkController.Loaded: " + bigc.StoreId, log);
                        });
                        fstasks.Add(bigc.StoreId, BigCommerceFilters);
                    }
                }
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "WorkController.Loaded: " + ex.ToString(), log);

            }
        }

         [HttpPost] //http://localhost:8090/api/Work/GetBoxes/{skus}
        public HttpResponseMessage GetBoxes([FromBody]string [] skus)   //storeID
        {
            
            string log = "WorkController";
            try
            {
                Program.LogIt(Program.LogType.Info, "WorkController.GetBoxes " + String.Join(",",skus), log);

                if (HasAccess() == false)
                {
                    Program.LogIt(Program.LogType.Error, "WorkController.GetBoxes  " + skus + " access denied.", log);
                    return Request.CreateResponse(HttpStatusCode.OK, "Access denied for this domain", Configuration.Formatters.JsonFormatter);
                }
                 
                var boxObjs = skuBoxesDTOs.FindAll(s => skus.Contains(s.ComplexSku));

                if (boxObjs != null && boxObjs.Count>0)
                {
                   // string json = Newtonsoft.Json.JsonConvert.SerializeObject(boxObjs);

                    return Request.CreateResponse(HttpStatusCode.OK, boxObjs, Configuration.Formatters.JsonFormatter);
                }

                return Request.CreateResponse(HttpStatusCode.OK, "Can not find domain", Configuration.Formatters.JsonFormatter);

            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "WorkController.GetBoxes: " + skus + "\r\n" + ex.ToString(), log);

                return Request.CreateResponse(HttpStatusCode.OK, ex.Message, Configuration.Formatters.JsonFormatter);
            }

        }


        [HttpGet] //http://localhost:8090/api/Work/RunFilter/nashcofurniture
        public HttpResponseMessage RunFilter(string id)   //storeID
        {
            string log = "WorkController";
            try
            {
                Program.LogIt(Program.LogType.Info, "WorkController.RunFilter " + id, log);

                if (HasAccess() == false)
                {
                    Program.LogIt(Program.LogType.Error, "WorkController.RunFilter storeId " + id + " access denied.", log);
                    return Request.CreateResponse(HttpStatusCode.OK, "Access denied for this domain", Configuration.Formatters.JsonFormatter);
                }
             
                string login = GetLogin();
               var settings =  new FurnitureDatabase.FDatabase().GetAllFilterAppSetting();
                   if(settings.FirstOrDefault(cc=>cc.StoreId==id && cc.Logins==GetLogin())==null)
                { 
                   Program.LogIt(Program.LogType.Error, "WorkController.RunFilter storeId "+id +" and login "+login+" access denied.",log );
                    return Request.CreateResponse(HttpStatusCode.OK,"Access denied for this domain", Configuration.Formatters.JsonFormatter);
                }


                if (fstasks.ContainsKey(id))
                {
                    if (fstasks[id].BusySince != DateTime.MinValue)
                    {

                        return Request.CreateResponse(HttpStatusCode.OK, "Running since " + fstasks[id].BusySince, Configuration.Formatters.JsonFormatter);
                    }
                    else
                    {
                        fstasks[id].ExecuteBegin(null, null);
                        return Request.CreateResponse(HttpStatusCode.OK, "Executed", Configuration.Formatters.JsonFormatter);
                    }
                }

                return Request.CreateResponse(HttpStatusCode.OK, "Can not find domain", Configuration.Formatters.JsonFormatter);

            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "WorkController.RunFilter: " + id + "\r\n" + ex.ToString(), log);

                return Request.CreateResponse(HttpStatusCode.OK, ex.Message, Configuration.Formatters.JsonFormatter);
            }

        }
        [HttpGet] //http://localhost:8090/api/Work/StatusFilter/orange5
        public HttpResponseMessage StatusFilter(string id)
        {
            string log = "WorkController";
            try
            {


                Program.LogIt(Program.LogType.Info, "WorkController.StatusFilter " + id, log);
                if (HasAccess() == false)
                {
                    Program.LogIt(Program.LogType.Error, "WorkController.StatusFilter " + id + " access denied.", log);
                    return Request.CreateResponse(HttpStatusCode.OK, "Access denied for this domain", Configuration.Formatters.JsonFormatter);
                }
                string login = GetLogin();
                var settings = new FurnitureDatabase.FDatabase().GetAllFilterAppSetting();
                if (settings.FirstOrDefault(cc => cc.StoreId == id && cc.Logins == GetLogin()) == null)
                {
                    Program.LogIt(Program.LogType.Error, "WorkController.RunFilter storeId " + id + " and login " + login + " access denied.", log);
                    return Request.CreateResponse(HttpStatusCode.OK, "Access denied for this domain", Configuration.Formatters.JsonFormatter);
                }
               

                if (fstasks.ContainsKey(id))
                {
                    if (fstasks[id].BusySince != DateTime.MinValue)
                    {
                        return Request.CreateResponse(HttpStatusCode.OK, "Running since " + fstasks[id].BusySince, Configuration.Formatters.JsonFormatter);
                    }
                    else
                    {
                        return Request.CreateResponse(HttpStatusCode.OK, "Not running", Configuration.Formatters.JsonFormatter);
                    }
                }
                return Request.CreateResponse(HttpStatusCode.OK, "Can not find domain", Configuration.Formatters.JsonFormatter);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "WorkController.StatusFilter: " + id + "\r\n" + ex.ToString(), log);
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

                Program.LogIt(Program.LogType.Info, "WorkController.StatusFilter ", log);
                List<DomainsInfo> domains = new List<DomainsInfo>();

                
               var settings =  new FurnitureDatabase.FDatabase().GetAllFilterAppSetting();
              


                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                var bigcs = settings;

                foreach (var dom in bigcs)
                {
                    if (fstasks.ContainsKey(dom.StoreId) &&   dom.Logins == login )
                    {
                        DomainsInfo newdom = new DomainsInfo();
                        newdom.Domain = dom.Domain;
                        newdom.Name = dom.Name;
                        newdom.StoreID = dom.StoreId;
                        newdom.WebDavPath = dom.WebDavPath;
                        if (fstasks[dom.StoreId].BusySince != DateTime.MinValue)
                        {
                            newdom.Status = "Running since " + fstasks[dom.StoreId].BusySince.ToString();
                        }
                        else
                        {
                            newdom.Status = "Not running";
                        }
                        newdom.LastUpdated = "---";
                        domains.Add(newdom);
                    }

                }
                return Request.CreateResponse(HttpStatusCode.OK, domains, Configuration.Formatters.JsonFormatter);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "WorkController.StatusFilter: " + "\r\n" + ex.ToString(), log);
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

                  var settings =  new FurnitureDatabase.FDatabase().GetAllFilterAppSetting();

                List<DomainsInfo> domains = new List<DomainsInfo>();

                 foreach(var d in settings)
                {
                    if (d.Logins==login)
                    {
                        domains.Add(new DomainsInfo()
                        {
                            Name = d.Name,
                            Domain = d.Domain,
                            StoreID=d.StoreId,
                            WebDavPath = d.WebDavPath,
                            DontAddCatsToFilter = d.DontAddCatsToFilter,
                            DontLoadProductsFromSubCats = d.DontLoadProductsFromSubCats
                        });
                    }
                }

                Program.LogIt(Program.LogType.Info, "WorkController.GetDomains", log);

                return Request.CreateResponse(HttpStatusCode.OK, domains, Configuration.Formatters.JsonFormatter);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "WorkController.GetDomains " + ex.ToString(), log);
            }

            return Request.CreateResponse(HttpStatusCode.OK, "Can't find GetDomains", Configuration.Formatters.JsonFormatter);

        }

    }
}
