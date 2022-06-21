using Furniture5.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;

namespace Furniture5.Controllers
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

                if (model.Pwd == model.Login + DateTime.Now.Minute.ToString("00")+DateTime.Now.Minute.ToString("00") )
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
            }
            return View(model);
        }

    }
}