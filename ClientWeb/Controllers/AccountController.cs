using ClientWeb.Code;
using ClientWeb.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;

namespace ClientWeb.Controllers
{
    public class AccountController : Controller
    {

        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();

          return RedirectToAction("Login", "Account");
        }

        // GET: Account
         [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {

            ViewBag.ReturnUrl = returnUrl;
            return View(new LoginViewModel());
        }

        [AllowAnonymous]
        public ActionResult Register(string returnUrl)
        {

            ViewBag.ReturnUrl = returnUrl;
            return View(new RegisterViewModel());
        }

        //[AllowAnonymous]
        //[HttpPost]
        //public ActionResult Register([System.Web.Http.FromBody] RegisterViewModel model, string returnUrl)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        if( String.IsNullOrEmpty(model.Customer))
        //        {
        //              ModelState.AddModelError("", "The user name or password provided is incorrect.");
        //              return View(model);
        //        }
                 
        //        //var db = new FurnitureDatabase.FDatabase();

        //        //var exist = db.AshleyCustomerGetByNumber(model.Customer);
        //        //if(exist!=null)
        //        //{
        //        //     ModelState.AddModelError("", "The user already registred.");
        //        //     return View(model);
        //        //}

        //        //using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, model.Customer,
        //        //SSettings.AshleyClientId, SSettings.AshleyUserPassword,
        //        //SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
        //        //{

        //            //if (model.Pwd == model.Login + DateTime.Now.Minute.ToString("00") + DateTime.Now.Minute.ToString("00"))
        //            //{
        //                FormsAuthentication.SetAuthCookie(model.Customer, true);
        //                if (Url.IsLocalUrl(returnUrl))
        //                {
        //                    return Redirect(returnUrl);
        //                }
        //                else
        //                {
        //                    return RedirectToAction("Index", "Home");
        //                }
        //            //}
        //            //else
        //            //{
        //            //    ModelState.AddModelError("", "The user name or password provided is incorrect.");
        //            //}
        //      //  }
        //    }
        //    return View(model);
        //}


        [AllowAnonymous]
        [HttpPost]
        public ActionResult Login([System.Web.Http.FromBody] LoginViewModel model, string returnUrl)
        {
            if (ModelState.IsValid)
            {
                if( String.IsNullOrEmpty(model.Login))
                {
                      ModelState.AddModelError("", "The user name or password provided is incorrect.");
                      return View(model);
                }

                if (FormsAuthentication.Authenticate(model.Login, model.Pwd))
                {
                    FormsAuthentication.SetAuthCookie(model.Login, true);
                    if (Url.IsLocalUrl(returnUrl))
                    {

                        return Redirect(returnUrl);

                    }
                    else
                    {
                        return RedirectToAction("Index", "Home");
                    }
                }
                else
                {
                     ModelState.AddModelError("", "The user name or password provided is incorrect.");
                }
                //if (model.Pwd == model.Login + DateTime.Now.Minute.ToString("00")+DateTime.Now.Minute.ToString("00") )
                //{
                  
                //}
                //else
                //{
                   
                //}
            }
            return View(model);
        }

    }
}