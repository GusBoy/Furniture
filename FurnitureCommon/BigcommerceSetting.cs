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
