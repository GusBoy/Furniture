using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data
{
     public class OptionObjectUpdate
    {
        public ProductReturnByCategory Prod { get; set; }
        public int OptionId { get; set; }
        public OptionValue value_data { get; set; }
    }
}
