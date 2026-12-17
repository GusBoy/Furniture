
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
        /// <summary>Public base address of the versioned storefront script files; empty = tags are not published.</summary>
        public static string FilterScriptBaseUrl
        {
            get { return (ConfigurationManager.AppSettings["FilterScriptBaseUrl"] + "").Trim(); }
        }

        /// <summary>
        /// Address of the analytics ingest (<c>POST /e</c> of OrangeFilters.Analytics), https only; empty = no store page collects analytics,
        /// whatever its mode. Not a secret: it is written to the store pages.
        /// </summary>
        public static string AnalyticsEndpoint
        {
            get { return (ConfigurationManager.AppSettings["AnalyticsEndpoint"] + "").Trim(); }
        }

        /// <summary>
        /// Server key of the ingest's <c>POST /a</c> (admin events, design decision 23): a secret, set on the server only, never in the
        /// repository. Empty or shorter than 16 characters = the app sends no admin events.
        /// </summary>
        public static string AnalyticsAdminKey
        {
            get { return (ConfigurationManager.AppSettings["AnalyticsAdminKey"] + "").Trim(); }
        }

        /// <summary>Version of the storefront script the tags point at; empty = tags are not published.</summary>
        public static string FilterScriptVersion
        {
            get { return (ConfigurationManager.AppSettings["FilterScriptVersion"] + "").Trim(); }
        }

        private static string redirectUri;
        public static string RedirectUri
        {
            get
            {
                if (redirectUri == null)
                {
                    redirectUri = ConfigurationManager.AppSettings["RedirectUri"] + "";
                }

                return redirectUri;
            }
        }
        private static SmtpSection smtpSection;
        public static SmtpSection SmtpSectionMail
        {
            get
            {
                if (smtpSection == null)
                {
                    smtpSection = (SmtpSection)ConfigurationManager.GetSection("system.net/mailSettings/smtp"); ;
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

                    if (sData == "1" || sData == "true")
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
        private static string logUrl;
        public static string LogUrl
        {
            get
            {
                if (logUrl == null)
                {
                    logUrl = ConfigurationManager.AppSettings["LogUrl"] + "";
                }

                return logUrl;
            }
        }

        private static string bigcommerceFiltersSettingsPath;
        public static string BigcommerceFiltersSettingsPath
        {
            get
            {
                if (bigcommerceFiltersSettingsPath == null)
                {
                    bigcommerceFiltersSettingsPath = ConfigurationManager.AppSettings["bigcommerceFiltersSettingsPath"] + "";
                }

                return bigcommerceFiltersSettingsPath;
            }
        }

        private static string logError;
        public static string LogError
        {
            get
            {
                if (logError == null)
                {
                    logError = ConfigurationManager.AppSettings["LogError"] + "";
                }

                return logError;
            }
        }

        private static String bigCommerceAppRedirectUri;
        public static String BigCommerceAppRedirectUri
        {
            get
            {
                if (bigCommerceAppRedirectUri == null)
                {
                    bigCommerceAppRedirectUri = ConfigurationManager.AppSettings["BigCommerceAppRedirectUri"] + "";
                }
                return bigCommerceAppRedirectUri;
            }

        }
        private static String bigCommerceAppId;
        public static String BigCommerceAppId
        {
            get
            {
                if (bigCommerceAppId == null)
                {
                    bigCommerceAppId = ConfigurationManager.AppSettings["BigCommerceAppId"] + "";
                }
                return bigCommerceAppId;
            }

        }

        private static String bigCommerceAppSecretId;
        public static String BigCommerceAppSecretId
        {
            get
            {
                if (bigCommerceAppSecretId == null)
                {
                    bigCommerceAppSecretId = ConfigurationManager.AppSettings["BigCommerceAppSecretId"] + "";
                }
                return bigCommerceAppSecretId;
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

        private static int? exportBigCommercePause;
        public static int ExportBigCommercePause
        {
            get
            {
                if (exportBigCommercePause == null)
                {
                    exportBigCommercePause = Int32.Parse(ConfigurationManager.AppSettings["ExportBigCommercePause"] + "") * 1000;
                }

                return exportBigCommercePause.Value;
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

        public static float FixedPriceShipping = 50;

        public static List<BigcommerceSetting> bigcommerceSettings = new List<BigcommerceSetting>();
        public static List<BigcommerceSetting> BigcommerceSettings
        {
            get
            {
                var serializer = new XmlSerializer(typeof(List<BigcommerceSetting>));     

                using (Stream reader = new FileStream(SSettings.BigcommerceXmlSettingsPath, FileMode.Open))
                {
                    // Call the Deserialize method to restore the object's state.
                    bigcommerceSettings = (List<BigcommerceSetting>)serializer.Deserialize(reader);
                }
                return bigcommerceSettings;
            }
            set
            { 
                using (var stream = new FileStream(SSettings.BigcommerceXmlSettingsPath, FileMode.Create))
                {
                    var serializer = new XmlSerializer(typeof(List<BigcommerceSetting>));
                    serializer.Serialize(stream, value);
                }  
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