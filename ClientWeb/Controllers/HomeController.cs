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



namespace ClientWeb.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        [Authorize]
        public async Task<ActionResult> Index()
        {

            Orange5ServiceAPI api = new Orange5ServiceAPI();
            var domains = await api.GetDomains();


            return View(domains);
        }

    }
}