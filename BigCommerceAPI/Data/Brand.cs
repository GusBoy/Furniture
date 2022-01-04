using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data
{

    public class Brand
    {
        public int id { get; set; }
        public string name { get; set; }
        public string[] meta_keywords { get; set; }
        public string meta_description { get; set; }
        public string image_url { get; set; }
        public string search_keywords { get; set; }
        public Custom_Url custom_url { get; set; }
    }

    public class BrandReturn
    {
        public Brand data { get; set; }
        public Meta meta { get; set; }
    }

    public class BrandResponse
    {
        public Brand [] data { get; set; }
        public Meta meta { get; set; }
    }






}
