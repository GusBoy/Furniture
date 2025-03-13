using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Web;

namespace ClientWeb.Code
{
    public static class SSettings
    { 
        private static string serviceApiUrl;
        public static string ServiceApiUrl
        {
            get
            {
                if (serviceApiUrl == null)
                {
                    serviceApiUrl = ConfigurationManager.AppSettings["ServiceApiUrl"] + "";
                }

                return serviceApiUrl;
            }
        }
    }
}