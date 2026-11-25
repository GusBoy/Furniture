using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Checks
{
    /// <summary>
    /// A local stand-in for the REST Admin API's catalog (categories, brands, products of a category), so BcApi and RestCatalogSource
    /// run unchanged against it (BcApi.ApiBaseUrl accepts a loopback address only). It records every request, and any request that
    /// is not a read, so "the generator never writes to the store" is checked on what actually arrived.
    /// </summary>
    internal sealed class RestStub : IDisposable
    {
        private readonly HttpListener listener = new HttpListener();
        private readonly Thread thread;
        private readonly object sync = new object();

        public string BaseUrl { get; private set; }
        public JArray Categories = new JArray();
        public JArray Brands = new JArray();
        public Dictionary<int, JArray> Products = new Dictionary<int, JArray>();
        /// <summary>Rows of channel-assignments ({product_id, channel_id}); null = the store has no such endpoint (403).</summary>
        public JArray ChannelAssignments = null;
        public readonly List<string> Requests = new List<string>();
        public readonly List<string> Writes = new List<string>();

        /// <summary>Decides per request whether to fail it: returns an HTTP status (e.g. 500, 429) or 0 to answer normally.</summary>
        public Func<string, int> Fail = request => 0;

        public RestStub()
        {
            int port;
            var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            BaseUrl = "http://127.0.0.1:" + port + "/stores/";
            listener.Prefixes.Add("http://127.0.0.1:" + port + "/");
            listener.Start();
            thread = new Thread(Loop) { IsBackground = true };
            thread.Start();
        }

        public int RequestsMatching(string text)
        {
            lock (sync) return Requests.Count(r => r.Contains(text));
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
            var line = request.HttpMethod + " " + request.Url.PathAndQuery;
            lock (sync)
            {
                Requests.Add(line);
                if (request.HttpMethod != "GET") Writes.Add(line);
            }

            if (request.HttpMethod != "GET") { Send(context, 200, new JObject()); return; }

            var failure = Fail(line);
            if (failure != 0)
            {
                if (failure == 429) context.Response.Headers["x-rate-limit-time-reset-ms"] = "5";
                Send(context, failure, new JObject { ["status"] = failure, ["title"] = "stub failure " + failure });
                return;
            }

            var path = request.Url.AbsolutePath;
            var query = System.Web.HttpUtility.ParseQueryString(request.Url.Query);
            int page = Math.Max(1, int.TryParse(query["page"], out var p) ? p : 1);
            int limit = int.TryParse(query["limit"], out var l) ? l : 50;

            if (path.EndsWith("/v3/catalog/categories")) { Send(context, 200, Page(Categories, page, limit)); return; }
            if (path.EndsWith("/v3/catalog/products/channel-assignments"))
            {
                if (ChannelAssignments == null) Send(context, 403, new JObject { ["status"] = 403, ["title"] = "no scope" });
                else Send(context, 200, Page(ChannelAssignments, page, limit));
                return;
            }
            if (path.EndsWith("/v3/catalog/brands")) { Send(context, 200, Page(Brands, page, limit)); return; }
            if (path.EndsWith("/v3/catalog/products"))
            {
                var id = int.Parse(query["categories:in"]);
                JArray list;
                Products.TryGetValue(id, out list);
                Send(context, 200, Page(list ?? new JArray(), page, limit));
                return;
            }
            Send(context, 404, new JObject { ["status"] = 404, ["title"] = "no such route" });
        }

        private static JObject Page(JArray all, int page, int limit)
        {
            var totalPages = Math.Max(1, (int)Math.Ceiling(all.Count / (double)limit));
            var items = new JArray(all.Skip((page - 1) * limit).Take(limit));
            return new JObject
            {
                ["data"] = items,
                ["meta"] = new JObject
                {
                    ["pagination"] = new JObject
                    {
                        ["total"] = all.Count, ["count"] = items.Count, ["per_page"] = limit,
                        ["current_page"] = page, ["total_pages"] = totalPages,
                    },
                },
            };
        }

        // BcApi always reads the body through a GZipStream, errors included.
        private static void Send(HttpListenerContext context, int status, JObject body)
        {
            var bytes = Encoding.UTF8.GetBytes(body.ToString(Newtonsoft.Json.Formatting.None));
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";
            context.Response.AddHeader("Content-Encoding", "gzip");
            using (var gzip = new GZipStream(context.Response.OutputStream, CompressionMode.Compress))
            {
                gzip.Write(bytes, 0, bytes.Length);
            }
            context.Response.Close();
        }

        // ---- builders for REST-shaped data ----

        public static JObject Category(int id, int? parent, string name, string url, bool visible = true, int sortOrder = 0)
        {
            return new JObject
            {
                ["id"] = id, ["parent_id"] = parent ?? 0, ["name"] = name, ["is_visible"] = visible, ["sort_order"] = sortOrder,
                ["custom_url"] = url == null ? null : new JObject { ["url"] = url, ["is_customized"] = false },
            };
        }

        public static JObject Product(int id, string name, string sku, int[] categories, bool visible = true, bool thumbnail = true)
        {
            return new JObject
            {
                ["id"] = id, ["name"] = name, ["sku"] = sku, ["price"] = 100, ["sale_price"] = 0, ["retail_price"] = 0,
                ["width"] = 0, ["height"] = 0, ["depth"] = 0, ["weight"] = 0, ["brand_id"] = 0,
                ["categories"] = new JArray(categories), ["is_visible"] = visible,
                ["custom_url"] = new JObject { ["url"] = "/" + name.ToLower().Replace(' ', '-') + "/" },
                ["images"] = new JArray
                {
                    new JObject { ["id"] = 1, ["is_thumbnail"] = false, ["sort_order"] = 1, ["url_standard"] = "https://cdn.example.test/p/" + id + "/second.jpg" },
                    new JObject { ["id"] = 2, ["is_thumbnail"] = thumbnail, ["sort_order"] = 2, ["url_standard"] = "https://cdn.example.test/p/" + id + "/thumb.jpg" },
                },
                ["options"] = new JArray(), ["custom_fields"] = new JArray(),
                ["sort_order"] = 0, ["total_sold"] = 0, ["is_featured"] = false,
                ["inventory_level"] = 0, ["inventory_warning_level"] = 0, ["inventory_tracking"] = "none",
            };
        }
    }
}
