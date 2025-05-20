using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShipperProviderIndependence
{
    public class ShippingAppSettingsBigCommerce
    {
        public int UserId { get; set; }
        public string StoreId { get; set; }
        public string UserEmail { get; set; }
        public string AccessToken { get; set; }
    }
}