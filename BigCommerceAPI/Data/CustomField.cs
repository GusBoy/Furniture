using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data
{

    public class CustomFieldResponse
    {
        public CustomField [] data { get; set; }
        public Meta meta { get; set; }
    }
 
      public class CustomFieldReturn
    {
        public CustomField data { get; set; }
        public Meta meta { get; set; }
    }
 
    public class CustomField
    {
        public string name { get; set; }
        public string value { get; set; }
        public int id { get; set; }
    }







}
