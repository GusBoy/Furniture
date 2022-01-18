using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;


namespace Furniture5.Models
{
    public class ProductDirectListViewModel
    {
        public List<MainProductDirect> EntityList { get; set; }
        public PageViewModel PageViewModel { get; set; }
    }

    public class MainProductDirect
    {
        public MainProductDirect()
        {
            Entities = new List<AshleyApi.ProductDirect>();
        }
      public AshleyApi.ProductDirect Info { get; set; }
      public  List<AshleyApi.ProductDirect> Entities { get; set; }
    }

    //public class EntityList
    //{
    //    public Link[] links { get; set; }
    //    public Metadata metadata { get; set; }
    //    public Entity[] entities { get; set; }

    //    public string JsonData { get; set; }
    //}
     
    
    

     
}
