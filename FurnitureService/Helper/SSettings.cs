using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Web;

namespace FurnitureService
{
    public static class SSettings
    { 
        private static bool? runActionOnStart;
        public static bool RunActionOnStart
        {
            get
            {
                if (runActionOnStart == null)
                {
                    runActionOnStart = Convert.ToBoolean(ConfigurationManager.AppSettings["RunActionOnStart"] +"");
                }

                return runActionOnStart.Value;
            }
        }

        
        private static int? ashleyGetItems;
        public static int AshleyGetItems
        {
            get
            {
                if (ashleyGetItems == null)
                {
                    ashleyGetItems = Convert.ToInt32(ConfigurationManager.AppSettings["AshleyGetItems"] +"");
                }

                return ashleyGetItems.Value;
            }
        }


        private static TimeSpan? ashleyUpdateTime;
        public static TimeSpan AshleyUpdateTime
        {
            get
            {
                if (ashleyUpdateTime == null)
                {
                    ashleyUpdateTime = TimeSpan.Parse(ConfigurationManager.AppSettings["AshleyUpdateTime"]+"");
                }

                return ashleyUpdateTime.Value;
            }
        }

        private static string bigCommmerceAccessToken;
        public static string BigCommmerceAccessToken
        {
            get
            {
                if (bigCommmerceAccessToken == null)
                {
                    bigCommmerceAccessToken = ConfigurationManager.AppSettings["BigCommmerceAccessToken"] + "";
                }

                return bigCommmerceAccessToken;
            }
        }

        private static string bigCommmerceStoreId;
        public static string BigCommmerceStoreId
        {
            get
            {
                if (bigCommmerceStoreId == null)
                {
                    bigCommmerceStoreId = ConfigurationManager.AppSettings["BigCommmerceStoreId"] + "";
                }

                return bigCommmerceStoreId;
            }
        }


        private static string bigCommmerceClientId;
        public static string BigCommmerceClientId
        {
            get
            {
                if (bigCommmerceClientId == null)
                {
                    bigCommmerceClientId = ConfigurationManager.AppSettings["BigCommmerceClientId"] + "";
                }

                return bigCommmerceClientId;
            }
        }

        private static string baseUrl;
        public static string AshleyBaseUrl
        {
            get
            {
                if (baseUrl == null)
                {
                    baseUrl = ConfigurationManager.AppSettings["AshleyBaseUrl"] + "";
                }

                return baseUrl;
            }
        }

        private static string customer;
        public static string AshleyCustomer
        {
            get
            {
                if (customer == null)
                {
                    customer = ConfigurationManager.AppSettings["AshleyCustomer"] + "";
                }

                return customer;
            }
        }

        private static string clientId;
        public static string AshleyClientId
        {
            get
            {
                if (clientId == null)
                {
                    clientId = ConfigurationManager.AppSettings["AshleyClientId"] + "";
                }

                return clientId;
            }
        }

        private static string userPassword;
        public static string AshleyUserPassword
        {
            get
            {
                if (userPassword == null)
                {
                    userPassword = ConfigurationManager.AppSettings["AshleyUserPassword"] + "";
                }

                return userPassword;
            }
        }
        private static string directApiKey;
        public static string AshleyDirectApiKey
        {
            get
            {
                if (directApiKey == null)
                {
                    directApiKey = ConfigurationManager.AppSettings["AshleyDirectApiKey"] + "";
                }

                return directApiKey;
            }
        }
        
        private static string directApiClientId;
        public static string AshleyDirectApiClientId
        {
            get
            {
                if (directApiClientId == null)
                {
                    directApiClientId = ConfigurationManager.AppSettings["AshleyDirectApiClientId"] + "";
                }

                return directApiClientId;
            }
        }
    }
}