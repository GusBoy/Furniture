using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{
     
   public class DomainsInfo
    {
        public string Name { get; set; }
        public string Domain{ get; set; }
        
        public string WebDavPath{ get; set; }

        public string DontLoadProductsFromSubCats{ get; set; }
        public string DontAddCatsToFilter{ get; set; }
        public string Status{ get; set; }
        public string LastUpdated{ get; set; }

    }


}
