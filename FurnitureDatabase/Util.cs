using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using System.Text.RegularExpressions;

namespace FurnitureDatabase
{
    public  class SpecialDateTimeConverter : DateTimeConverterBase
    {
        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            throw new NotImplementedException();
        }

        public override void WriteJson(JsonWriter writer, object value, Newtonsoft.Json.JsonSerializer serializer)
        {
            writer.WriteValue(((DateTime)value).ToString("yyyy-MM-dd HH:mm:ss.fff"));
        }
    }


    public static class ObjectCopier
    {
        /// <summary>
        /// Perform a deep Copy of the object.
        /// </summary>
        /// <typeparam name="T">The type of object being copied.</typeparam>
        /// <param name="source">The object instance to copy.</param>
        /// <returns>The copied object.</returns>
        public static T DeepClone<T>(T source)
        {
            if (!typeof(T).IsSerializable)
            {
                throw new ArgumentException("The type must be serializable.", "source");
            }

            // Don't serialize a null object, simply return the default for that object
            if (Object.ReferenceEquals(source, null))
            {
                return default(T);
            }

            IFormatter formatter = new BinaryFormatter();
            Stream stream = new MemoryStream();
            using (stream)
            {
                formatter.Serialize(stream, source);
                stream.Seek(0, SeekOrigin.Begin);
                return (T)formatter.Deserialize(stream);
            }
        }
    }

    public static class Util
    {

 
        public static bool ContainsWords(string textWhereToSearch, string searchWords)
        {
            if (textWhereToSearch.Contains(searchWords)) return true;
            searchWords = searchWords.Trim();
            if (!searchWords.Contains(" ")) return false;
            var wordList = searchWords.Split(' ');
            foreach (var word in wordList)
            {
                if (!textWhereToSearch.Contains(word)) return false;
            }
            return true;
        }

        public static bool IsNumeric(string Expression)
        {
            double retNum;

            bool isNum = Double.TryParse(Expression, System.Globalization.NumberStyles.Any, System.Globalization.NumberFormatInfo.InvariantInfo, out retNum);
            return isNum;
        }

        public static SpecialDateTimeConverter dateTimeConverter = new SpecialDateTimeConverter();

        public static byte[] ObjectToByteArray(Object obj, bool usingJson)
        {
            if (usingJson)
            {
                //return Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(obj));
          
                string sSerialized = JsonConvert.SerializeObject(obj,new SpecialDateTimeConverter());
                //Ascii
                return Encoding.UTF8.GetBytes(sSerialized);
            }
            else
            {
                if (obj == null)
                    return null;
                BinaryFormatter bf = new BinaryFormatter();
                using (MemoryStream ms = new MemoryStream())
                {
                    bf.Serialize(ms, obj);
                    return ms.ToArray();
                }
            }
        }


        // Convert a byte array to an Object
        public static Object ByteArrayToObject(byte[] arrBytes)
        {
            MemoryStream memStream = new MemoryStream();
            BinaryFormatter binForm = new BinaryFormatter();
            memStream.Write(arrBytes, 0, arrBytes.Length);
            memStream.Seek(0, SeekOrigin.Begin);
            Object obj = (Object)binForm.Deserialize(memStream);

            return obj;

        }

        public static string GetShortUniqueString(int length)
        {
            long i = 1;
            foreach (byte b in Guid.NewGuid().ToByteArray())
            {
                i *= ((int)b + 1);
            }
            string retStr = string.Format("{0:x}", i - DateTime.Now.Ticks);
            for (int j = 0; j < 45; j++)
            {
                Random rnd = new Random();
                int n = rnd.Next(1, retStr.Length - 1);
                retStr = retStr.Substring(0, n) + retStr.ToUpper()[n] + retStr.Substring(n + 1, retStr.Length - n - 1);
            }
            if(length>= retStr.Length)  return retStr;
            return retStr.Substring(0, length);
        }

        /// <summary>
        /// Upper string
        /// </summary>
        /// <param name="length"></param>
        /// <returns></returns>
        public static string RandomString(int length)
        {
            Random random = new Random();
                const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            return new string(Enumerable.Repeat(chars, length)
              .Select(s => s[random.Next(s.Length)]).ToArray());
        }


        public static string RequiredFieldValidator(string columnName,string param)
        {
            if (String.IsNullOrEmpty(param))
                return columnName + "  needs to be entered.";
            else
                return null;
        }

        public static string RegularExpressionValidator(string columnName, string param,string regexpattern,string errorMessage)
        {
            Regex regex = new Regex(regexpattern, RegexOptions.IgnoreCase);
            Match m = regex.Match(param);

            if (m.Success)
                return null;
            else {
                return errorMessage;
            }
        }

        public static string CompareValidator(string columnName, string columnName1, string param, string param1)
        {
            if (param != param1)
                return columnName + "  needs to be equal to "+columnName1;
            else
                return null;
        }

   /*     public static void LogProductMoving(RentalProductItem rentalProductItem, ConsumableProduct consumableProduct, BinNumber binNumberOld, BinNumber binNumberNew, int quantity, string description, OSSDBlocal db)
        {
            try
            {
                if (rentalProductItem == null && consumableProduct == null) return;
                if (quantity == 0) return;
                string rootPath = Directory.GetParent(System.Reflection.Assembly.GetExecutingAssembly().Location).FullName + "\\Logs\\ProductMoveLog";
                if (!Directory.Exists(rootPath))
                {
                    Directory.CreateDirectory(rootPath);
                }
                var fileName = rootPath + "\\";
                var fileShortName = "";
                if (rentalProductItem != null)
                {
                    fileShortName = rentalProductItem.UniqueUnitNumber + "_" + rentalProductItem.ProductId + "_rental.log";
                }
                if (consumableProduct != null)
                {
                    fileShortName = consumableProduct.ProductNumber + "_" + consumableProduct.ProductId + ".log";
                }
                fileShortName = string.Join(" ", fileShortName.Split(Path.GetInvalidFileNameChars()));

                fileName += fileShortName;
                if (!File.Exists(fileName))
                {
                    var fileStream = File.Create(fileName);
                    fileStream.Close();
                }
                var text2Append = DateTime.Now.ToString();
                if (binNumberOld != null)
                {
                    text2Append += " from " + binNumberOld.BinNum + "(" + binNumberOld.BinId + ")";
                }
                if (binNumberNew != null)
                {
                    text2Append += " to " + binNumberNew.BinNum + "(" + binNumberNew.BinId + ")";
                }
                text2Append += " qnty: " + quantity;
                if (!string.IsNullOrEmpty(description)) text2Append += " (" + description + ")";
                if (consumableProduct != null)
                {
                    var total = 0;
                    var binsText = "";
                    var consBins = db.ConsumableBins.Include(b => b.BinNumber).Where(x => x.ProductId == consumableProduct.ProductId).AsNoTracking().ToList();
                    foreach (var bin in consBins)
                    {
                        total += bin.Quantity;
                        binsText += bin.BinNumber.BinNum + "(" + bin.Quantity + "),";
                    }
                    if (binsText.EndsWith(",")) binsText = binsText.Substring(0, binsText.Length - 1);
                    text2Append += " total: " + total + " " + binsText;
                }
                File.AppendAllText(fileName, text2Append + Environment.NewLine);
            }catch(Exception)
            {
                //logs not important
            }
        }

        public static string GetDBValidationErrors(Exception ex)
        {
            StringBuilder sError = new StringBuilder();

            if (ex is System.Data.Entity.Validation.DbEntityValidationException)
            {
                System.Data.Entity.Validation.DbEntityValidationException ExDb = ex as System.Data.Entity.Validation.DbEntityValidationException;

                if (ExDb.EntityValidationErrors != null)
                {
                    var list = ExDb.EntityValidationErrors.ToList();
                    foreach (var l in list)
                    {
                        sError.Append(" ");
                        if (l.ValidationErrors != null)
                        {
                            var lE = l.ValidationErrors.ToList();
                            if (lE != null)
                            {
                                foreach (var r in lE)
                                {
                                    sError.Append(r.PropertyName + ":" + r.ErrorMessage);
                                }
                            }
                        }
                    }
                }
            }



            return sError.ToString();
        }
   */
    }
}
