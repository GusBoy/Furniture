using System;
using System.Linq;
using System.Xml.Serialization;

namespace FurnitureCommon
{
    public class BigcommerceSetting
    {
        public Guid SettingsId { get; set; }
        public string Name { get; set; }
        public string Domain { get; set; }
        public string ClientId { get; set; }
        public string StoreId { get; set; }
        public string AccessToken { get; set; }
        public string WebDavUser { get; set; }
        public string WebDavToken { get; set; }
        public string WebDavPath { get; set; }
        public bool DontLoadProductsFromSubCats { get; set; }
        public bool DontAddCatsToFilter { get; set; }
        public string Logins { get; set; }
        public string FilterList { get; set; }
        public string UserId { get; set; }
        public string UserEmail { get; set; }
        public string CurrentStatus { get; set; }
        public DateTime? LastSync { get; set; }

        // Filter data generator (files-only-filters). Changed by an administrator only (a direct database update), never by the merchant form.

        /// <summary>Page addresses (";"-separated, e.g. "/furniture/;/sale/") whose category files the generator does not build for this store.</summary>
        public string SkipCategories { get; set; }

        /// <summary>Also write the files of the old client (Category/*.json, AllProducts/ProductsViewAll.json); on until the store is moved to the new client.</summary>
        public bool LegacyFiles { get; set; } = true;

        /// <summary>JSON report of the last generator run for this store (time, files, products, skipped categories, products without SKU, error).</summary>
        public string LastRunReport { get; set; }


        [XmlIgnore]
        private string[] _logins;
        public bool ContainsLogin(string login)
        {
            if (_logins == null)
            {
                _logins = Logins.Split(',');
            }
            if (_logins != null)
            {
                return _logins.Contains(login);
            }
            return false;
        }
    }
}
