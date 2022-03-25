using FurnitureCommon;
using FurnitureDatabase.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureService.Code
{
    public class Stock
    {
        public void SendEmailOutOfStock()
        {
            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
            var prodsDTO = (List<ProductDirect>)db.LoadItemsProductDirect();
            var products = (List<ProductImportedDTO>)db.GetProductAll();

            foreach (var item in prodsDTO)
            {
                var productDirect = prodsDTO.Where(x => x.ComplexSku == item.ComplexSku).First();

                string outOfStockDate = "";
                int outOfStockInt = 0;
                bool isOutOfStock = false;

                if (productDirect != null)
                {
                    if (productDirect.productAvailabilityInfo.Length > 0)
                    {
                        outOfStockDate = productDirect.productAvailabilityInfo[0].firstDate.ToString();
                        outOfStockInt = productDirect.productAvailabilityInfo[0].firstDateQty;
                        isOutOfStock = productDirect.productAvailabilityInfo[0].isOutOfStock;

                        if (!isOutOfStock && Convert.ToDateTime(outOfStockDate) < DateTime.Now)
                        {

                        }
                    }
                }
            }
        }
    }
}
