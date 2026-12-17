using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Xml.Linq;

namespace FurnitureService.Checks
{
    /// <summary>
    /// Opt-in, writes to a real store: uploads a built storefront client (dist/orange-filters-&lt;version&gt;.js) over WebDAV, under its own
    /// versioned name and under the fixed alias the storefront page actually loads (orange-filters-1.2.1.js). Before overwriting the alias it
    /// fetches whatever is live there now and writes it back under FILTER_PUBLISH_CLIENT_PREV's own versioned name, so a byte-identical rollback
    /// copy always exists - first checked against that version's own dist file, so a wrong assumption about what is live stops the run instead
    /// of silently overwriting the rollback copy with the wrong bytes. Needs FILTER_CHECK_XML, FILTER_PUBLISH_STORE, FILTER_PUBLISH_CLIENT=yes,
    /// FILTER_PUBLISH_CLIENT_FILE (path to the new dist/orange-filters-x.y.z.js) and FILTER_PUBLISH_CLIENT_PREV (the version currently live,
    /// e.g. "1.10.0"). Prints sizes, HTTP statuses and the first 12 hex characters of each SHA-256; secrets never.
    /// </summary>
    internal static class ClientPublish
    {
        private const string AliasName = "orange-filters-1.2.1.js";

        public static void Run(Action<string, bool> check)
        {
            var xmlPath = Environment.GetEnvironmentVariable("FILTER_CHECK_XML");
            var storeId = Environment.GetEnvironmentVariable("FILTER_PUBLISH_STORE");
            var clientFile = Environment.GetEnvironmentVariable("FILTER_PUBLISH_CLIENT_FILE");
            var prevVersion = Environment.GetEnvironmentVariable("FILTER_PUBLISH_CLIENT_PREV");
            if (string.IsNullOrEmpty(xmlPath) || string.IsNullOrEmpty(storeId) || Environment.GetEnvironmentVariable("FILTER_PUBLISH_CLIENT") != "yes") return;
            if (string.IsNullOrEmpty(clientFile) || string.IsNullOrEmpty(prevVersion)) { check("client publish: FILTER_PUBLISH_CLIENT_FILE and FILTER_PUBLISH_CLIENT_PREV are set", false); return; }

            var e = XDocument.Load(xmlPath).Descendants("BigcommerceSetting").FirstOrDefault(x => (string)x.Element("StoreId") == storeId);
            if (e == null) { check("client publish: store found in xml", false); return; }
            Func<string, string> f = n => (string)e.Element(n);
            var folder = new Uri(f("WebDavPath").TrimEnd('/') + "/content/OrangeFilters/js/");
            var credential = new NetworkCredential(f("WebDavUser"), f("WebDavToken"));
            Console.WriteLine("client publish: store " + storeId + ", WebDAV host " + folder.Host + ", folder " + folder.AbsolutePath);

            var newBytes = File.ReadAllBytes(clientFile);
            var newVersionName = Path.GetFileName(clientFile);
            var newHash = Hash(newBytes);
            Console.WriteLine("  new file " + newVersionName + ", " + newBytes.Length + " bytes, sha256 " + newHash);

            var prevDist = Path.Combine(Path.GetDirectoryName(clientFile) ?? ".", "orange-filters-" + prevVersion + ".js");
            if (!File.Exists(prevDist)) { check("client publish: FILTER_PUBLISH_CLIENT_PREV's own dist file exists locally (" + prevDist + ")", false); return; }
            var prevDistBytes = File.ReadAllBytes(prevDist);

            byte[] liveAliasBytes;
            int liveStatus;
            try { liveAliasBytes = Get(folder, AliasName, credential, out liveStatus); }
            catch (WebException ex) { check("client publish: fetched the live alias to confirm what is running now", false); Console.WriteLine("  " + ex.Message); return; }
            var liveMatchesPrev = liveAliasBytes != null && Hash(liveAliasBytes) == Hash(prevDistBytes);
            Console.WriteLine("  " + (liveAliasBytes == null ? "alias not found (HTTP " + liveStatus + ")" : "live sha256 " + Hash(liveAliasBytes) + ", expected (dist " + prevVersion + ") " + Hash(prevDistBytes)));
            check("client publish: the live alias is byte-identical to the given previous version's dist file", liveMatchesPrev);
            if (!liveMatchesPrev) return; // wrong assumption about what is live: stop rather than risk a bad rollback copy

            var prevVersionName = "orange-filters-" + prevVersion + ".js";
            int backupStatus;
            byte[] existingBackup = null;
            try { existingBackup = Get(folder, prevVersionName, credential, out backupStatus); } catch (WebException) { backupStatus = 0; }
            if (existingBackup != null && Hash(existingBackup) == Hash(prevDistBytes))
            {
                Console.WriteLine("  rollback copy " + prevVersionName + " already on the store, byte-identical - not rewritten");
            }
            else
            {
                var putStatus = Put(folder, prevVersionName, prevDistBytes, credential);
                Console.WriteLine("  HTTP " + putStatus);
                check("client publish: rollback copy " + prevVersionName + " written", putStatus == 200 || putStatus == 201 || putStatus == 204);
            }

            var newVersionStatus = Put(folder, newVersionName, newBytes, credential);
            Console.WriteLine("  HTTP " + newVersionStatus);
            check("client publish: " + newVersionName + " written", newVersionStatus == 200 || newVersionStatus == 201 || newVersionStatus == 204);
            var aliasStatus = Put(folder, AliasName, newBytes, credential);
            Console.WriteLine("  HTTP " + aliasStatus);
            check("client publish: " + AliasName + " (the page's own script tag) written", aliasStatus == 200 || aliasStatus == 201 || aliasStatus == 204);

            int readBackStatus1, readBackStatus2;
            var readBackVersioned = Get(folder, newVersionName, credential, out readBackStatus1);
            var readBackAlias = Get(folder, AliasName, credential, out readBackStatus2);
            check("client publish: " + newVersionName + " reads back byte-identical", readBackVersioned != null && Hash(readBackVersioned) == newHash);
            check("client publish: " + AliasName + " reads back byte-identical", readBackAlias != null && Hash(readBackAlias) == newHash);
        }

        private static string Hash(byte[] bytes) => string.Concat(SHA256.Create().ComputeHash(bytes).Select(b => b.ToString("x2"))).Substring(0, 12);

        private static byte[] Get(Uri folder, string name, NetworkCredential credential, out int status)
        {
            var request = (HttpWebRequest)WebRequest.Create(new Uri(folder, name));
            request.Method = "GET";
            request.Credentials = credential;
            try
            {
                using (var response = (HttpWebResponse)request.GetResponse())
                {
                    status = (int)response.StatusCode;
                    using (var stream = response.GetResponseStream())
                    using (var copy = new MemoryStream())
                    {
                        stream.CopyTo(copy);
                        return copy.ToArray();
                    }
                }
            }
            catch (WebException ex)
            {
                var response = ex.Response as HttpWebResponse;
                status = response == null ? 0 : (int)response.StatusCode;
                if (response != null) response.Close();
                if (status == 404) return null;
                throw;
            }
        }

        private static int Put(Uri folder, string name, byte[] bytes, NetworkCredential credential)
        {
            var request = (HttpWebRequest)WebRequest.Create(new Uri(folder, name));
            request.Method = "PUT";
            request.Credentials = credential;
            request.ContentType = "application/javascript";
            request.ContentLength = bytes.Length;
            using (var stream = request.GetRequestStream()) stream.Write(bytes, 0, bytes.Length);
            using (var response = (HttpWebResponse)request.GetResponse()) return (int)response.StatusCode;
        }
    }
}
