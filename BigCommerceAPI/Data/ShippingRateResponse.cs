using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data.ShippingRate
{
    /// <summary>
    /// {
//  "quote_id": "example_quote",
//  "messages": [],
//  "carrier_quotes": [
//    {
//      "carrier_info": {
//        "code": "carrier_400",
//        "display_name": "BandB Shipping "
//      },
//      "quotes": [
//        {
//          "code": "a1",
//          "rate_id": "aaa1",
//          "display_name": "Method 1",
//          "cost": {
//            "currency": "USD",
//            "amount": 222.35
//          },
//          "transit_time": {
//            "units": "BUSINESS_DAYS",
//            "duration": 1
//          },
//          "dispatch_date": "2023-04-29T00:00:00-05:00"
//        },
//        {
//          "code": "a2",
//          "rate_id": "aaa3",
//          "display_name": "Method 2",
//          "cost": {
//            "currency": "USD",
//            "amount": 220.98
//          },
//          "transit_time": {
//            "units": "BUSINESS_DAYS",
//            "duration": 1
//          },
//          "dispatch_date": "2023-04-30T00:00:00-05:00"
//        }
//      ]
//    }
//  ]
//}

    /// </summary>



    public class ShippingRateResponse
    {
        public string quote_id { get; set; }
        public Message [] messages { get; set; }
        public Carrier_Quotes[] carrier_quotes { get; set; }
    }

    public class Carrier_Quotes
    {
        public Carrier_Info carrier_info { get; set; }
        public Quote[] quotes { get; set; }
    }

      public class Message
    {
        public string text { get; set; }
        /// <summary>
        /// INFO | WARNING | ERROR
        /// </summary>
        public string type { get; set; }
    }

    public class Carrier_Info
    {
        public string code { get; set; }
        public string display_name { get; set; }
    }

    public class Quote
    {
        public string code { get; set; }
        public string rate_id { get; set; }
        public string display_name { get; set; }
        public Cost cost { get; set; }
        public Transit_Time transit_time { get; set; }
        public string dispatch_date { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public string ServiceLevel { get; set; }
    }

    public class Cost
    {
        public string currency { get; set; }
        public float amount { get; set; }
    }

    public class Transit_Time
    {
        public string units { get; set; }
        public int duration { get; set; }
    }



}
