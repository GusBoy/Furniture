using System;
using System.Collections.Generic;
using System.Linq;
using BigCommerceAPI.Data;

namespace FurnitureService.Filter
{
    /// <summary>How long a Storefront token lives and how early it is renewed.</summary>
    public sealed class TokenLifetime
    {
        /// <summary>Daily generator run: 14 days, renewed when less than 2 days remain.</summary>
        public static readonly TokenLifetime Daily = new TokenLifetime(0, 14, 2);

        /// <summary>Filter app (no daily run): 12 months, renewed when less than 30 days remain.</summary>
        public static readonly TokenLifetime App = new TokenLifetime(12, 0, 30);

        private readonly int validityMonths;
        private readonly int validityDays;

        public int RotateBeforeDays { get; private set; }

        public TokenLifetime(int validityMonths, int validityDays, int rotateBeforeDays)
        {
            if (validityMonths < 0 || validityDays < 0 || (validityMonths == 0 && validityDays == 0))
            {
                throw new ArgumentOutOfRangeException(nameof(validityDays), "Token validity must be positive.");
            }

            if (rotateBeforeDays < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rotateBeforeDays));
            }

            this.validityMonths = validityMonths;
            this.validityDays = validityDays;
            RotateBeforeDays = rotateBeforeDays;
        }

        /// <summary>True when there is no token, or it expires in less than RotateBeforeDays days.</summary>
        public bool NeedsRotation(string token, long? expiresUnix, DateTimeOffset now)
        {
            if (string.IsNullOrEmpty(token) || expiresUnix == null)
            {
                return true;
            }

            return expiresUnix.Value - now.ToUnixTimeSeconds() < RotateBeforeDays * 86400L;
        }

        public long NewExpiry(DateTimeOffset now)
        {
            return now.AddMonths(validityMonths).AddDays(validityDays).ToUnixTimeSeconds();
        }
    }

    /// <summary>Pure rules for the Storefront token lifecycle (no network, no files).</summary>
    public static class StorefrontTokenPolicy
    {
        public const int ValidityDays = 14;
        public const int RotateBeforeDays = 2;

        /// <summary>Daily-run rules (14 days, rotate under 2 days). Use <see cref="TokenLifetime"/> for other lifetimes.</summary>
        public static bool NeedsRotation(string token, long? expiresUnix, DateTimeOffset now)
        {
            return TokenLifetime.Daily.NeedsRotation(token, expiresUnix, now);
        }

        public static long NewExpiry(DateTimeOffset now)
        {
            return TokenLifetime.Daily.NewExpiry(now);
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
