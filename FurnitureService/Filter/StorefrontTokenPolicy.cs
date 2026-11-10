using System;
using System.Collections.Generic;
using System.Linq;
using BigCommerceAPI.Data;

namespace FurnitureService.Filter
{
    /// <summary>Pure rules for the Storefront token lifecycle (no network, no files).</summary>
    public static class StorefrontTokenPolicy
    {
        public const int ValidityDays = 14;
        public const int RotateBeforeDays = 2;

        /// <summary>True when there is no token, or it expires in less than RotateBeforeDays days.</summary>
        public static bool NeedsRotation(string token, long? expiresUnix, DateTimeOffset now)
        {
            if (string.IsNullOrEmpty(token) || expiresUnix == null)
            {
                return true;
            }

            return expiresUnix.Value - now.ToUnixTimeSeconds() < RotateBeforeDays * 86400L;
        }

        public static long NewExpiry(DateTimeOffset now)
        {
            return now.AddDays(ValidityDays).ToUnixTimeSeconds();
        }

        /// <summary>
        /// CORS origins the token must allow: the live domain, the store URL and the permanent
        /// *.mybigcommerce.com domain. Without all of them the script fails with a CORS error on one of them.
        /// </summary>
        public static List<string> AllowedOrigins(StoreInfo store, string storeHash)
        {
            var origins = new List<string>();

            if (store != null)
            {
                origins.Add(Normalize(store.secure_url));
                if (!string.IsNullOrWhiteSpace(store.domain))
                {
                    origins.Add(Normalize("https://" + store.domain.Trim()));
                }
            }

            if (!string.IsNullOrWhiteSpace(storeHash))
            {
                origins.Add("https://store-" + storeHash.Trim().ToLowerInvariant() + ".mybigcommerce.com");
            }

            return origins.Where(o => !string.IsNullOrEmpty(o)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static string Normalize(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }

            var trimmed = url.Trim().TrimEnd('/').ToLowerInvariant();
            return trimmed.StartsWith("https://") ? trimmed : null;
        }
    }
}
