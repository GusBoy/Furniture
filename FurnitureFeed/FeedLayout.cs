using System;
using System.Linq;
using System.Text;

namespace FurnitureFeed
{
    /// <summary>Names and constants of the files the storefront client reads (see Scripts/storefront and GraphqlAdapter/src/feedfile.js).</summary>
    public static class FeedLayout
    {
        /// <summary>Folder of the new files under the store's filter folder.</summary>
        public const string Folder = "feeds";
        public const string IndexFile = "index.json";
        public const string AllProductsFile = "all-products.json";
        /// <summary>The light file of the suggestions (SuggestFile): the products of all-products with the suggestions' fields only, gzip.</summary>
        public const string SuggestFile = "suggest.json.gz";
        public const int Format = 1;

        /// <summary>Same in every file of a build; the client uses a file only when it carries the signature of the index it read.</summary>
        public const string Signature = "rest-1";

        /// <summary>"/Bedroom/Bedroom-Sets/" -> "bedroom__bedroom-sets.json"; null for the home page. Same rule as the client's feedFileName.</summary>
        public static string FileName(string address)
        {
            var path = (address ?? "").Split('#')[0].Split('?')[0].Trim();
            if (!path.StartsWith("/")) path = "/" + path;
            var withoutSlash = path.TrimEnd('/');
            if (withoutSlash == "") return null;
            var parts = withoutSlash.ToLowerInvariant().Split('/').Where(p => p.Length > 0).Select(EncodeUriComponent);
            return string.Join("__", parts) + ".json";
        }

        /// <summary>JavaScript's encodeURIComponent: everything but letters, digits and - _ . ! ~ * ' ( ) is percent-encoded (UTF-8).</summary>
        public static string EncodeUriComponent(string text)
        {
            var escaped = Uri.EscapeDataString(text);
            return escaped.Replace("%21", "!").Replace("%27", "'").Replace("%28", "(").Replace("%29", ")").Replace("%2A", "*");
        }

        /// <summary>File name of the old client's category file: the category's address, lower case, slashes as underscores.</summary>
        public static string LegacyCategoryFileName(string address)
        {
            return (address ?? "").ToLowerInvariant().Replace("/", "_") + ".json";
        }

        public static string BuildPath(string build, string file)
        {
            return Folder + "/" + build + "/" + file;
        }

        public static string IndexPath
        {
            get { return Folder + "/" + IndexFile; }
        }
    }
}
