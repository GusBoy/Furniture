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

namespace ShipperProviderIndependence
{
    public static  class WebSettings
    { 
        private static int? maxCarrierProvidersCount;
        public static int MaxCarrierProvidersCount
        {
            get
            {
                if (maxCarrierProvidersCount == null)
                {
                    maxCarrierProvidersCount =Int32.Parse(ConfigurationManager.AppSettings["MaxCarrierProvidersCount"]+"");
                }
                return maxCarrierProvidersCount.Value;
            }
        }
        private static int? maxTimeForRequestFreightClub;
        public static int MaxTimeForRequestFreightClub
        {
            get
            {
                if (maxTimeForRequestFreightClub == null)
                {
                    maxTimeForRequestFreightClub =Int32.Parse(ConfigurationManager.AppSettings["MaxTimeForRequestFreightClub"]+"");
                }
                return maxTimeForRequestFreightClub.Value;
            }
        }
        
        private static Dictionary<string,string> serviceLevelCustomName;
        public static string ServiceLevelCustomName(string id,string defaultName)
        {

            if (serviceLevelCustomName == null)
            {
                serviceLevelCustomName = new Dictionary<string, string>();

                string data = ConfigurationManager.AppSettings["ServiceLevelCustomName"] + "";
                if(string.IsNullOrEmpty(data))
                {
                    return defaultName;
                }
                string[] datapairs = data.Split(';');

                foreach (var pair in datapairs)
                {
                    string[] keyval = pair.Split(':');
                    if (!serviceLevelCustomName.ContainsKey(keyval[0]))
                    {
                        serviceLevelCustomName.Add(keyval[0], keyval[1]);
                    }
                }
            }

            if (serviceLevelCustomName.ContainsKey(id))
            {
                return serviceLevelCustomName[id];
            }

            return defaultName;
        }




        private static int? dispatchDays;
        public static int DispatchDays
        {
            get
            {
                if (dispatchDays == null)
                {
                    dispatchDays =Int32.Parse(ConfigurationManager.AppSettings["DispatchDays"]+"");
                }
                return dispatchDays.Value;
            }

        }
         private static  string [] ignoreDeliveryService;
        public static string [] IgnoreDeliveryService
        {
            get
            {
                if (ignoreDeliveryService == null)
                {
                    string sAcc=ConfigurationManager.AppSettings["IgnoreDeliveryService"] + ""; 

                    ignoreDeliveryService = sAcc.Split(',');
                }
                return ignoreDeliveryService;
            }

        }
        private static  string [] accessorials;
        public static string [] Accessorials
        {
            get
            {
                if (accessorials == null)
                {
                    string sAcc=ConfigurationManager.AppSettings["Accessorials"] + ""; 

                    accessorials = sAcc.Split(',');
                }
                return accessorials;
            }

        } private static string serviceLevelGetRate;
        public static string ServiceLevelGetRate
        {
            get
            {
                if (serviceLevelGetRate == null)
                {
                    serviceLevelGetRate = (ConfigurationManager.AppSettings["ServiceLevelGetRate"] + "");
                }

                return serviceLevelGetRate;
            }

        } 
        private static bool? ignoreAdditionalProducts;

        public static bool IgnoreAdditionalProducts
        {
            get
            {
                if (ignoreAdditionalProducts == null)
                {
                    ignoreAdditionalProducts = (ConfigurationManager.AppSettings["IgnoreAdditionalProducts"] + "")=="1";
                }

                return ignoreAdditionalProducts.Value;
            }

        }


         private static bool? carrierShowName;
        public static bool CarrierShowName
        {
            get
            {
                if (carrierShowName == null)
                {
                    carrierShowName = (ConfigurationManager.AppSettings["CarrierShowName"] + "")=="1";
                }

                return carrierShowName.Value;
            }

        }
        private static bool? addLocalPickup;
        public static bool AddLocalPickup
        {
            get
            {
                if (addLocalPickup == null)
                {
                    addLocalPickup = (ConfigurationManager.AppSettings["AddLocalPickup"] + "")=="1";
                }

                return addLocalPickup.Value;
            }

        }
        
        private static double? deliveryAddPercent;
        public static float DeliveryAddPercent
        {
            get
            {
                if (deliveryAddPercent == null)
                {
                    deliveryAddPercent = Convert.ToDouble(ConfigurationManager.AppSettings["DeliveryAddPercent"] +"");
                }

                return (float)deliveryAddPercent.Value;
            }
        } 

          private static double? exportPriceMultiplier;
        public static float ExportPriceMultiplier
        {
            get
            {
                if (exportPriceMultiplier == null)
                {
                    exportPriceMultiplier = Convert.ToDouble(ConfigurationManager.AppSettings["ExportPriceMultiplier"] +"");
                }

                return (float)exportPriceMultiplier.Value;
            }
        } 
        
        private static bool? runMethodFCGetRates;
        public static bool RunMethodFCGetRates
        {
            get
            {
                if (runMethodFCGetRates == null)
                {
                    runMethodFCGetRates = (ConfigurationManager.AppSettings["RunMethodFCGetRates"] + ""=="1");
                }

                return runMethodFCGetRates.Value;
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


        private static double? exportCoasterPriceMultiplier;
        public static float ExportCoasterPriceMultiplier
        {
            get
            {
                if (exportCoasterPriceMultiplier == null)
                {
                    exportCoasterPriceMultiplier = Convert.ToDouble(ConfigurationManager.AppSettings["ExportCoasterPriceMultiplier"] +"");
                }

                return (float)exportCoasterPriceMultiplier.Value;
            }
        }
        private static List<string> preferDeliveryService;
        public static List<string> PreferDeliveryService
        {
            get
            {
                if (preferDeliveryService == null)
                {
                    var items= (ConfigurationManager.AppSettings["PreferDeliveryService"] + "").Split(',');

                    preferDeliveryService = new List<string>();

                    foreach (var item in items)
                    {
                        if (!string.IsNullOrEmpty(item))
                        {
                            preferDeliveryService.Add(item);
                        }
                    }
                }

                return preferDeliveryService;
            }

        }
   private static string [] serviceLevelNotAssembly;
        public static string [] ServiceLevelNotAssembly
        {
            get
            {
                if (serviceLevelNotAssembly == null)
                {
                    serviceLevelNotAssembly = (ConfigurationManager.AppSettings["ServiceLevelNotAssembly"] + "").Split(',');
                }

                return serviceLevelNotAssembly;
            }

        }
        private static string [] serviceLevel;
        public static string [] ServiceLevel
        {
            get
            {
                if (serviceLevel == null)
                {
                    serviceLevel = (ConfigurationManager.AppSettings["ServiceLevel"] + "").Split(',');
                }

                return serviceLevel;
            }

        }
 private static String pickupLocal;
        public static String PickupLocal
        {
            get
            {
                if (pickupLocal == null)
                {
                    pickupLocal = ConfigurationManager.AppSettings["PickupLocal"] + "";
                }
                return pickupLocal;
            }

        }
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