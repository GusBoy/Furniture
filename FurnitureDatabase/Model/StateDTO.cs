using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureDatabase.Model
{
    public class StateDTO : BaseDTO
    {
       public int PageLoadProductAPI { get; set; }
       public int PageLoadProductDirect { get; set; }

        public string LastBigCommerceUploadSku { get; set; }
        public string LastDirectImportSku { get; set; }
        public string LastApiImportSku { get; set; }

        

    }
}
