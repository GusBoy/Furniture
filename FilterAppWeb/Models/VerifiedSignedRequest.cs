using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace FilterAppWeb.Models
{
    public class VerifiedSignedRequest
    {
        public string context { get; set; }
        public OauthUserDto user { get; set; }
        public OauthUserDto owner { get; set; }
    }
}