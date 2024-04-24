using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data
{

    public class Carrier
    {
        public string carrier_id { get; set; }
        public CarrierConnection connection { get; set; }
    }

    public class CarrierConnection
    {
        public string auth_key { get; set; }
        public bool test_mode { get; set; }
    }

}
