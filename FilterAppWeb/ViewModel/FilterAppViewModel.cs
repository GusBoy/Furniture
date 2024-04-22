using FilterAppWeb.Controllers;
using FilterAppWeb.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace FilterAppWeb.ViewModel
{
    public class FilterAppViewModel
    {
        public bool On { get; set; } = false;
        public bool WasInstalled { get; set; } = false;
        public bool WasStarted { get; set; } = false;
        public string SortingValue { get; set; }
        public string WebDavUser { get; set; }// = "usicov@gmail.com";
        public string WebDavToken { get; set; }// = "c5a01edb539d572c0610a879a4fbd7394bf70525";
        public string WebDavPath { get; set; }// = "https://orange5.mybigcommerce.com/dav";
        public IList<CheckBoxModel> FiltersViewModels;
        public IList<CheckBoxModel> RangesViewModels;
        public IList<SelectListItem> RatingList;

        public FilterAppViewModel()
        {
            FiltersViewModels = new List<CheckBoxModel>();
            RangesViewModels = new List<CheckBoxModel>();
            RatingList = new List<SelectListItem>();
        }
    }
}