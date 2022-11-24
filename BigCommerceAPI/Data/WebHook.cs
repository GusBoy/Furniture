using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data
{

    public class WebHook
    {
        public string scope { get; set; }
        public string destination { get; set; }
        public bool is_active { get; set; }
        public Headers headers { get; set; }
    }

    public class Headers
    {
    }


    public class WebHookReturn
    {
        public int created_at { get; set; }
        public string destination { get; set; }
        public object headers { get; set; }
        public int id { get; set; }
        public bool is_active { get; set; }
        public string scope { get; set; }
        public string store_hash { get; set; }
        public int updated_at { get; set; }
    }



    public class WebHookTriggered
    {
        public string store_id { get; set; }
        public string producer { get; set; }
        public string scope { get; set; }
        public WebHookData data { get; set; }
        public string hash { get; set; }
    }

    public class WebHookData
    {
        public string type { get; set; }
        public int id { get; set; }
    }


}
