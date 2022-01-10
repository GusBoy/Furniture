using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.Threading.Tasks;

namespace BigCommerceAPI.Data
{
    
    public class ProductReturn
    {
        public Product data { get; set; }
        public Meta meta { get; set; }
    }

    

}
