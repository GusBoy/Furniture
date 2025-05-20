using BigCommerceAPI.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShipperProviderIndependence.Models
{
    public class ProductViewModel
    {
            public int id { get; set; }
            public string name { get; set; }
            public string price { get; set; }

            public ProductImage[] images { get; set; }

            public double weight { get; set; }

            public string sku { get; set; }

            public double width { get; set; }
            public double depth { get; set; }
            public double height { get; set; }

            public float? cost_price { get; set; }
            public string upc { get; set; }
            public Custom_Url custom_url { get; set; }
    }
}