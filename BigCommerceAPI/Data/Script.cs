using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BigCommerceAPI.Data.Script
{

    public class ScriptReturnList
    {
        public Data[] data { get; set; }
        public Meta meta { get; set; }
    }   

    public class ScriptReturn
    {
        public Data data { get; set; }
        public Meta meta { get; set; }
    }

    public class Data
    {
        public string name { get; set; }
        public string uuid { get; set; }
        public DateTime date_created { get; set; }
        public DateTime date_modified { get; set; }
        public string description { get; set; }
        public string html { get; set; }
        public string src { get; set; }
        public bool auto_uninstall { get; set; }
        public string load_method { get; set; }
        public string location { get; set; }
        public string visibility { get; set; }
        public string kind { get; set; }
        public string api_client_id { get; set; }
        public string consent_category { get; set; }
        public bool enabled { get; set; }
        public int channel_id { get; set; }
    }

    /// <summary>Pure lookup helpers over a Script Manager listing (no network).</summary>
    public static class ScriptLookup
    {
        /// <summary>
        /// Exact, case-insensitive name match. The older substring match would return
        /// "OrangeFilterConfig" when asked for "OrangeFilter".
        /// </summary>
        public static Data FindByName(IEnumerable<Data> scripts, string name)
        {
            if (scripts == null || string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            return scripts.FirstOrDefault(s => s != null && s.name != null
                && string.Equals(s.name.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }

    public class Script
    {
        public string name { get; set; }
        public string description { get; set; }
        /// <summary>Inline markup for kind "script_tag"; omitted from the request when null.</summary>
        public string html { get; set; }
        public string src { get; set; }
        public bool auto_uninstall { get; set; }
        public string load_method { get; set; }
        public string location { get; set; }
        public string visibility { get; set; }
        public string kind { get; set; }
        public string consent_category { get; set; }
    }

}
