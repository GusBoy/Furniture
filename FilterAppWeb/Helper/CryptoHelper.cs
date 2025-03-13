using FilterAppWeb.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;

namespace FilterAppWeb.Helper
{
    public class CryptoHelper
    {        
        public static VerifiedSignedRequest VerifySignedRequest(string signedRequest, string secret)
        {
            string[] parts = signedRequest.Split('.');
            string encodedData = parts[0];
            string encodedSignature = parts[1];

            // decode the data
            string signature = Encoding.UTF8.GetString(Convert.FromBase64String(encodedSignature));
            string jsonStr = Encoding.UTF8.GetString(Convert.FromBase64String(encodedData));

            // confirm the signature
            string expectedSignature;
            using (var hmacsha256 = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
            {
                expectedSignature = ByteToString(hmacsha256.ComputeHash(Encoding.UTF8.GetBytes(jsonStr)));
            }
            if (!SlowEquals(Encoding.UTF8.GetBytes(expectedSignature), Encoding.UTF8.GetBytes(signature)))
            {
                Console.Error.WriteLine("Bad signed request from BigCommerce!");
                return null;
            }        

            return JsonConvert.DeserializeObject<VerifiedSignedRequest>(jsonStr);
        }

        // from: https://bryanavery.co.uk/cryptography-net-avoiding-timing-attack/
        static bool SlowEquals(byte[] a, byte[] b)
        {
            uint diff = (uint)a.Length ^ (uint)b.Length;
            for (int i = 0; i < a.Length && i < b.Length; i++)
                diff |= (uint)(a[i] ^ b[i]);
            return diff == 0;
        }

        // from: https://stackoverflow.com/a/12804391/7414734
        static string ByteToString(byte[] buff)
        {
            string sbinary = "";
            for (int i = 0; i < buff.Length; i++)
                sbinary += buff[i].ToString("X2"); /* hex format */
            return sbinary.ToLower();
        }
    }
}