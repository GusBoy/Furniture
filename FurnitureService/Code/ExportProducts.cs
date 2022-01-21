using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BigCommerceAPI;
using BigCommerceAPI.Data;

namespace FurnitureService
{
    public class ExportProducts
    {

        private List<Category> categories = null;
        public List<Category> Categories
        {
            get
            {
                if(categories==null)
                {
                   var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken);
                   CategoryResponse catResponse = bcapi.CategoryGetAll();




                }

                return categories;
            }
        }


        public async Task ExportToBigCommerce()
        {

            //var cats = Cate

            

        }

    }
}
