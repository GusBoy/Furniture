using System;
using System.Linq;
using System.Xml.Serialization;

namespace FurnitureCommon
{
    public class BigcommerceSetting
    {
        public Guid SettingsId;
        public string Name;
        public string Domain;
        public string ClientId;
        public string StoreId;
        public string AccessToken;
        public string WebDavUser;
        public string WebDavToken;
        public string WebDavPath;
        public string DontLoadProductsFromSubCats;
        public string DontAddCatsToFilter;
        public string Logins;
        public string FilterList;
        public string UserId;
        public string UserEmail;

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
