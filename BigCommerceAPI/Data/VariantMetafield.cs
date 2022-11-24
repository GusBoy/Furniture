using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data
{

    public class VariantMetafield
    {
        public int id { get; set; }

        /// <summary>
        /// app_only	Private to the app that owns the field 
        ///read	Visible to other API consumers
        ///write	Open for reading and writing by other API consumers
        ///read_and_sf_access	Visible to other API consumers, including on storefront
        ///write_and_sf_access	Open for reading and writing by other API consumers, including on storefront
        /// </summary>
        public string permission_set { get; set; }
        public string _namespace { get; set; }
        public string key { get; set; }
        public string value { get; set; }
        public string description { get; set; }
        public string resource_type { get; set; }
        public int resource_id { get; set; }
        public DateTime date_created { get; set; }
        public DateTime date_modified { get; set; }
    }

 

    public class VariantMetafieldReturn
    {
        public VariantMetafield data { get; set; }
        public Meta meta { get; set; }
    }

    public class VariantMetafieldResponse
    {
        public VariantMetafield[] data { get; set; }
        public Meta meta { get; set; }
    }






}
