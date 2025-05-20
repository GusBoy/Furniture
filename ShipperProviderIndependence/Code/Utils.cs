using NLog;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Caching;


namespace ShipperProviderIndependence
{
    public class Utils
    {
        static private Logger logger = LogManager.GetLogger("defaultLogger");
        static private Logger loggerMail = LogManager.GetLogger("mailLogger");
        static private Logger loggerSchedule = LogManager.GetLogger("scheduleLogger");
        static private Logger loggerTranslate = LogManager.GetLogger("translateLogger");

        public const string DATE_ISO_FORMAT = "yyyy-MM-dd HH':'mm':'ss";

        #region Logger

        static public void AddLog(string proc, string info, LogLevel level)
        {
            try
            {
                logger.Log(level, proc + ": " + info);
            }
            catch { }
        }
        static public void AddLogMail(string proc, string info, LogLevel level)
        {
            loggerMail.Log(level, proc + ": " + info);
        }


        #endregion

        #region Validator
        public static string RandomString(int length)
        {
            Random random = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            return new string(Enumerable.Repeat(chars, length)
              .Select(s => s[random.Next(s.Length)]).ToArray());
        }


        public static string RequiredFieldValidator(string columnName, string param)
        {
            if (String.IsNullOrEmpty(param))
                return columnName + "  needs to be entered.";
            else
                return null;
        }

        public static string RegularExpressionValidator(string columnName, string param, string regexpattern, string errorMessage)
        {
            Regex regex = new Regex(regexpattern, RegexOptions.IgnoreCase);
            Match m = regex.Match(param);

            if (m.Success)
                return null;
            else
            {
                return errorMessage;
            }
        }

        public static string CompareValidator(string columnName, string columnName1, string param, string param1)
        {
            if (param != param1)
                return columnName + "  needs to be equal to " + columnName1;
            else
                return null;
        }
        #endregion

        public static string FirstCharToUpper(string input)
        {
            if (String.IsNullOrEmpty(input))
                throw new ArgumentException("ARGH!");
            return input.First().ToString().ToUpper() + String.Join("", input.Skip(1));
        }

        public static float GetPriceMultiplier(string sku)
        {
             if (sku.StartsWith("CST-"))
            {
                return WebSettings.ExportCoasterPriceMultiplier;
            }

            return WebSettings.ExportPriceMultiplier;
        }


        public static double GenerateTokenExpiration(DateTime clientTimeNow, int seconds)
        {
            DateTime origin = new DateTime(1970, 1, 1, 0, 0, 0);
            DateTime expireTime = clientTimeNow.AddSeconds(seconds);
            TimeSpan diff = expireTime - origin;
            return Math.Floor(diff.TotalSeconds);
        }
 
        public static bool CheckExportError(string error)
        {
            if (error == null) return false;

            if ( error.Contains("HttpStatus:400 [invalid_reason, The resource at 'https://")
                 || error.Contains("HttpStatus:422 [weight, Please provide a weight.]")
                 || error.Contains("HttpStatus:422 [image_url, The image file ")
                || error.Contains("WebException:System.Net.WebException: The remote server returned an error: (429) Too Many Requests.")
                 )
            {
                return false;
            }

            return true;
        }


        public static string Base64Encode(string plainText)
        {
            var plainTextBytes = System.Text.Encoding.UTF8.GetBytes(plainText);
            return System.Convert.ToBase64String(plainTextBytes);
        }


        public static string Base64Decode(string base64EncodedData)
        {
            var base64EncodedBytes = System.Convert.FromBase64String(base64EncodedData);
            return System.Text.Encoding.UTF8.GetString(base64EncodedBytes);
        }


        public static string sha256(string stringContent)
        {
            SHA256Managed crypt = new SHA256Managed();
            string hash = String.Empty;
            byte[] crypto = crypt.ComputeHash(Encoding.UTF8.GetBytes(stringContent), 0, Encoding.UTF8.GetByteCount(stringContent));
            foreach (byte bit in crypto)
            {
                hash += bit.ToString("x2");
            }
            return hash;
        }

       
 
       


         public static string AntiXSS(string sparam)
        {
            if (sparam != null)
            {
                sparam = sparam.Replace("&", "&amp;");
                sparam = sparam.Replace("<", "&lt;");
                sparam = sparam.Replace(">", "&gt;");
                sparam = sparam.Replace("\"", "&quot;");
                sparam = sparam.Replace("'", "&#x27;");
                sparam = sparam.Replace("/", "&#x2F;");
            }

            return sparam;
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="key"></param>
        /// <param name="data"></param>
        public static void CacheAdd(string key, object data)
        {
            if (System.Web.HttpRuntime.Cache[key] == null)
            {

                System.Web.HttpRuntime.Cache.Insert(key, data);

            }
            else
            {
                System.Web.HttpRuntime.Cache[key] = data;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="key"></param>
        /// <param name="data"></param>
        /// <param name="minutes">Absolute Expiration</param>
        public static void CacheAddAbsoluteExp(string key, object data, int minutes)
        {
            if (System.Web.HttpRuntime.Cache[key] != null)
            {
                System.Web.HttpRuntime.Cache.Remove(key);
            }

            System.Web.HttpRuntime.Cache.Insert(key, data, null, DateTime.Now.AddMinutes(minutes), Cache.NoSlidingExpiration);
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="key"></param>
        /// <param name="data"></param>
        /// <param name="minutes">Absolute Expiration</param>
        public static void CacheAddSlidingExp(string key, object data, int minutes)
        {
            if (System.Web.HttpRuntime.Cache[key] == null)
            {
                System.Web.HttpRuntime.Cache.Insert(key, data, null, Cache.NoAbsoluteExpiration, TimeSpan.FromMinutes(minutes));
            }

            System.Web.HttpRuntime.Cache[key] = data;
        }

        public static object CacheRemove(string key)
        {

            return System.Web.HttpRuntime.Cache.Remove(key);
        }

        public static object CacheGet(string key)
        {
            return System.Web.HttpRuntime.Cache[key];
        }


        public static string EuroFormat(double price)
        {
            NumberFormatInfo provider = new NumberFormatInfo();
            provider.NumberDecimalSeparator = ".";
            provider.NumberGroupSeparator = ",";
            return String.Format("€ {0}", price.ToString("0,0.00", provider));
        }
        public static string EuroFormat(double? price)
        {
            if (price != null)
            {
                return EuroFormat(price.Value);
            }
            return "€ 0.00";
        }

 
        

        



        public static string StreamToString(Stream stream)
        {
            stream.Position = 0;
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }


       

        /// <summary>
        /// Checks whether the given Email-Parameter is a valid E-Mail address.
        /// </summary>
        /// <param name="email">Parameter-string that contains an E-Mail address.</param>
        /// <returns>True, when Parameter-string is not null and 
        /// contains a valid E-Mail address;
        /// otherwise false.</returns>
        public static bool IsEmail(string email)
        {
            string MatchEmailPattern = @"^(([\w-]+\.)+[\w-]+|([a-zA-Z]{1}|[\w-]{2,}))@"
                                            + @"((([0-1]?[0-9]{1,2}|25[0-5]|2[0-4][0-9])\.([0-1]?
				                                [0-9]{1,2}|25[0-5]|2[0-4][0-9])\."
                                                    + @"([0-1]?[0-9]{1,2}|25[0-5]|2[0-4][0-9])\.([0-1]?
				                                        [0-9]{1,2}|25[0-5]|2[0-4][0-9])){1}|"
                                                        + @"([a-zA-Z0-9]+[\w-]+\.)+[a-zA-Z]{1}[a-zA-Z0-9-]{1,23})$";
            if (email != null) return System.Text.RegularExpressions.Regex.IsMatch(email, MatchEmailPattern);
            else return false;
        }


 
         
      


    }
}