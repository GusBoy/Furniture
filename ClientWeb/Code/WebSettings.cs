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

namespace ClientWeb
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


        private static String secretKeyToRunFurnitureService;

        public static String SecretKeyToRunFurnitureService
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



    }
}