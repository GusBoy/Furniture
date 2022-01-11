using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Web;

namespace Furniture5.Code
{
    public static class SSettings
    {
        

        private static string path;
        public static string Path
        {
            get
            {
                if (path == null)
                {
                    path = ConfigurationManager.AppSettings["Path"] + "";
                }

                return path;
            }
        }

        private static string baseUrl;
        public static string BaseUrl
        {
            get
            {
                if (baseUrl == null)
                {
                    baseUrl = ConfigurationManager.AppSettings["BaseUrl"] + "";
                }

                return baseUrl;
            }
        }

        private static string customer;
        public static string Customer
        {
            get
            {
                if (customer == null)
                {
                    customer = ConfigurationManager.AppSettings["Customer"] + "";
                }

                return customer;
            }
        }

        private static string clientId;
        public static string ClientId
        {
            get
            {
                if (clientId == null)
                {
                    clientId = ConfigurationManager.AppSettings["ClientId"] + "";
                }

                return clientId;
            }
        }

        private static string userPassword;
        public static string UserPassword
        {
            get
            {
                if (userPassword == null)
                {
                    userPassword = ConfigurationManager.AppSettings["UserPassword"] + "";
                }

                return userPassword;
            }
        }
        private static string directApiKey;
        public static string DirectApiKey
        {
            get
            {
                if (directApiKey == null)
                {
                    directApiKey = ConfigurationManager.AppSettings["DirectApiKey"] + "";
                }

                return directApiKey;
            }
        }
        
        private static string directApiClientId;
        public static string DirectApiClientId
        {
            get
            {
                if (directApiClientId == null)
                {
                    directApiClientId = ConfigurationManager.AppSettings["DirectApiClientId"] + "";
                }

                return directApiClientId;
            }
        }
    }
}