using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{

    public interface  IAshleyApiClient
    {
          Task<string> GetPackageBySkuJson(string id);
          Task<ProductAPIWithJson> GetProductBySkuApi(string sku);

          T Deserialize<T>(string json);
        
    }

    
     
}
