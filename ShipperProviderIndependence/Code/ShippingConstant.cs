using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShipperProviderIndependence
{
    public static class ShippingConstants
    {
        /// <summary>
        /// Full JSON payload for carrier quotes.
        /// </summary>
        public const string QuoteJson = @"{
  ""quote_id"": ""972610413"",
  ""messages"": [
    {
      ""text"": ""Delivery time starts from the day the goods are shipped."",
      ""type"": ""INFO""
    }
  ],
  ""carrier_quotes"": [
    {
      ""carrier_info"": {
        ""code"": ""carrier_500"",
        ""display_name"": ""Boats Shipping""
      },
      ""quotes"": [
        {
          ""code"": ""MWBD"",
          ""rate_id"": ""115"",
          ""display_name"": ""Threshold"",
          ""cost"": {
            ""currency"": ""USD"",
            ""amount"": 884.415
          },
          ""transit_time"": {
            ""units"": ""BUSINESS_DAYS"",
            ""duration"": 15
          },
          ""dispatch_date"": ""2025-06-02T16:12:09-04:00""
        },
        {
          ""code"": ""MWBD"",
          ""rate_id"": ""115"",
          ""display_name"": ""White Glove"",
          ""cost"": {
            ""currency"": ""USD"",
            ""amount"": 904.04895
          },
          ""transit_time"": {
            ""units"": ""BUSINESS_DAYS"",
            ""duration"": 15
          },
          ""dispatch_date"": ""2025-06-02T16:12:09-04:00""
        },
        {
          ""code"": ""ESTES"",
          ""rate_id"": ""22"",
          ""display_name"": ""Threshold"",
          ""cost"": {
            ""currency"": ""USD"",
            ""amount"": 907.969849
          },
          ""transit_time"": {
            ""units"": ""BUSINESS_DAYS"",
            ""duration"": 19
          },
          ""dispatch_date"": ""2025-06-02T16:12:09-04:00""
        },
        {
          ""code"": ""SCKW"",
          ""rate_id"": ""118"",
          ""display_name"": ""Threshold"",
          ""cost"": {
            ""currency"": ""USD"",
            ""amount"": 1536.16016
          },
          ""transit_time"": {
            ""units"": ""BUSINESS_DAYS"",
            ""duration"": 17
          },
          ""dispatch_date"": ""2025-06-02T16:12:09-04:00""
        },
        {
          ""code"": ""SCKW"",
          ""rate_id"": ""118"",
          ""display_name"": ""Threshold"",
          ""cost"": {
            ""currency"": ""USD"",
            ""amount"": 1560.24341
          },
          ""transit_time"": {
            ""units"": ""BUSINESS_DAYS"",
            ""duration"": 17
          },
          ""dispatch_date"": ""2025-06-02T16:12:09-04:00""
        },
        {
          ""code"": ""SCKW"",
          ""rate_id"": ""118"",
          ""display_name"": ""White Gloves"",
          ""cost"": {
            ""currency"": ""USD"",
            ""amount"": 1574.84717
          },
          ""transit_time"": {
            ""units"": ""BUSINESS_DAYS"",
            ""duration"": 17
          },
          ""dispatch_date"": ""2025-06-02T16:12:09-04:00""
        }
      ]
    }
  ]
}";
    }

}