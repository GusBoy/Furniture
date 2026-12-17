using System;
using System.Security.Cryptography;
using System.Text;
using FurnitureCommon.Filters;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Filter
{
    /// <summary>The merchant's rules file as written and the version the config tag carries for it.</summary>
    public sealed class BuiltRules
    {
        public string Json { get; set; }

        /// <summary>The first 12 lower-case hex characters of the SHA-256 of the file's UTF-8 bytes: new rules, new address, no stale cache.</summary>
        public string Version { get; set; }
    }

    /// <summary>
    /// The merchant's rules (redirects, pins, hides, facet options, texts: design arch-epic-freshclick-parity, AD-20..AD-26) as the file the
    /// storefront reads next to the catalog files: <c>feeds/rules.json</c>. The rules stay the object the merchant saved; the storefront checks
    /// every field itself and ignores what it does not know, so the server only stamps the format, keeps the size in bounds and names the version.
    /// </summary>
    public static class MerchantRulesFile
    {
        public const string FileName = "rules.json";

        /// <summary>The format the storefront reads (rules.js RULES_FORMAT).</summary>
        public const int Format = 1;

        /// <summary>Larger rules are not published: the storefront would spend too long on them, and no limit of the contract needs more.</summary>
        public const int MaxBytes = 512 * 1024;

        /// <summary>Where the file goes in the store's filter folder: next to the catalog files (FeedLayout.Folder).</summary>
        public const string Path = "feeds/" + FileName;

        /// <summary>The file and its version, or null when the store has no rules (none, an empty object, or more than <see cref="MaxBytes"/>).</summary>
        public static BuiltRules Build(FilterSettings settings)
        {
            var rules = settings?.Rules;
            if (rules == null || !rules.HasValues) return null;

            var copy = (JObject)rules.DeepClone();
            copy.Remove("format");
            copy.AddFirst(new JProperty("format", Format));
            var json = copy.ToString(Formatting.None);
            var bytes = new UTF8Encoding(false).GetBytes(json);
            if (bytes.Length > MaxBytes) return null;

            byte[] hash;
            using (var sha = SHA256.Create()) hash = sha.ComputeHash(bytes);
            var hex = new StringBuilder(12);
            for (var i = 0; i < 6; i++) hex.Append(hash[i].ToString("x2"));
            return new BuiltRules { Json = json, Version = hex.ToString() };
        }

        /// <summary>
        /// Writes feeds/rules.json when the store has rules and returns their version (what the config tag must carry), else writes nothing and
        /// returns null. A file left from earlier rules is harmless: the tag no longer names a version, so the storefront never asks for it.
        /// Throws when the store refuses the file.
        /// </summary>
        /// <param name="write">writes a file by its path in the store's filter folder (IFeedStore.Write)</param>
        public static string Write(Action<string, string> write, FilterSettings settings)
        {
            if (write == null) throw new ArgumentNullException(nameof(write));
            var built = Build(settings);
            if (built == null) return null;
            write(Path, built.Json);
            return built.Version;
        }
    }
}
