using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data
{
    public class OauthUserDto
    {
        public int id { get; set; }
        public string username { get; set; }
        public string email { get; set; }
    }

    public class OauthResponseDto
    {
        public string context { get; set; }
        public string access_token { get; set; }
        public OauthUserDto user { get; set; }
    }


    public class BCVerifiedSignedRequest
    {


    }
}
