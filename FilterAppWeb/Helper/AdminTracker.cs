using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FilterAppWeb.Helper
{
    /// <summary>
    /// Sends the app's admin events (built by <see cref="AdminEvents"/>) to POST /a of the analytics ingest
    /// (openspec/changes/filter-analytics, design decision 23). The admin must work exactly as before when the ingest is slow, down or
    /// not configured: every send has a short timeout, nothing is retried, nothing throws, and <see cref="Send"/> does not wait at all.
    /// The address is the ingest's /e from config with /a in its place; the server key comes from config too (never from code).
    /// </summary>
    public sealed class AdminTracker
    {
        public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(2);
        public const int MinKeyLength = 16;

        private readonly Uri _url;
        private readonly string _key;
        private readonly HttpClient _http;
        private readonly Action<string> _log;

        public AdminTracker(string ingestEndpoint, string serverKey, HttpMessageHandler handler = null, TimeSpan? timeout = null, Action<string> log = null)
        {
            _key = (serverKey ?? "").Trim();
            _url = _key.Length >= MinKeyLength ? AdminUrl(ingestEndpoint) : null;
            _http = handler == null ? new HttpClient() : new HttpClient(handler, disposeHandler: false);
            _http.Timeout = timeout ?? DefaultTimeout;
            _log = log ?? (m => { });
        }

        /// <summary>False without an https ingest address or a server key of 16+ characters: then nothing is ever sent.</summary>
        public bool Enabled { get { return _url != null; } }

        public Uri Url { get { return _url; } }

        /// <summary>https://host/path/e becomes https://host/path/a; anything else (http, another path, no address) gives null.</summary>
        public static Uri AdminUrl(string ingestEndpoint)
        {
            Uri e;
            if (string.IsNullOrWhiteSpace(ingestEndpoint) || !Uri.TryCreate(ingestEndpoint.Trim(), UriKind.Absolute, out e)) return null;
            if (e.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(e.Query) || !string.IsNullOrEmpty(e.Fragment)) return null;
            var path = e.AbsolutePath;
            if (!path.EndsWith("/e", StringComparison.Ordinal)) return null;
            return new UriBuilder(e) { Path = path.Substring(0, path.Length - 1) + "a" }.Uri;
        }

        /// <summary>Sends one event and says whether the ingest took it (HTTP 2xx). Never throws.</summary>
        public async Task<bool> SendAsync(JObject body)
        {
            if (!Enabled || body == null) return false;
            var name = (string)(body["name"] as JValue) ?? "?";
            try
            {
                using (var request = new HttpRequestMessage(HttpMethod.Post, _url))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _key);
                    request.Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json");
                    using (var response = await _http.SendAsync(request).ConfigureAwait(false))
                    {
                        if (response.IsSuccessStatusCode) return true;
                        Log("admin event " + name + ": HTTP " + (int)response.StatusCode);
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                // a timeout comes as TaskCanceledException; an ingest that is down as HttpRequestException
                Log("admin event " + name + ": " + ex.GetType().Name + " " + ex.Message);
                return false;
            }
        }

        /// <summary>Sends the events in order in the background and returns at once (fire and forget).</summary>
        public Task Send(IEnumerable<JObject> bodies)
        {
            if (!Enabled || bodies == null) return Task.FromResult(0);
            var list = new List<JObject>(bodies);
            // Task.Run: no request context is captured, so the page never waits for the ingest
            return Task.Run(async () =>
            {
                foreach (var body in list) await SendAsync(body).ConfigureAwait(false);
            });
        }

        public Task Send(JObject body) { return Send(new[] { body }); }

        private void Log(string message)
        {
            try { _log(message); } catch { }
        }
    }
}
