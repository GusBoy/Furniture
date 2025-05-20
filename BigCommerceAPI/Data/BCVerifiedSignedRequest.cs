using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data
{
    public class BCOauthUser
    {
        public int id { get; set; }
        public string username { get; set; }
        public string email { get; set; }
    }

    public class BCOauthResponse
    {
        public string context { get; set; }
        public string access_token { get; set; }
        public BCOauthUser user { get; set; }
    }


    public class BCVerifiedSignedRequest
    {
        /// <summary>
        /// Store ID
        /// </summary>
        public string context { get; set; }
     public BCOauthUser user { get; set; }
     public BCOauthUser owner { get; set; }

    }
}
