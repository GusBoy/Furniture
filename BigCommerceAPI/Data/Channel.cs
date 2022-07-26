using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data
{

    public class ChannelResponse
    {
        public Channel[] data { get; set; }
        public Meta meta { get; set; }
    }
  
     public class ChannelAssignments
    {
         public int product_id { get; set; }
         public int channel_id { get; set; }
    }

    public class Channel
    {
        public int id { get; set; }
        public string icon_url { get; set; }
        public bool is_listable_from_ui { get; set; }
        public bool is_visible { get; set; }
        public DateTime date_created { get; set; }
        public string external_id { get; set; }
        public string type { get; set; }
        public string platform { get; set; }
        public DateTime date_modified { get; set; }
        public string name { get; set; }
        public string status { get; set; }
        public Config_Meta config_meta { get; set; }
    }

    public class Config_Meta
    {
        public App app { get; set; }
    }

    public class App
    {
        public int id { get; set; }
        public Section[] sections { get; set; }
    }

    public class Section
    {
        public string title { get; set; }
        public string query_path { get; set; }
    }


     





}
