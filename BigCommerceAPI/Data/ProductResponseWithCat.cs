using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data
{

    public class ProductReturnByCategoryResponse
    {
        public ProductReturnByCategory[] data { get; set; }
        public Meta meta { get; set; }
    }
      
    public class ProductReturnByCategory
    {
        public int id { get; set; }
        public string name { get; set; }
        public string type { get; set; }
        public string sku { get; set; }
        public string description { get; set; }
        public float? weight { get; set; }
        public float? width { get; set; }
        public float? depth { get; set; }
        public float? height { get; set; }
        public float? price { get; set; }
        public float? cost_price { get; set; }
        public float? retail_price { get; set; }
        public float? sale_price { get; set; }
        public float? map_price { get; set; }
        public int tax_class_id { get; set; }
        public string product_tax_code { get; set; }
        public float? calculated_price { get; set; }
        public int[] categories { get; set; }
        public int brand_id { get; set; }
        public int? option_set_id { get; set; }
        public string option_set_display { get; set; }
        public int inventory_level { get; set; }
        public int inventory_warning_level { get; set; }
        public string inventory_tracking { get; set; }
        public int reviews_rating_sum { get; set; }
        public int reviews_count { get; set; }
        public int total_sold { get; set; }
        public float? fixed_cost_shipping_price { get; set; }
        public bool is_free_shipping { get; set; }
        public bool is_visible { get; set; }
        public bool is_featured { get; set; }
        public int[] related_products { get; set; }
        public string warranty { get; set; }
        public string bin_picking_number { get; set; }
        public string layout_file { get; set; }
        public string upc { get; set; }
        public string mpn { get; set; }
        public string gtin { get; set; }
        public string search_keywords { get; set; }
        public string availability { get; set; }
        public string availability_description { get; set; }
        public string gift_wrapping_options_type { get; set; }
        public object[] gift_wrapping_options_list { get; set; }
        public int sort_order { get; set; }
        public string condition { get; set; }
        public bool is_condition_shown { get; set; }
        public int order_quantity_minimum { get; set; }
        public int order_quantity_maximum { get; set; }
        public string page_title { get; set; }
        public object[] meta_keywords { get; set; }
        public string meta_description { get; set; }
        public DateTime date_created { get; set; }
        public DateTime date_modified { get; set; }
        public int view_count { get; set; }
        public object preorder_release_date { get; set; }
        public string preorder_message { get; set; }
        public bool is_preorder_only { get; set; }
        public bool is_price_hidden { get; set; }
        public string price_hidden_label { get; set; }
        public Custom_Url custom_url { get; set; }
        public object base_variant_id { get; set; }
        public string open_graph_type { get; set; }
        public string open_graph_title { get; set; }
        public string open_graph_description { get; set; }
        public bool open_graph_use_meta_description { get; set; }
        public bool open_graph_use_product_name { get; set; }
        public bool open_graph_use_image { get; set; }
        public ProductVariant[] variants { get; set; }
        public Image[] images { get; set; }
        public Option[] options { get; set; }

        public CustomField [] custom_fields { get; set; }
        public string catName { get; set; }
        public string catNameUrl { get; set; }
    }
     
    public class Option_Values
    {
        public int id { get; set; }
        public string label { get; set; }
        public int option_id { get; set; }
        public string option_display_name { get; set; }
    }

    public class Image
    {
        public int id { get; set; }
        public int product_id { get; set; }
        public bool is_thumbnail { get; set; }
        public int sort_order { get; set; }
        public string description { get; set; }
        public string image_file { get; set; }
        public string url_zoom { get; set; }
        public string url_standard { get; set; }
        public string url_thumbnail { get; set; }
        public string url_tiny { get; set; }
        public DateTime date_modified { get; set; }
    }

    public class Option
    {
        public int id { get; set; }
        public int product_id { get; set; }
        public string name { get; set; }
        public string display_name { get; set; }
        public string type { get; set; }
        public int sort_order { get; set; }
        public Option_Values1[] option_values { get; set; }
        public object[] config { get; set; }
    }

    public class Option_Values1
    {
        public int id { get; set; }
        public string label { get; set; }
        public int sort_order { get; set; }
        public Value_Data value_data { get; set; }
        public bool is_default { get; set; }
    }

   

    public class Value_Data
    {
        public string image_url { get; set; }
    }

}
