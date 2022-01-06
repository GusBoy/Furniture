using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data
{


    public class CategoryResponse
    {
        public Category [] data { get; set; }
        public Meta meta { get; set; }
    }

    public class CategoryReturn
    {
        public Category data { get; set; }
        public Meta meta { get; set; }
    }

    public class Category
    {
        public int id { get; set; }
        public int? parent_id { get; set; }
        public string name { get; set; }
        public string description { get; set; }
        public int views { get; set; }
        public int sort_order { get; set; }
        public string page_title { get; set; }
        public string[] meta_keywords { get; set; }
        public string meta_description { get; set; }
        public string layout_file { get; set; }
        public string image_url { get; set; }
        public bool is_visible { get; set; }
        public string search_keywords { get; set; }
        public string default_product_sort { get; set; }
        public Custom_Url custom_url { get; set; }
    }

    




}
