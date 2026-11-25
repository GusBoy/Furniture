using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace FurnitureService.Checks
{
    /// <summary>
    /// A small WebDAV server in memory (PUT, GET, MKCOL, PROPFIND, DELETE) behind Digest authentication, like the platform's: the framework's
    /// credential handling is exercised for real. Records every request; <see cref="Fail"/> makes chosen requests answer an error.
    /// </summary>
    internal sealed class DavStub : IDisposable
    {
        public const string User = "dav-user";
        public const string Password = "dav-secret";
        private const string Root = "/dav/content/OrangeFilters";
        private const string Realm = "dav";
        private const string Nonce = "dcd98b7102dd2f0e8b11d0f600bfb0c093";

        private readonly HttpListener listener = new HttpListener();
        private readonly object sync = new object();
        /// <summary>Bodies exactly as received.</summary>
        public readonly Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        /// <summary>Content type each file was PUT with.</summary>
        public readonly Dictionary<string, string> ContentTypes = new Dictionary<string, string>(StringComparer.Ordinal);
        public readonly HashSet<string> Folders = new HashSet<string>(StringComparer.Ordinal) { Root };
        public readonly List<string> Requests = new List<string>();

        /// <summary>Returns an HTTP status to answer with instead of handling the request (0 = handle it).</summary>
        public Func<string, int> Fail = request => 0;

        public string BaseUrl { get; private set; }

        public DavStub()
        {
            var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            BaseUrl = "http://127.0.0.1:" + port + Root + "/";
            listener.Prefixes.Add("http://127.0.0.1:" + port + "/");
            listener.Start();
            new Thread(Loop) { IsBackground = true }.Start();
        }

        /// <summary>Path relative to the filter folder, as the store sees it: "feeds/index.json".</summary>
        public string File(string relative)
        {
            var bytes = Bytes(relative);
            return bytes == null ? null : Encoding.UTF8.GetString(bytes);
        }

        public byte[] Bytes(string relative)
        {
            lock (sync) { byte[] body; return Files.TryGetValue(Root + "/" + relative, out body) ? body : null; }
        }

        public string ContentType(string relative)
        {
            lock (sync) { string type; return ContentTypes.TryGetValue(Root + "/" + relative, out type) ? type : null; }
        }

        public void Put(string relative, string text)
        {
            lock (sync)
            {
                var parts = relative.Split('/');
                var folder = Root;
                for (var i = 0; i < parts.Length - 1; i++) { folder += "/" + parts[i]; Folders.Add(folder); }
                Files[Root + "/" + relative] = Encoding.UTF8.GetBytes(text);
            }
        }

        public int Count(string method)
        {
            lock (sync) return Requests.Count(r => r.StartsWith(method + " "));
        }

        public void Dispose()
        {
            try { listener.Stop(); listener.Close(); } catch { }
        }

        private void Loop()
        {
            while (listener.IsListening)
            {
                HttpListenerContext context;
                try { context = listener.GetContext(); } catch { return; }
                try { Handle(context); } catch { try { context.Response.Abort(); } catch { } }
            }
        }

        private void Handle(HttpListenerContext context)
        {
            var request = context.Request;
            byte[] body;
            using (var buffer = new MemoryStream()) { request.InputStream.CopyTo(buffer); body = buffer.ToArray(); }

            if (!Authorized(request))
            {
                context.Response.StatusCode = 401;
                context.Response.AddHeader("WWW-Authenticate", "Digest realm=\"" + Realm + "\", nonce=\"" + Nonce + "\", qop=\"auth\", algorithm=MD5");
                context.Response.Close();
                return;
            }

            var path = Uri.UnescapeDataString(request.Url.AbsolutePath);
            var line = request.HttpMethod + " " + path.Substring(Math.Min(path.Length, Root.Length)).TrimStart('/');
            lock (sync) Requests.Add(line);
            var failure = Fail(line);
            if (failure != 0) { Reply(context, failure, null); return; }

            lock (sync)
            {
                var key = path.TrimEnd('/');
                switch (request.HttpMethod)
                {
                    case "PUT":
                        if (!Folders.Contains(Parent(key))) { Reply(context, 409, null); return; }
                        var existed = Files.ContainsKey(key);
                        Files[key] = body;
                        ContentTypes[key] = request.ContentType;
                        Reply(context, existed ? 204 : 201, null);
                        return;
                    case "GET":
                        if (Files.ContainsKey(key)) ReplyBytes(context, 200, Files[key]); else Reply(context, 404, null);
                        return;
                    case "MKCOL":
                        if (Folders.Contains(key)) { Reply(context, 405, null); return; }
                        if (!Folders.Contains(Parent(key))) { Reply(context, 409, null); return; }
                        Folders.Add(key);
                        Reply(context, 201, null);
                        return;
                    case "DELETE":
                        if (Folders.Contains(key))
                        {
                            Folders.RemoveWhere(f => f == key || f.StartsWith(key + "/", StringComparison.Ordinal));
                            foreach (var f in Files.Keys.Where(f => f.StartsWith(key + "/", StringComparison.Ordinal)).ToList()) Files.Remove(f);
                            Reply(context, 204, null);
                        }
                        else if (Files.Remove(key)) Reply(context, 204, null);
                        else Reply(context, 404, null);
                        return;
                    case "PROPFIND":
                        if (!Folders.Contains(key)) { Reply(context, 404, null); return; }
                        var xml = new StringBuilder("<?xml version=\"1.0\"?><D:multistatus xmlns:D=\"DAV:\">");
                        xml.Append("<D:response><D:href>" + key + "/</D:href><D:propstat><D:prop><D:resourcetype><D:collection/></D:resourcetype></D:prop></D:propstat></D:response>");
                        foreach (var child in Folders.Where(f => Parent(f) == key))
                            xml.Append("<D:response><D:href>" + child + "/</D:href><D:propstat><D:prop><D:resourcetype><D:collection/></D:resourcetype></D:prop></D:propstat></D:response>");
                        foreach (var child in Files.Keys.Where(f => Parent(f) == key))
                            xml.Append("<D:response><D:href>" + child + "</D:href><D:propstat><D:prop><D:resourcetype/></D:prop></D:propstat></D:response>");
                        xml.Append("</D:multistatus>");
                        Reply(context, 207, xml.ToString());
                        return;
                }
                Reply(context, 501, null);
            }
        }

        private static string Parent(string path)
        {
            var i = path.LastIndexOf('/');
            return i <= 0 ? "" : path.Substring(0, i);
        }

        private static void Reply(HttpListenerContext context, int status, string body)
        {
            ReplyBytes(context, status, body == null ? null : Encoding.UTF8.GetBytes(body));
        }

        private static void ReplyBytes(HttpListenerContext context, int status, byte[] bytes)
        {
            context.Response.StatusCode = status;
            if (bytes != null)
            {
                context.Response.ContentType = status == 207 ? "application/xml" : "application/json";
                context.Response.OutputStream.Write(bytes, 0, bytes.Length);
            }
            context.Response.Close();
        }

        private static string Md5(string text)
        {
            using (var md5 = MD5.Create()) return string.Concat(md5.ComputeHash(Encoding.UTF8.GetBytes(text)).Select(b => b.ToString("x2")));
        }

        private static bool Authorized(HttpListenerRequest request)
        {
            var header = request.Headers["Authorization"];
            if (header == null || !header.StartsWith("Digest ")) return false;
            Func<string, string> field = name =>
            {
                var m = Regex.Match(header, name + "=(?:\"([^\"]*)\"|([^,\\s]+))");
                return m.Success ? (m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value) : null;
            };
            if (field("username") != User || field("nonce") != Nonce) return false;
            var ha1 = Md5(User + ":" + Realm + ":" + Password);
            var ha2 = Md5(request.HttpMethod + ":" + field("uri"));
            var expected = Md5(ha1 + ":" + Nonce + ":" + field("nc") + ":" + field("cnonce") + ":" + field("qop") + ":" + ha2);
            return expected == field("response");
        }
    }
}
