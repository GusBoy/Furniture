using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Xml.Linq;
using FurnitureFeed;

namespace FurnitureService.Filter
{
    /// <summary>
    /// The store's filter folder over WebDAV (".../dav/content/OrangeFilters/"). The platform's WebDAV answers with Digest (the framework
    /// negotiates it from the credentials; a plain Basic server works too). Every request is repeated a few times after a pause when the
    /// network or the server fails; a refusal (401, 403) is not repeated.
    /// </summary>
    public class WebDavFeedStore : IFeedStore
    {
        private static readonly XNamespace Dav = "DAV:";
        private readonly string baseUrl;
        private readonly NetworkCredential credential;
        private readonly int retries;
        private readonly int pauseMs;
        private readonly int timeoutMs;
        private readonly HashSet<string> knownFolders = new HashSet<string>(StringComparer.Ordinal);

        public WebDavFeedStore(string baseUrl, string user, string password, int retries = 3, int pauseMs = 2000, int timeoutMs = 60000)
        {
            this.baseUrl = baseUrl.TrimEnd('/') + "/";
            credential = new NetworkCredential(user, password);
            this.retries = retries;
            this.pauseMs = pauseMs;
            this.timeoutMs = timeoutMs;
        }

        public void Write(string path, string content)
        {
            EnsureFolders(path);
            var bytes = new UTF8Encoding(false).GetBytes(content);
            Send("PUT", path, bytes, response => { }, "application/json; charset=utf-8");
        }

        public void WriteBytes(string path, byte[] content, string contentType)
        {
            EnsureFolders(path);
            Send("PUT", path, content, response => { }, contentType ?? "application/octet-stream");
        }

        public string Read(string path)
        {
            string text = null;
            Send("GET", path, null, response =>
            {
                using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8)) text = reader.ReadToEnd();
            }, null, allowNotFound: true);
            return text;
        }

        public IList<string> ListFolders(string path)
        {
            var names = new List<string>();
            Send("PROPFIND", path.TrimEnd('/') + "/", Encoding.UTF8.GetBytes("<?xml version=\"1.0\"?><propfind xmlns=\"DAV:\"><prop><resourcetype/></prop></propfind>"), response =>
            {
                XDocument document;
                using (var stream = response.GetResponseStream()) document = XDocument.Load(stream);
                var self = path.Trim('/');
                foreach (var item in document.Descendants(Dav + "response"))
                {
                    var isFolder = item.Descendants(Dav + "collection").Any();
                    var href = (string)item.Element(Dav + "href");
                    if (!isFolder || href == null) continue;
                    var name = Uri.UnescapeDataString(href.TrimEnd('/')).Split('/').Last();
                    if (name.Length > 0 && !href.TrimEnd('/').EndsWith("/" + self, StringComparison.Ordinal)) names.Add(name);
                }
            }, "application/xml", allowNotFound: true, depth: "1");
            return names;
        }

        public void DeleteFolder(string path)
        {
            Send("DELETE", path.TrimEnd('/') + "/", null, response => { }, null, allowNotFound: true);
            knownFolders.RemoveWhere(f => f == path.Trim('/') || f.StartsWith(path.Trim('/') + "/", StringComparison.Ordinal));
        }

        private void EnsureFolders(string filePath)
        {
            var parts = filePath.Split('/');
            var current = "";
            for (var i = 0; i < parts.Length - 1; i++)
            {
                current = current.Length == 0 ? parts[i] : current + "/" + parts[i];
                if (knownFolders.Contains(current)) continue;
                // 405: the folder is already there
                Send("MKCOL", current + "/", null, response => { }, null, allowMethodNotAllowed: true);
                knownFolders.Add(current);
            }
        }

        private void Send(string method, string path, byte[] body, Action<HttpWebResponse> read, string contentType,
            bool allowNotFound = false, bool allowMethodNotAllowed = false, string depth = null)
        {
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    var request = (HttpWebRequest)WebRequest.Create(baseUrl + path);
                    request.Method = method;
                    request.Credentials = credential;
                    request.Timeout = timeoutMs;
                    request.ReadWriteTimeout = timeoutMs;
                    request.UserAgent = "OrangeFilters-FeedJob";
                    if (depth != null) request.Headers["Depth"] = depth;
                    if (contentType != null && body != null) request.ContentType = contentType;
                    if (body != null)
                    {
                        request.ContentLength = body.Length;
                        using (var stream = request.GetRequestStream()) stream.Write(body, 0, body.Length);
                    }
                    else if (method == "MKCOL" || method == "DELETE" || method == "PROPFIND")
                    {
                        request.ContentLength = 0;
                    }
                    using (var response = (HttpWebResponse)request.GetResponse()) read(response);
                    return;
                }
                catch (WebException ex)
                {
                    var response = ex.Response as HttpWebResponse;
                    var status = response == null ? 0 : (int)response.StatusCode;
                    if (response != null) response.Close();
                    if (status == 404 && allowNotFound) return;
                    if (status == 405 && allowMethodNotAllowed) return;
                    var refused = status == 400 || status == 401 || status == 403 || status == 404 || status == 405 || status == 409;
                    if (refused || attempt >= retries)
                    {
                        throw new IOException("WebDAV " + method + " " + path + ": " + (status == 0 ? ex.Status.ToString() : "HTTP " + status) + (attempt > 0 ? " after " + (attempt + 1) + " attempts" : ""), ex);
                    }
                    if (pauseMs > 0) Thread.Sleep(pauseMs * (attempt + 1));
                }
            }
        }
    }
}
