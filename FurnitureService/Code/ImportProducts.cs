using FurnitureDatabase.Model;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureService
{
    public class ImportProducts
    {
        private FurnitureDatabase.FDatabase db = null;
        public ImportProducts()
        {
            db = new FurnitureDatabase.FDatabase();
        }

        /// <summary>
        /// api
        /// </summary>
        /// <returns></returns>
        public async Task FillAshleyProductsByPage()
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
            {
                FurnitureCommon.EntityList result = null;
                var StateDTO = db.GetState();
                int i = StateDTO.PageLoadProductAPI, sum = i * SSettings.AshleyGetItems;
                DateTime start = DateTime.Now;
                do
                {
                    try
                    {
                        Program.LogIt(Program.LogType.Info, "Try Load page:" + i);
                        DateTime startUrl = DateTime.Now;
                        string resultJson = api.GetProductAllApiJson(i, SSettings.AshleyGetItems);
                        result = JsonConvert.DeserializeObject<FurnitureCommon.EntityList>(resultJson);

                        Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).Seconds);
                        if (result != null && result.entities != null)
                        {


                            foreach (var insert in result.entities)
                            {
                                if (insert.navigableCategories != null)
                                {
                                    foreach (var c in insert.navigableCategories)
                                    {
                                        if (c.Trim().StartsWith("Component SKUs") || c.Trim().StartsWith("Uncategorized"))
                                        {
                                            continue;
                                        }
                                    }
                                }
                                foreach (var sIgnore in SSettings.IgnoreSKUs)
                                {
                                    if (insert.sku.StartsWith(sIgnore))
                                    {
                                        continue;
                                    }
                                }

                                sum += await db.ProductUpdateOrInsertApi(insert.sku, resultJson, i);
                            }

                        }

                        Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.metadata.totalRecords);

                        if (result.entities == null) break;
                        if (result.entities.Count() == 0) break;

                        i++;
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, ex);

                        continue;
                    }

                    if (result.entities.Count() < SSettings.AshleyGetItems) break;

                } while (result.entities.Count() <= SSettings.AshleyGetItems);

                _ = await db.StateLoadPageAPIUpdate(1);

                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes");
            }

            try
            {
                new FurnitureDatabase.FDatabase().UpdateBrandNamesForProductsImported();
                Program.LogIt(Program.LogType.Info, "Update Brands");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "Update Brands " + ex.ToString());
            }

        }

        /// <summary>
        /// api
        /// </summary>
        /// <returns></returns>
        public async Task FillAshleyProductsByItem()
        {

            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                     SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                     SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
            {

                var StateDTO = db.GetState();

                DateTime start = DateTime.Now;
                var skusCats = new List<SkuCategory>(db.GetProductAllSkus(false));
                int i = 1, sum = skusCats.Count();

                for (int j = 0; j < sum;)
                {
                    try
                    {
                        string sku = skusCats[j].Sku;
                        string category = skusCats[j].Category;

                        foreach (var sIgnore in SSettings.IgnoreSKUs)
                        {
                            if (sku.StartsWith(sIgnore))
                            {
                                continue;
                            }
                        }

                        foreach (var sIgnore in SSettings.IgnoreCategories)
                        {
                            if (category.StartsWith(sIgnore))
                            {
                                continue;
                            }
                        }


                        Program.LogIt(Program.LogType.Info, "Try Load sku:" + sku);
                        DateTime startUrl = DateTime.Now;

                        var result = api.GetProductBySkuApi(sku);

                        Program.LogIt(Program.LogType.Info, "Loaded sku:" + sku + " seconds:" + (DateTime.Now - startUrl).Seconds);
                        if (result != null)
                        {
                            var cat = string.Empty;
                            if (result.navigableCategories != null)
                            {
                                cat = result.navigableCategories.LastOrDefault();
                            }

                            await db.ProductFullUpdateApi(result.sku, api.Serialize(result), cat, result.seriesId);

                        }

                        Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of ");



                        i++;
                        j++;
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, ex);

                        continue;
                    }
                }

                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes");

            }


        }

        public async Task FillAshleyDirectUpdateProductsByItem()
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                  SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                  SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
            {

                DateTime start = DateTime.Now;
                var skusCats = new List<SkuCategory>(db.GetProductAllSkusDirect(false));
                int i = 1, sum = skusCats.Count();

                for (int j = 0; j < sum;)
                {
                    try
                    {
                        string sku = skusCats[j].Sku;
                        string category = skusCats[j].Category;

                        foreach (var sIgnore in SSettings.IgnoreSKUs)
                        {
                            if (sku.StartsWith(sIgnore))
                            {
                                Program.LogIt(Program.LogType.Info, "Ignore sku:" + sku);
                                continue;
                            }
                        }

                        foreach (var sIgnore in SSettings.IgnoreCategories)
                        {
                            if (category.StartsWith(sIgnore))
                            {
                                Program.LogIt(Program.LogType.Info, "Ignore category:" + category);
                                continue;
                            }
                        }

                        Program.LogIt(Program.LogType.Info, "Try Load sku:" + sku);
                        DateTime startUrl = DateTime.Now;



                        var result = api.GetProductDetailsDirectWithJson(sku);

                        Program.LogIt(Program.LogType.Info, "Loaded sku:" + sku + " seconds:" + (DateTime.Now - startUrl).Seconds);
                        if (result != null)
                        {
                            var availProd = new FurnitureDatabase.Model.ProductAvailableDTO();
                            availProd.Sku = result.Product.sku;
                            if (result.Product.priceInfo != null)
                            {
                                availProd.Price = result.Product.priceInfo.FirstOrDefault().itemPrice;
                            }

                            if (result.Product.productAvailabilityInfo != null)
                            {
                                var avail = result.Product.productAvailabilityInfo.FirstOrDefault();

                                availProd.Quantity = avail.firstDateQty;
                                availProd.IsOutOfStock = avail.isOutOfStock;
                                availProd.Unavailable = avail.unavailable;
                                availProd.Warehouse = api.Warehouse;
                            }



                            foreach (var sIgnore in SSettings.IgnoreCategories)
                            {
                                if (result.Product.defaultNavigableCategory.StartsWith(sIgnore))
                                {
                                    Program.LogIt(Program.LogType.Info, "Ignore category:" + category);
                                    continue;
                                }
                            }


                            await db.ProductUpdateFullDirect(availProd, result.Json, result.Product.defaultNavigableCategory, result.Product.statusCode, result.Product.seriesID);

                        }

                        Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of ");



                        i++;
                        j++;
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, ex);

                        continue;
                    }
                }

                _ = await db.StateLoadPageDirectUpdate(1);

                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes");

            }

        }

        public async Task FillAshleyDirectUpdateProductsByPage()
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                 SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                 SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
            {
                FurnitureCommon.ProductDirectSearchResult result = null;
                var StateDTO = db.GetState();
                int i = StateDTO.PageLoadProductDirect, sum = i * SSettings.AshleyGetItems;
                DateTime start = DateTime.Now;
                do
                {
                    try
                    {
                        Program.LogIt(Program.LogType.Info, "Try Load page:" + i);
                        DateTime startUrl = DateTime.Now;
                        result = api.GetAllProductDirect(i, SSettings.AshleyGetItems, SSettings.AshleyCustomer, api.Warehouse);
                        Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).Seconds);
                        if (result != null && result.productDetails != null)
                        {
                            for (var j = 0; j < result.productDetails.Length; j++)
                            {
                                var availProd = new FurnitureDatabase.Model.ProductAvailableDTO();

                                var prodT = result.productDetails[j];

                                foreach (var sIgnore in SSettings.IgnoreSKUs)
                                {
                                    if (prodT.sku.StartsWith(sIgnore))
                                    {
                                        continue;
                                    }
                                }

                                availProd.Sku = prodT.sku;

                                if (prodT.priceInfo != null)
                                {
                                    availProd.Price = prodT.priceInfo.FirstOrDefault().itemPrice;
                                }

                                if (prodT.productAvailabilityInfo != null)
                                {
                                    var avail = prodT.productAvailabilityInfo.FirstOrDefault();
                                    availProd.Quantity = avail.firstDateQty;
                                    availProd.IsOutOfStock = avail.isOutOfStock;
                                    availProd.Unavailable = avail.unavailable;
                                    availProd.Warehouse = api.Warehouse;
                                }

                                sum += await db.ProductUpdateOrInsertDirect(availProd, result.Json[j], i);
                            }
                        }

                        Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.totalSearchCount);

                        if (result.productDetails == null) break;

                        i++;
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, ex);

                        continue;
                    }

                    if (result.productDetails.Count() < SSettings.AshleyGetItems) break;

                } while (result.productDetails.Count() <= SSettings.AshleyGetItems);

                _ = await db.StateLoadPageAPIUpdate(1);

                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes");
                //new FurnitureDatabase.FDatabase().UpdateBrandNamesForProductsImported();
            }

        }

        public async Task ClearOutOfStockProducts()
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
            {
                var sku2deleteList = await db.GetProductsImportedSKUOutOfStock();
                var bcapi = new BigCommerceAPI.BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken);
                foreach(var sku in sku2deleteList)
                {
                    var bcProduct = bcapi.ProductGetSku(sku);
                    if (bcProduct != null)
                    {
                        bcapi.ProductDelete(bcProduct.id);
                    }
                }                
            }
        }


    }
}
