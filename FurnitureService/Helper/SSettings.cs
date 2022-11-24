using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Web;

namespace FurnitureService
{
    public static class SSettings
    {  private static int? exportBigCommerceThreadCount;
        public static int ExportBigCommerceThreadCount
        {
            get
            {
                if (exportBigCommerceThreadCount == null)
                {
                    exportBigCommerceThreadCount = Int32.Parse(ConfigurationManager.AppSettings["ExportBigCommerceThreadCount"] +"");
                }

                return exportBigCommerceThreadCount.Value;
            }
        }
        private static int? exportBigCommercePause;
        public static int ExportBigCommercePause
        {
            get
            {
                if (exportBigCommercePause == null)
                {
                    exportBigCommercePause = Int32.Parse(ConfigurationManager.AppSettings["ExportBigCommercePause"] +"")*1000;
                }

                return exportBigCommercePause.Value;
            }
        }

        private static string runActionOnStart;
        public static string RunActionOnStart
        {
            get
            {
                if (runActionOnStart == null)
                {
                    runActionOnStart = (ConfigurationManager.AppSettings["RunActionOnStart"] +"");
                }

                return runActionOnStart;
            }
        }

        private static TimeSpan? allProcessImportAndExport;
        public static TimeSpan AllProcessImportAndExport
        {
            get
            {
                if (allProcessImportAndExport == null)
                {
                    string s = ConfigurationManager.AppSettings["AllProcessImportAndExport"] + "";
                    if (string.IsNullOrEmpty(s))
                    {
                        return TimeSpan.MaxValue;
                    }
                    allProcessImportAndExport = TimeSpan.Parse(s);
                }

                return allProcessImportAndExport.Value;
            }
        }

        private static TimeSpan? exportBigCommerceTime;
        public static TimeSpan  ExportBigCommerceTime
        {
            get
            {
                if (exportBigCommerceTime == null)
                {
                    string s = ConfigurationManager.AppSettings["ExportBigCommerceTime"] + "";
                    if (string.IsNullOrEmpty(s))
                    {
                        return TimeSpan.MaxValue;
                    }

                    exportBigCommerceTime = TimeSpan.Parse(s);
                }

                return exportBigCommerceTime.Value;
            }
        }
         private static double? exportPriceMultiplier;
        public static double ExportPriceMultiplier
        {
            get
            {
                if (exportPriceMultiplier == null)
                {
                    exportPriceMultiplier = Convert.ToDouble(ConfigurationManager.AppSettings["ExportPriceMultiplier"] +"");
                }

                return exportPriceMultiplier.Value;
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
        private static TimeSpan? ashleyDirectUpdateByPageTime;
        public static TimeSpan AshleyDirectUpdateByPageTime
        {
            get
            {
                if (ashleyDirectUpdateByPageTime == null)
                {
                    string s = ConfigurationManager.AppSettings["AshleyDirectUpdateByPageTime"] + "";
                    if(string.IsNullOrEmpty(s))
                    {
                        return TimeSpan.MaxValue;
                    }
                    ashleyDirectUpdateByPageTime = TimeSpan.Parse(s);
                }

                return ashleyDirectUpdateByPageTime.Value;
            }
        }

        private static TimeSpan? ashleyDirectUpdateByItemTime;
        public static TimeSpan AshleyDirectUpdateByItemTime
        {
            get
            {
                if (ashleyDirectUpdateByItemTime == null)
                {
                    string s = ConfigurationManager.AppSettings["AshleyDirectUpdateByItemTime"] + "";
                    if (string.IsNullOrEmpty(s))
                    {
                        return TimeSpan.MaxValue;
                    }
                    ashleyDirectUpdateByItemTime = TimeSpan.Parse(s);
                }

                return ashleyDirectUpdateByItemTime.Value;
            }
        }

        private static TimeSpan? ahleyUpdateByPageTime;
        public static TimeSpan AshleyUpdateByPageTime
        {
            get
            {

                if (ahleyUpdateByPageTime == null)
                {
                    string s = ConfigurationManager.AppSettings["AshleyUpdateByPageTime"] + "";
                    if (string.IsNullOrEmpty(s))
                    {
                        return TimeSpan.MaxValue;
                    }

                    ahleyUpdateByPageTime = TimeSpan.Parse(s);
                }

                return ahleyUpdateByPageTime.Value;
            }
        }

        private static TimeSpan? ashleyNewProductToday;
        public static TimeSpan AshleyNewProductToday
        {
            get
            {

                if (ashleyNewProductToday == null)
                {
                    string s = ConfigurationManager.AppSettings["AshleyNewProductToday"] + "";
                    if (string.IsNullOrEmpty(s))
                    {
                        return TimeSpan.MaxValue;
                    }

                    ashleyNewProductToday = TimeSpan.Parse(s);
                }

                return ashleyNewProductToday.Value;
            }
        }

        private static TimeSpan? ashleyUpdateByItemTime;
        public static TimeSpan AshleyUpdateByItemTime
        {
            get
            {
                if (ashleyUpdateByItemTime == null)
                {
                    string s = ConfigurationManager.AppSettings["AshleyUpdateByItemTime"] + "";
                    if (string.IsNullOrEmpty(s))
                    {
                        return TimeSpan.MaxValue;
                    }

                    ashleyUpdateByItemTime = TimeSpan.Parse(s);
                }

                return ashleyUpdateByItemTime.Value;
            }
        }
        private static List<string> ignoreSkusExport;
        public static List<string> IgnoreSkusExport
        {
            get
            {
                if (ignoreSkusExport == null)
                {
                    var sData = ConfigurationManager.AppSettings["IgnoreSkusExport"] + "";

                    if (String.IsNullOrEmpty(sData))
                    {
                        ignoreSkusExport = new List<string>();
                    }
                    else
                    {
                        ignoreSkusExport = new List<string>(sData.Split(','));
                    }
                }

                return ignoreSkusExport;
            }
        }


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


        private static List<string> ignoreCategoriesExport;
        public static List<string> IgnoreCategoriesExport
        {
            get
            {
                if (ignoreCategoriesExport == null)
                {
                    var sData = ConfigurationManager.AppSettings["IgnoreCategoriesExport"] + "";
                    if (String.IsNullOrEmpty(sData))
                    {
                        ignoreCategoriesExport = new List<string>();
                    }
                    else
                    {
                        ignoreCategoriesExport = new List<string>(sData.Split(','));
                    }
                }

                return ignoreCategoriesExport;
            }
        }


        private static List<string>  ignoreCategories;
        public static List<string> IgnoreCategories
        {
            get
            {
                if (ignoreCategories == null)
                {
                    var sData= ConfigurationManager.AppSettings["IgnoreCategories"] + "";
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

        private static string templatePath;
        public static string TemplatePath
        {
            get
            {
                if (templatePath == null)
                {
                    templatePath = ConfigurationManager.AppSettings["TemplatePath"] + "";
                }

                return templatePath;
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
        private static string ashleyShipToAddress;
        public static string AshleyShipToAddress
        {
            get
            {
                if (ashleyShipToAddress == null)
                {
                    ashleyShipToAddress = ConfigurationManager.AppSettings["AshleyShipToAddress"] + "";
                }

                return ashleyShipToAddress;
            }
        }
    }
}