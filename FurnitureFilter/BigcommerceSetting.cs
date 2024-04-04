using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace FurnitureFilter
{
    public class BigcommerceSetting
    {
        public string Name;
        public string Domain;
        public string ClientId;
        public string StoreId;
        public string AccessToken;
        public string Pause;
        public string WebDavUser;
        public string WebDavToken;
        public string WebDavPath;
        public string DontLoadProductsFromSubCats;
        public string DontAddCatsToFilter;
        public string Logins;
        public string FilterList;
        public string UserId;
        public string UserEmail;
        public string OwnerId;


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
