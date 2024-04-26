 using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Xml;
using System.Xml.Serialization;
using System.Runtime.Serialization;
using System.IO;
using System.Configuration;
using System.Net.Configuration;
using System.Net.Mail;
using System.Text;

namespace ShipperProvider
{
    public static  class WebSettings
    {
        private static String versionApp;
        public static String VersionApp
        {
            get
            {
                if (versionApp == null)
                {
                    versionApp = ConfigurationManager.AppSettings["VersionApp"] + "";
                }
                return versionApp;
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

        private static String carrierName;
        public static String CarrierName
        {
            get
            {
                if (carrierName == null)
                {
                    carrierName = ConfigurationManager.AppSettings["CarrierName"] + "";
                }
                return carrierName;
            }

        }
  private static String freightClubAppUrl;
        public static String FreightClubAppUrl
        {
            get
            {
                if (freightClubAppUrl == null)
                {
                    freightClubAppUrl = ConfigurationManager.AppSettings["FreightClubAppUrl"] + "";
                }
                return freightClubAppUrl;
            }

        }
  private static String freightClubSecretId;
        public static String FreightClubSecretId
        {
            get
            {
                if (freightClubSecretId == null)
                {
                    freightClubSecretId = ConfigurationManager.AppSettings["FreightClubSecretId"] + "";
                }
                return freightClubSecretId;
            }

        }

        private static String pathBackup;

        public static String PathBackup
        {
            get
            {
                if (pathBackup == null)
                {
                    pathBackup = ConfigurationManager.AppSettings["PathBackup"] + "";
                }
                return pathBackup;
            }

        }



    }
}