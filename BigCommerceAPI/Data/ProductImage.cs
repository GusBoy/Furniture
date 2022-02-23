using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data
{


    public class ProductImageResponse
    {
        public ProductImageFile data { get; set; }
        public Meta meta { get; set; }
    }
   
    public class ProductImage
    {
        public string image_url { get; set; }
        public bool is_thumbnail { get; set; }

    }

    public class ProductImageFile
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






}
