using FilterAppWeb.Controllers;
using FilterAppWeb.Models;
using FurnitureCommon;
using FurnitureCommon.Filters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace FilterAppWeb.ViewModel
{
    public class FilterAppViewModel
    {      
        public bool WasInstalled { get; set; } = false;
        public bool WasStarted { get; set; } = false;
        public bool IsInStore { get; set; } = false;
        public string SortingValue { get; set; }
        public string WebDavUser { get; set; }
        public string WebDavToken { get; set; }
        public string WebDavPath { get; set; }
        public string StoreId { get; set; }
        public FilterSettings FilterSettings { get; set; }     
        public BigcommerceSetting BigcommerceSetting;

        public FilterAppViewModel()        {
            FilterSettings = new FilterSettings();
        }
    }
}