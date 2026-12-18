using FurnitureCommon;
using FurnitureFilter;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net.Configuration;
using System.Web;
using System.Xml.Serialization;

namespace FurnitureService
{
    public static class SSettings
    {
        /// <summary>
        /// The analytics ingest's /e address and the server key of its POST /a, as in FilterAppWeb: the feed run reports each store's
        /// catalog there (task 5.7). The key is a secret set on the server only; empty or short = nothing is sent.
        /// </summary>
        public static string AnalyticsEndpoint { get { return (ConfigurationManager.AppSettings["AnalyticsEndpoint"] + "").Trim(); } }

        public static string AnalyticsAdminKey { get { return (ConfigurationManager.AppSettings["AnalyticsAdminKey"] + "").Trim(); } }

        private static string secretKeyToRunFurnitureService;
        public static string SecretKeyToRunFurnitureService
        {
            get
            {
                if (secretKeyToRunFurnitureService == null)
                {
                    secretKeyToRunFurnitureService = ConfigurationManager.AppSettings["SecretKeyToRunFurnitureService"] + "";
                }

                return secretKeyToRunFurnitureService;
            }
        }
        private static float? coasterFreight;
        public static float CoasterFreight
        {
            get
            {
                if (coasterFreight == null)
                {
                    coasterFreight = float.Parse(ConfigurationManager.AppSettings["CoasterFreight"] + "");
                }

                return coasterFreight.Value;
            }
        }
        private static int? exportBigCommerceThreadCount;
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
        private static bool? testMode;
        public static bool TestMode
        {
            get
            {
                if (testMode == null)
                {
                    testMode =  (ConfigurationManager.AppSettings["TestMode"] +"")=="1";
                }

                return testMode.Value;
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

         private static string imageStorageWebPath;
        /// <summary>
        /// </summary>
        public static string ImageStorageWebPath
        {
            get
            {
                if (imageStorageWebPath == null)
                {
                    imageStorageWebPath = (ConfigurationManager.AppSettings["ImageStorageWebPath"] +"");
                }

                return imageStorageWebPath;
            }
        }

        private static string imageStorageFilePath;
        /// <summary>
        /// </summary>
        public static string ImageStorageFilePath
        {
            get
            {
                if (imageStorageFilePath == null)
                {
                    imageStorageFilePath = (ConfigurationManager.AppSettings["ImageStorageFilePath"] +"");
                }

                return imageStorageFilePath;
            }
        }


        private static string shopifyClientId;
        /// <summary>
        /// </summary>
        public static string ShopifyClientId
        {
            get
            {
                if (shopifyClientId == null)
                {
                    shopifyClientId = (ConfigurationManager.AppSettings["ShopifyClientId"] +"");
                }

                return shopifyClientId;
            }
        }

                private static string shopifyAccessToken;
        /// <summary>
        /// </summary>
        public static string ShopifyAccessToken
        {
            get
            {
                if (shopifyAccessToken == null)
                {
                    shopifyAccessToken = (ConfigurationManager.AppSettings["ShopifyAccessToken"] +"");
                }

                return shopifyAccessToken;
            }
        }


         private static string service;
        /// <summary>
        ///  
        /// </summary>
        public static string Service
        {
            get
            {
                if (service == null)
                {
                    service = (ConfigurationManager.AppSettings["Service"] +"");
                }

                return service;
            }
        }
        private static string expressCategory;
        /// <summary>
        /// Direct to your Door
        /// </summary>
        public static string ExpressCategory
        {
            get
            {
                if (expressCategory == null)
                {
                    expressCategory = (ConfigurationManager.AppSettings["ExpressCategory"] +"");
                }

                return expressCategory;
            }
        }
        private static List<string> ashleyIgnoreChangedFields;
        public static List<string> AshleyIgnoreChangedFields
        {
            get
            {
                if (ashleyIgnoreChangedFields == null)
                {
                    var sData = ConfigurationManager.AppSettings["AshleyIgnoreChangedFields"] + "";

                    if (String.IsNullOrEmpty(sData))
                    {
                        ashleyIgnoreChangedFields = new List<string>();
                    }
                    else
                    {
                        ashleyIgnoreChangedFields = new List<string>(sData.Split(','));
                    }
                }

                return ashleyIgnoreChangedFields;
            }
        }
        private static List<string> coasterIgnoreChangedFields;
        public static List<string> CoasterIgnoreChangedFields
        {
            get
            {
                if (coasterIgnoreChangedFields == null)
                {
                    var sData = ConfigurationManager.AppSettings["CoasterIgnoreChangedFields"] + "";

                    if (String.IsNullOrEmpty(sData))
                    {
                        coasterIgnoreChangedFields = new List<string>();
                    }
                    else
                    {
                        coasterIgnoreChangedFields = new List<string>(sData.Split(','));
                    }
                }

                return coasterIgnoreChangedFields;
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

         private static TimeSpan? exportShopifyTime;
        public static TimeSpan ExportShopifyTime
        {
            get
            {
                if (exportShopifyTime == null)
                {
                    string s = ConfigurationManager.AppSettings["ExportShopifyTime"] + "";
                    if (string.IsNullOrEmpty(s))
                    {
                        return TimeSpan.MaxValue;
                    }
                    exportShopifyTime = TimeSpan.Parse(s);
                }

                return exportShopifyTime.Value;
            }
        }


        private static TimeSpan? allProcessDirectImportAndExport;
        public static TimeSpan AllProcessDirectImportAndExport
        {
            get
            {
                if (allProcessDirectImportAndExport == null)
                {
                    string s = ConfigurationManager.AppSettings["AllProcessDirectImportAndExport"] + "";
                    if (string.IsNullOrEmpty(s))
                    {
                        return TimeSpan.MaxValue;
                    }
                    allProcessDirectImportAndExport = TimeSpan.Parse(s);
                }

                return allProcessDirectImportAndExport.Value;
            }
        } private static TimeSpan? exportAuditProductsDelete;
        public static TimeSpan  ExportAuditProductsDelete
        {
            get
            {
                if (exportAuditProductsDelete == null)
                {
                    string s = ConfigurationManager.AppSettings["ExportAuditProductsDelete"] + "";
                    if (string.IsNullOrEmpty(s))
                    {
                        return TimeSpan.MaxValue;
                    }

                    exportAuditProductsDelete = TimeSpan.Parse(s);
                }

                return exportAuditProductsDelete.Value;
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

         private static double? exportSaleCoasterPriceMultiplier;
        public static double ExportSaleCoasterPriceMultiplier
        {
            get
            {
                if (exportSaleCoasterPriceMultiplier == null)
                {
                    exportSaleCoasterPriceMultiplier = Convert.ToDouble(ConfigurationManager.AppSettings["ExportSaleCoasterPriceMultiplier"] +"");
                }

                return exportSaleCoasterPriceMultiplier.Value;
            }
        }

        private static double? exportCoasterPriceMultiplier;
        public static double ExportCoasterPriceMultiplier
        {
            get
            {
                if (exportCoasterPriceMultiplier == null)
                {
                    exportCoasterPriceMultiplier = Convert.ToDouble(ConfigurationManager.AppSettings["ExportCoasterPriceMultiplier"] +"");
                }

                return exportCoasterPriceMultiplier.Value;
            }
        }
        
        private static double? exportSalePriceMultiplier;
        public static double ExportSalePriceMultiplier
        {
            get
            {
                if (exportSalePriceMultiplier == null)
                {
                    exportSalePriceMultiplier = Convert.ToDouble(ConfigurationManager.AppSettings["ExportSalePriceMultiplier"] +"");
                }

                return exportSalePriceMultiplier.Value;
            }
        }
          private static double? exportShopifyPriceMultiplier;
        public static double ExportShopifyPriceMultiplier
        {
            get
            {
                if (exportShopifyPriceMultiplier == null)
                {
                    exportShopifyPriceMultiplier = Convert.ToDouble(ConfigurationManager.AppSettings["ExportShopifyPriceMultiplier"] +"");
                }

                return exportShopifyPriceMultiplier.Value;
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

        private static TimeSpan? coasterLoadFromAPI;
        public static TimeSpan CoasterLoadFromAPI
        {
            get
            {
                if (coasterLoadFromAPI == null)
                {
                    string s = ConfigurationManager.AppSettings["CoasterLoadFromAPI"] + "";
                    if (string.IsNullOrEmpty(s))
                    {
                        return TimeSpan.MaxValue;
                    }

                    coasterLoadFromAPI = TimeSpan.Parse(s);
                }
                return coasterLoadFromAPI.Value;
            }
        }

        private static TimeSpan? orange5FilterAPI;
        public static TimeSpan Orange5FilterAPI
        {
            get
            {
                if (orange5FilterAPI == null)
                {
                    string s = ConfigurationManager.AppSettings["Orange5FilterAPI"] + "";
                    if (string.IsNullOrEmpty(s))
                    {
                        return TimeSpan.MaxValue;
                    }

                    orange5FilterAPI = TimeSpan.Parse(s);
                }
                return orange5FilterAPI.Value;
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
        private static SmtpSection smtpSection;
        public static SmtpSection SmtpSectionMail
        {
            get
            {
                if (smtpSection == null)
                {
                   smtpSection = (SmtpSection)ConfigurationManager.GetSection("system.net/mailSettings/smtp");;
                }

                return smtpSection;
            }
        }

        private static bool? sendEmailNotification;
        public static bool SendEmailNotification
        {
            get
            {
                if (sendEmailNotification == null)
                {
                    var sData = ConfigurationManager.AppSettings["SendEmailNotification"] + "";

                    if (sData=="1" ||  sData=="true")
                    {
                        sendEmailNotification = true;
                    }
                    else
                    {
                        sendEmailNotification = false;
                    }
                }

                return sendEmailNotification.Value;
            }
        }
        private static List<string> sendEmailNotificationEmails;
        public static List<string> SendEmailNotificationEmails
        {
            get
            {
                if (sendEmailNotificationEmails == null)
                {
                    var sData = ConfigurationManager.AppSettings["SendEmailNotificationEmails"] + "";

                    if (String.IsNullOrEmpty(sData))
                    {
                        sendEmailNotificationEmails = new List<string>();
                    }
                    else
                    {
                        sendEmailNotificationEmails = new List<string>(sData.Split(','));
                    }
                }

                return sendEmailNotificationEmails;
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
        
        private static string exceptDeleteProductSkusPath;
        public static string ExceptDeleteProductSkusPath
        {
            get
            {
                if (exceptDeleteProductSkusPath == null)
                {
                    exceptDeleteProductSkusPath = ConfigurationManager.AppSettings["ExceptDeleteProductSkusPath"] + "";
                }

                return exceptDeleteProductSkusPath;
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
       
        public static string ServiceApiUrl
        {
            get
            {
                return ConfigurationManager.AppSettings["ServiceApiUrl"] + "";
            }
        }

        private static string ashleyWarehouse;
        public static string AshleyWarehouse
        {
            get
            {
                if (ashleyWarehouse == null)
                {
                    ashleyWarehouse = ConfigurationManager.AppSettings["AshleyWarehouse"] + "";
                }

                return ashleyWarehouse;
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

        public static List<FurnitureCommon.BigcommerceSetting> BigcommerceSettings
        {
            get
            {
                 var serializer = new XmlSerializer(typeof(List<FurnitureCommon.BigcommerceSetting>));

                var bigcommerceSettings = new List<FurnitureCommon.BigcommerceSetting>();

                var path = SSettings.BigcommerceXmlSettingsPath;
                

                using (Stream reader = new FileStream(path, FileMode.Open))
                {
                    // Call the Deserialize method to restore the object's state.
                    bigcommerceSettings = (List<FurnitureCommon.BigcommerceSetting>)serializer.Deserialize(reader);
                }
                return bigcommerceSettings;
            }
        }

        private static string bigcommerceSettingsApp;
        public static string BigcommerceSettingsAppPath
        {
            get
            {
                if (bigcommerceSettingsApp == null)
                {
                    bigcommerceSettingsApp = ConfigurationManager.AppSettings["BigcommerceSettingsApp"] + "";
                }

                return bigcommerceSettingsApp;
            }
        }

        private static string bigcommerceSettingsAppLocalPathFolders;
        public static string BigcommerceSettingsAppLocalPathFolders
        {
            get
            {
                if (bigcommerceSettingsAppLocalPathFolders == null)
                {
                    bigcommerceSettingsAppLocalPathFolders = ConfigurationManager.AppSettings["BigcommerceSettingsAppLocalPathFolders"] + "";
                }

                return bigcommerceSettingsAppLocalPathFolders;
            }
        }

        private static string bigcommerceSettingsTangoList;
        public static string BigcommerceSettingsTangoList
        {
            get
            {
                if (bigcommerceSettingsTangoList == null)
                {
                    bigcommerceSettingsTangoList = ConfigurationManager.AppSettings["BigcommerceSettingsTangoList"] + "";
                }

                return bigcommerceSettingsTangoList;
            }
        }

        private static string bigcommerceSettingsTopFolderName;
        public static string BigcommerceSettingsTopFolderName
        {
            get
            {
                if (bigcommerceSettingsTopFolderName == null)
                {
                    bigcommerceSettingsTopFolderName = ConfigurationManager.AppSettings["BigcommerceSettingsTopFolderName"] + "";
                }

                return bigcommerceSettingsTopFolderName;
            }
        }

        private static string bigcommerceFiltersSettingsPath;
        public static string BigcommerceFiltersSettingsPath
        {
            get
            {
                if (bigcommerceFiltersSettingsPath == null)
                {
                    bigcommerceFiltersSettingsPath = ConfigurationManager.AppSettings["BigcommerceFiltersSettingsPath"] + "";
                }

                return bigcommerceFiltersSettingsPath;
            }
        }

        private static string bigcommerceXmlSettingsPath;
        public static string BigcommerceXmlSettingsPath
        {
            get
            {
                if (bigcommerceXmlSettingsPath == null)
                {
                    bigcommerceXmlSettingsPath = ConfigurationManager.AppSettings["BigcommerceXmlSettingsPath"] + "";
                }

                return bigcommerceXmlSettingsPath;
            }
        }


     /*   public static List<BigcommerceSetting> FilterList
        {
            get
            {
                var serializer = new XmlSerializer(typeof(List<BigcommerceSetting>));

                var bigcommerceSettings = new List<BigcommerceSetting>();

                var path = SSettings.BigcommerceXmlSettingsPath;


                using (Stream reader = new FileStream(path, FileMode.Open))
                {
                    // Call the Deserialize method to restore the object's state.
                    bigcommerceSettings = (List<BigcommerceSetting>)serializer.Deserialize(reader);
                }
                return bigcommerceSettings;
            }
        }*/

        private static string bigcommerceProductJsonPath;
        public static string BigcommerceProductJsonPath
        {
            get
            {
                if (bigcommerceProductJsonPath == null)
                {
                    bigcommerceProductJsonPath = ConfigurationManager.AppSettings["BigcommerceProductJsonPath"] + "";
                }

                return bigcommerceProductJsonPath;
            }
        }

        private static string coasterBaseUrl;
        public static string CoasterBaseUrl
        {
            get
            {
                if (coasterBaseUrl == null)
                {
                    coasterBaseUrl = ConfigurationManager.AppSettings["CoasterBaseUrl"] + "";
                }

                return coasterBaseUrl;
            }
        }
        private static string coasterKeyCode;
        public static string CoasterKeyCode
        {
            get
            {
                if (coasterKeyCode == null)
                {
                    coasterKeyCode = ConfigurationManager.AppSettings["CoasterKeyCode"] + "";
                }

                return coasterKeyCode;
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
        
        private static string bigCommmerceChannel;
        public static string BigCommmerceChannel
        {
            get
            {
                if (bigCommmerceChannel == null)
                {
                    bigCommmerceChannel = ConfigurationManager.AppSettings["BigCommmerceChannel"] + "";
                }

                return bigCommmerceChannel;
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


        private static string metaDescription;
        public static string MetaDescription
        {
            get
            {
                if (metaDescription == null)
                {
                    metaDescription = ConfigurationManager.AppSettings["MetaDescription"] + "";
                }

                return metaDescription;
            }
        }
         private static string pageTitle;
         public static string PageTitle
        {
            get
            {
                if (pageTitle == null)
                {
                    pageTitle = ConfigurationManager.AppSettings["PageTitle"] + "";
                }

                return pageTitle;
            }
        }
     
         
         private static string bottomDescription;
         public static string BottomDescription
        {
            get
            {
                if (bottomDescription == null)
                {
                    bottomDescription = ConfigurationManager.AppSettings["BottomDescription"] + "";
                    bottomDescription = bottomDescription.Replace("[", "<").Replace("]", ">");
                }

                return bottomDescription;
            }
        }
       
        private static List<string> metaKeywords;

        public static List<string> MetaKeywords
        {
            get {

                string meta= ConfigurationManager.AppSettings["MetaKeywords"] + "";
                if(! String.IsNullOrEmpty( meta))
                {
                    metaKeywords = new List<string>( meta.Split(','));
                }else
                {
                    metaKeywords = new List<string>(new string[]{ "Furniture" });
                }

                return metaKeywords;
            //{
                //"Interior design Cincinnati",
                //"Interior design",
                //"Furniture",
                //"High End Furniture",
                //"area rugs",
                //"Cincinnati",
                //"Cincinnati Valley",
                //"furniture",
                //"Couch",
                //"Sofa",
                //"Loveseat",
                //"Ashley Furniture",
                //"Ashley Furniture Cincinnati",
                //"Ashley Furniture",
                //"Bedroom furniture",
                //"Dining furniture",
                //"Entertainment Centers",
                //"High End furniture Cincinnati Ohio",
                //"High End furniture Cincinnati Valley",
                //"Home Accessories",
                //"Accessories",
                //"Bedroom Sets",
                //"Interior design  Cincinnati Valley",
                //"Furniture Cincinnati",
                //"Furniture Cincinnati Valley",
                //"Couch Cincinnati Valley",
                //"Sofa Cincinnati Valley",
                //"Loveseat Cincinnati Valley",
                //"Bedroom furniture",
                //"Dining furniture",
                //"Entertainment Centers Cincinnati Valley",
                //"Home Accessories Cincinnati Valley",
                //"Accessories Cincinnati Valley",
                //"Bedroom Sets Cincinnati Valley",
                //"Furniture Cincinnati",
                //"Couch Cincinnati",
                //"Sofa Cincinnati",
                //"Loveseat Cincinnati",
                //"Bedroom furniture Cincinnati",
                //"Dining furniture Cincinnati",
                //"Entertainment Centers Cincinnati",
                //"Home Accessories Cincinnati",
                //"Accessories Cincinnati",
                //"Bedroom Sets Cincinnati",
                //"Mattresses Cincinnati",
                //"Mattresses Cincinnati Valley",
                //"College Furniture",
                //"Xavier University",
                //"University of Cincinnati",
                //"Cincinnati State Technical and Community College",
                //"Dorm Furniture",
                //"Apartment Furniture Cincinnati",
                //"Apartment furniture Cincinnati Valley",
                //"TV Stands",
                //"Artisan Furniture",
                //"Rustic Furniture",
                //"Rustic Furniture Cincinnati",
                //"Rustic Furniture Cincinnati Valley",
                //"Barn wood Furniture",
                //"Furniture online",
                //"Furniture online Cincinnati",
                //"home furniture",
                //"Ohio"
            //};
            }
        }

        public static float FixedPriceShipping = 50;

    }
}