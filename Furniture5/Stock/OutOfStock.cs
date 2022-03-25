using Furniture5.Code;
using Furniture5.Models;
using FurnitureCommon;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Furniture5.Stock
{
    public class OutOfStock
    {
        public InventoryViewModel Today()
        {
            InventoryViewModel inventoryViewModel = new InventoryViewModel();

            var avalableList = CacheSetting.ProductsAvalable();
            var prodsDTO = CacheSetting.GetProducts();
            var mains = CacheSetting.GetAllProductsDirect();

            foreach (var prod in prodsDTO)
            {
                var prodFull = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(prod.FullData);
                var avalableItem = avalableList.Where(x => x.Sku == prod.Sku).First();

                var productDirect = mains.Where(x => x.ComplexSku == prod.ComplexSku).First();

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

                        if (outOfStockDate != "")
                        {

                        }
                    }
                }

                if (outOfStockDate != "" && Convert.ToDateTime(outOfStockDate).Date == DateTime.Now.Date)
                {
                    var dimensions = "";
                    //26.5W x 4.5H x 14.25D

                    if (prodFull.standardWidth != 0)
                    {
                        dimensions += prodFull.standardWidth + "W x ";
                    }
                    if (prodFull.standardHeight != 0)
                    {
                        dimensions += prodFull.standardHeight + "H x ";
                    }
                    if (prodFull.standardDepth != 0)
                    {
                        dimensions += prodFull.standardDepth + "D";
                    }

                    var inventoryModel = new InventoryModel
                    {
                        Name = prodFull.alternateDescription3,
                        //Sku = avalableItem.Sku,
                        Image = prodFull.image,
                        Avalable = avalableItem.Quantity,
                        Price = avalableItem.Price,
                        Dimensions = dimensions,
                        Width = prodFull.standardShippingWidth,
                        Height = prodFull.standardShippingHeight,
                        Depth = prodFull.standardShippingDepth,
                        ComlexSku = prod.ComplexSku,
                        IsOutOfStock = isOutOfStock,
                        FirtsAvalable = outOfStockInt,
                        FirtsAvalableDateTime = outOfStockDate
                    };

                    if (String.IsNullOrEmpty(inventoryModel.Image) && prodFull.imageSet.Length > 0)
                    {
                        inventoryModel.Image = prodFull.imageSet[0];
                    }

                    int changed = (int)new FurnitureDatabase.FDatabase().GetQuantityChanged(avalableItem.Sku).Item2;

                    if (changed == 0) inventoryModel.Changed = "";
                    else inventoryModel.Changed = changed > 0 ? " (+" + changed.ToString() + ")" : " (" + changed.ToString() + ")";

                    inventoryViewModel.ProductInventoryListAll.Add(inventoryModel);
                }
            }

            return inventoryViewModel;
        }
    }
}