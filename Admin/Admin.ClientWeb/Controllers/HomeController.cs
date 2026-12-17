using Admin.Hosting.Legacy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Caching;
using CsvHelper.Configuration;
using System.Globalization;
using CsvHelper;
using ClientWeb.Code;
using System.Threading.Tasks;
 
using RepoDb.Extensions;
using FurnitureCommon;
using ClientWeb.Models;


namespace ClientWeb.Controllers
{
    [Authorize]
    public class HomeController : LegacyController
    {
        private string GetIp()
        {
            string ip = "";
            try
            {
                ip = Request.Headers["X-Forwarded-For"].ToString();
                if (string.IsNullOrEmpty(ip))
                {
                    ip = HttpContext.Connection.RemoteIpAddress?.ToString();
                }
            }
            catch
            {

            }

            return ip;
        }

        private int HasAshleyPwd()
        {
            if (User.Identity.IsAuthenticated)
            {
                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                return db.AshleyPwdCustomerGet(User.Identity.Name);
            }
            return 0;
        }

        [Authorize]
        [HttpGet]
        public ActionResult AshleyLogin()
        {
            ViewBag.HasAshleyPwd = HasAshleyPwd();

            return View(new LoginViewModel());
        }
         [Authorize]
        [HttpGet]
        public ActionResult AshleyLoginUpdated()
        {
            ViewBag.HasAshleyPwd = HasAshleyPwd();

            return View();
        }
        
        [Authorize]
        [HttpPost]
        public ActionResult AshleyLogin(LoginViewModel model, string returnUrl)
        {
              ViewBag.HasAshleyPwd = HasAshleyPwd();

            if (ModelState.IsValid)
            {
                if( String.IsNullOrEmpty(model.Login))
                {
                      ModelState.AddModelError("", "The user name or password provided is incorrect.");
                      
                        return View(model);
                }

                  if(  model.Pwd != model.Pwd1)
                {
                      ModelState.AddModelError("", "The user password is mismatch");
                      
                        return View(model);
                }


                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

                db.AshleyPwdCustomerUpdate(model.Login, model.Pwd, User.Identity.Name, GetIp());
               
                return Redirect("AshleyLoginUpdated");
                               
            }

            return View(model);
        }


        [Authorize]
        public async Task<ActionResult> Index()
        {
             List<DomainsInfo> domains = new List<DomainsInfo>();
            try
            {
                ViewBag.HasAshleyPwd = HasAshleyPwd();

               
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
                    ViewBag.MessageException = "Unable to connect to the remote server";
                }else
                {
                       ViewBag.MessageException = "There is an error";
                    // The stack trace no longer goes into the page source (it is still logged below).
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