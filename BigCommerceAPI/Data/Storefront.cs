using System.Collections.Generic;

namespace BigCommerceAPI.Data
{
    /// <summary>GET /v2/store (only the fields the filter app needs).</summary>
    public class StoreInfo
    {
        public string id { get; set; }
        public string name { get; set; }
        public string domain { get; set; }
        public string secure_url { get; set; }
        public string control_panel_base_url { get; set; }
    }

    /// <summary>POST /v3/storefront/api-token request body.</summary>
    public class StorefrontTokenRequest
    {
        public int channel_id { get; set; } = 1;
        /// <summary>Unix time, seconds.</summary>
        public long expires_at { get; set; }
        public List<string> allowed_cors_origins { get; set; } = new List<string>();
    }

    public class StorefrontTokenResponse
    {
        public StorefrontTokenData data { get; set; }
    }

    public class StorefrontTokenData
    {
        public string token { get; set; }
    }
}

namespace BigCommerceAPI
{
    /// <summary>The two BigCommerce calls needed to provision a Storefront token (fakeable in checks).</summary>
    public interface IStorefrontTokenApi
    {
        BigCommerceAPI.Data.StoreInfo StoreGet();
        string StorefrontTokenCreate(BigCommerceAPI.Data.StorefrontTokenRequest request);
    }

    /// <summary>The Script Manager calls the filter app needs (fakeable in checks).</summary>
    public interface IScriptApi
    {
        BigCommerceAPI.Data.Script.Data FindScript(string name);
        BigCommerceAPI.Data.Script.ScriptReturn AddScript(BigCommerceAPI.Data.Script.Script script);
        BigCommerceAPI.Data.Script.ScriptReturn UpdateScript(string uuid, BigCommerceAPI.Data.Script.Script script);
        void DeleteScriptByUuid(string uuid);
    }
}
