using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Web;

namespace Furniture5.Code
{
    public static class SSettings
    {

        private static List<string> ignoreSKUs;
        public static List<string> IgnoreSKUs
        {
            get
            {
                if (ignoreSKUs == null)
                {
                    var sData = ConfigurationManager.AppSettings["IgnoreSKUs"] + "";
                    if (String.IsNullOrEmpty(sData))
                    {
                        ignoreSKUs = new List<string>();
                    }
                    else
                    {
                        ignoreSKUs = new List<string>(sData.Split(','));
                    }
                }

                return ignoreSKUs;
            }
        }
        private static List<string> ignoreSeriesExport;
        public static List<string> IgnoreSeriesExport
        {
            get
            {
                if (ignoreSeriesExport == null)
                {
                    var sData = ConfigurationManager.AppSettings["IgnoreSeriesExport"] + "";
                    if (String.IsNullOrEmpty(sData))
                    {
                        ignoreSeriesExport = new List<string>();
                    }
                    else
                    {
                        ignoreSeriesExport = new List<string>(sData.Split(','));
                    }
                }

                return ignoreSeriesExport;
            }
        }

        private static List<string> ignoreCategories;
        public static List<string> IgnoreCategories
        {
            get
            {
                if (ignoreCategories == null)
                {
                    var sData = ConfigurationManager.AppSettings["IgnoreCategories"] + "";
                    if (String.IsNullOrEmpty(sData))
                    {
                        ignoreCategories = new List<string>();
                    }
                    else
                    {
                        ignoreCategories = new List<string>(sData.Split(','));
                    }
                }

                return ignoreCategories;
            }
        }
        
        private static bool?  useNewVersion;
        public static bool UseNewVersion
        {
            get
            {
                if (useNewVersion == null)
                {
                    useNewVersion = (ConfigurationManager.AppSettings["UseNewVersion"] + "")=="true";
                }

                return useNewVersion.Value;
            }
        }


        private static string warehouse;
        public static string Warehouse
        {
            get
            {
                if (warehouse == null)
                {
                    warehouse = ConfigurationManager.AppSettings["Warehouse"] + "";
                }

                return warehouse;
            }
        }

    private static string baseUrlShop;
        public static string BaseUrlShop
        {
            get
            {
                if (baseUrlShop == null)
                {
                    baseUrlShop = ConfigurationManager.AppSettings["BaseUrlShop"] + "";
                }

                return baseUrlShop;
            }
        }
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

        private static string shipToAddress;
        public static string ShipToAddress
        {
            get
            {
                if (shipToAddress == null)
                {
                    shipToAddress = ConfigurationManager.AppSettings["shipToAddress"] + "";
                }

                return shipToAddress;
            }
        }

        private static string outOfStockTodayEmailList;
        public static string OutOfStockTodayEmailList
        {
            get
            {
                if (outOfStockTodayEmailList == null)
                {
                    outOfStockTodayEmailList = ConfigurationManager.AppSettings["OutOfStockTodayEmailList"] + "";
                }

                return outOfStockTodayEmailList;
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
    }
}