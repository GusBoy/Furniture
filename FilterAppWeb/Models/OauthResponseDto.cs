using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace FilterAppWeb.Models
{
    class OauthResponseDto
    {
        public string context { get; set; }
        public string access_token { get; set; }
        public OauthUserDto user { get; set; }
    }
}