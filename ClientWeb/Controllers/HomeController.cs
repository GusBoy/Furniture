using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Mvc;
using System.Runtime.Caching;
using CsvHelper.Configuration;
using System.Globalization;
using CsvHelper;
using ClientWeb.Code;
using System.Threading.Tasks;
 
using RepoDb.Extensions;
using FurnitureCommon;

namespace ClientWeb.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        [Authorize]
        public async Task<ActionResult> Index()
        {
             List<DomainsInfo> domains = new List<DomainsInfo>();
            try
            {
               
                Orange5ServiceAPI api = new Orange5ServiceAPI();
                 domains = await api.GetStatusFilter(this.User.Identity.Name);

                foreach(var d in domains)
                {
                    try
                    {
                        DateTime? updated = (await api.GetUrlStats(d.WebDavPath)).Updated;
                        if (updated != null)
                        {
                            d.LastUpdated =  updated.Value.ToString("MM/dd/yyyy hh:mm tt");
                        }
                    }catch(Exception exx)
                    {
                          Utils.AddLog("Index",exx.ToString(), NLog.LogLevel.Error);
                        d.LastUpdated = "Can't get stats";
                    }
                    
                }


                return View(domains);
            }catch(Exception ex)
            {
                if (ex.ToString().Contains("Unable to connect to the remote server"))
                {
                    ViewBag.Message = "Unable to connect to the remote server";
                }else
                {
                       ViewBag.Message = "There is an error";
                }
                Utils.AddLog("Index",ex.ToString(), NLog.LogLevel.Error);
            }

            return View(domains);
          //  return View(domains.FindAll(c=>c.Domain!="orange5").ToList());
        }
        [Authorize]
        public async Task<ActionResult> Start(string id)
        {
            try
            {
                Orange5ServiceAPI api = new Orange5ServiceAPI();
                string result = await api.RunFilter(id,User.Identity.Name);
            }catch(Exception ex)
            {
                Utils.AddLog("Start","id:"+id+" "+ ex.ToString(), NLog.LogLevel.Error);
                 ViewBag.Message = "There is an error. Can not start action";
                return View();
            }

            return  RedirectToAction("Index");
        }

    }
}