using BigCommerceAPI.Data;
using ShipperProviderIndependence.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShipperProviderIndependence
{
    public class LoadSkusViewModel
    {
       
        public string SkusInput { get; set; }

        
        public List<ProductViewModel> Products { get; set; } = new List<ProductViewModel>();
    }
}