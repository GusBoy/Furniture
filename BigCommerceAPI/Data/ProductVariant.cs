
using System;


namespace BigCommerceAPI.Data
{

    public class VariantArrayResponse
    {
        public ProductVariant[] data { get; set; }
        public Meta meta { get; set; }
    }

    public class VariantResponse
    {
        public ProductVariant data { get; set; }
        public Meta meta { get; set; }
    }

    public class ProductVariant
    {
        public int id { get; set; }
        public int product_id { get; set; }
        public string sku { get; set; }
        public System.Int64? sku_id { get; set; }

        //public float price { get; set; }

        public double? price { get; set; }

        // public float calculated_price { get; set; }

        public Single? calculated_price { get; set; }

        // public int sale_price { get; set; }

        public Single? sale_price { get; set; }
        //public int retail_price { get; set; }

        public Single? retail_price { get; set; }
        // public int map_price { get; set; }
        public Single? map_price { get; set; }


        public double? weight { get; set; }
        public float? width { get; set; }
        public float? height { get; set; }
        public float? depth { get; set; }
        public bool? is_free_shipping { get; set; }
        public float? fixed_cost_shipping_price { get; set; }
        public float? calculated_weight { get; set; }
        public bool? purchasing_disabled { get; set; }
        public string purchasing_disabled_message { get; set; }
        public string image_url { get; set; }
        public Single? cost_price { get; set; }
        public string upc { get; set; }
        public string mpn { get; set; }
        public string gtin { get; set; }
        public int? inventory_level { get; set; }
        public int? inventory_warning_level { get; set; }
        public string bin_picking_number { get; set; }
        public OptionValue[] option_values { get; set; }
    }

    public class OptionsResponse
    {
        public Options[] data { get; set; }
        public Meta meta { get; set; }
    }


    public class Options
    {
        public int? id { get; set; }
        public int? product_id { get; set; }
        public string name { get; set; }
        public string display_name { get; set; }
        public string type { get; set; }
        public int? sort_order { get; set; }
        // public OptionValue[] option_values { get; set; }
        public OptionValue[] option_values { get; set; }
        public object[] config { get; set; }
    }

    public class OptionValue
    {
        public string option_display_name { get; set; }
        public string label { get; set; }
        public bool is_default { get; set; }

        public int id { get; set; }
        public int option_id { get; set; }
        
        public int sort_order { get; set; }

        public object value_data { get; set; }
    }




    public class OptionReturn
    {
        public Options data { get; set; }
        public Meta meta { get; set; }
    }



    public class ResponseReturnOptionValue
    {
        public OptionValue[] data { get; set; }
        public Meta meta { get; set; }
    }

    public class OptionValueReturn
    {
        public OptionValue  data { get; set; }
        public Meta meta { get; set; }
    }
     
     
    //public class OptionValue
    //{
    //    public int id { get; set; }
    //    public string label { get; set; }
    //    public int sort_order { get; set; }
    //    public Value_Data value_data { get; set; }
    //    public bool is_default { get; set; }
    //}




}
