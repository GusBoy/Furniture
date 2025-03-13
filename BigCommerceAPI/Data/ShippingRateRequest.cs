using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data.ShippingRate
{
    /// <summary>
    //  {
    //	"base_options": {
    //		"origin": {
    //			"street_1": "50 Eswin Street",
    //			"street_2": "",
    //			"zip": "45218",
    //			"city": "Cincinnati",
    //			"state_iso2": "OH",
    //			"country_iso2": "US",
    //			"address_type": "commercial"
    //		},
    //		"destination": {
    //			"street_1": "PO Box 18071 Fairfield, Ohio 45018",
    //			"street_2": "",
    //			"zip": "45018",
    //			"city": "Fairfield",
    //			"state_iso2": "OH",
    //			"country_iso2": "US",
    //			"address_type": "residential",
    //			"form_fields": []
    //		},
    //		"items": [
    //			{
    //				"sku": "A8010276",
    //				"variant_id": "234800",
    //				"product_id": "136636",
    //				"name": "Signature Design Balintmore Dark Brown Floor Mirror",
    //				"length": {
    //					"units": "in",
    //					"value": "0.0000"
    //				},
    //				"width": {
    //					"units": "in",
    //					"value": "0.0000"
    //				},
    //				"height": {
    //					"units": "in",
    //					"value": "0.0000"
    //				},
    //				"weight": {
    //					"units": "lb",
    //					"value": "104.0000"
    //				},
    //				"discounted_price": {
    //					"currency": "USD",
    //					"amount": "759.99"
    //				},
    //				"declared_value": {
    //					"currency": "USD",
    //					"amount": "759.99"
    //				},
    //				"quantity": 1,
    //				"attributes": []
    //			}
    //		],
    //		"customer": {
    //			"customer_groups": [
    //				{
    //					"customer_group_id": 0,
    //					"customer_group_name": ""
    //				}
    //			],
    //			"customer_id": 0
    //		},
    //		"store_id": "v6qnks6i43",
    //		"request_context": {
    //			"reference_values": [
    //				{
    //					"name": "cart_id",
    //					"value": "b799b4da-28e0-4f6d-8b94-f28cb5794054"
    //				},
    //				{
    //					"name": "channel_id",
    //					"value": "1"
    //				}
    //			]
    //		}
    //	},
    //	"connection_options": {},
    //	"zone_options": {},
    //	"rate_options": []
    //}
    /// </summary>


    public class ShippingRateRequest
    {
        public Base_Options base_options { get; set; }
        public Connection_Options connection_options { get; set; }
        public Zone_Options zone_options { get; set; }
        public object[] rate_options { get; set; }
    }

    public class Base_Options
    {
        public Origin origin { get; set; }
        public Destination destination { get; set; }
        public Item[] items { get; set; }
        public Customer customer { get; set; }
        public string store_id { get; set; }
        public Request_Context request_context { get; set; }
    }

    public class Origin
    {
        public string street_1 { get; set; }
        public string street_2 { get; set; }
        public string zip { get; set; }
        public string city { get; set; }
        public string state_iso2 { get; set; }
        public string country_iso2 { get; set; }
        public string address_type { get; set; }
    }

    public class Destination
    {
        public string street_1 { get; set; }
        public string street_2 { get; set; }
        public string zip { get; set; }
        public string city { get; set; }
        public string state_iso2 { get; set; }
        public string country_iso2 { get; set; }
        public string address_type { get; set; }
        public object[] form_fields { get; set; }
    }

    public class Customer
    {
        public Customer_Groups[] customer_groups { get; set; }
        public int customer_id { get; set; }
    }

    public class Customer_Groups
    {
        public int customer_group_id { get; set; }
        public string customer_group_name { get; set; }
    }

    public class Request_Context
    {
        public Reference_Values[] reference_values { get; set; }
    }

    public class Reference_Values
    {
        public string name { get; set; }
        public string value { get; set; }
    }

    public class Item
    {
        public string sku { get; set; }
        public string variant_id { get; set; }
        public string product_id { get; set; }
        public string name { get; set; }
        public Length length { get; set; }
        public Width width { get; set; }
        public Height height { get; set; }
        public Weight weight { get; set; }
        public Discounted_Price discounted_price { get; set; }
        public Declared_Value declared_value { get; set; }
        public int quantity { get; set; }
        public object[] attributes { get; set; }
    }

    public class Length
    {
        public string units { get; set; }
        public string value { get; set; }
    }

    public class Width
    {
        public string units { get; set; }
        public string value { get; set; }
    }

    public class Height
    {
        public string units { get; set; }
        public string value { get; set; }
    }

    public class Weight
    {
        public string units { get; set; }
        public string value { get; set; }
    }

    public class Discounted_Price
    {
        public string currency { get; set; }
        public string amount { get; set; }
    }

    public class Declared_Value
    {
        public string currency { get; set; }
        public string amount { get; set; }
    }

    public class Connection_Options
    {
    }

    public class Zone_Options
    {
    }




}
