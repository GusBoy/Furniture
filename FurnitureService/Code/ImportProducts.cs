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
        public async Task<string> GetPrices(string sku)
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
            {

                return await api.GetPriceBySkuApiJson(sku);

            }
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
                int i = StateDTO.PageLoadProductAPI, sum = (i - 1) * SSettings.AshleyGetItems;
                DateTime start = DateTime.Now;

                do
                {
                    try
                    {
                        Program.LogIt(Program.LogType.Info, "Try Load page:" + i, "apiByPage");
                        DateTime startUrl = DateTime.Now;
                        string resultJson = await api.GetProductAllApiJson(i, SSettings.AshleyGetItems);
                        result = JsonConvert.DeserializeObject<FurnitureCommon.EntityList>(resultJson);

                        Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiByPage");


                        if (result != null && result.entities != null)
                        {

                            startUrl = DateTime.Now;

                            //foreach (var insert in result.entities)
                            //{

                            Parallel.ForEach(result.entities, new ParallelOptions() { MaxDegreeOfParallelism = 5 }, insert =>
                            {


                                if (insert.navigableCategories != null)
                                {
                                    foreach (var c in insert.navigableCategories)
                                    {
                                        // .StartsWith("Component SKUs")|| c.Trim().StartsWith("Uncategorized")
                                        if (SSettings.IgnoreCategories.Contains(c.Trim()))
                                        {
                                            return;
                                        }
                                    }
                                }
                                foreach (var sIgnore in SSettings.IgnoreSKUs)
                                {
                                    if (insert.sku.StartsWith(sIgnore))
                                    {
                                        return;
                                    }
                                }

                                db.ProductUpdateOrInsertApi(insert, api.Serialize(insert), i).Wait();

                            });//ParallelForeach
                               //}//foreach

                            sum += result.entities.Length;

                        }

                        Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.metadata.totalRecords + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiByPage");

                        if (result.entities == null) break;
                        if (result.entities.Count() == 0) break;

                        i++;
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, ex, "apiByPage");

                        continue;
                    }

                    if (result.entities.Count() < SSettings.AshleyGetItems) break;

                } while (result.entities.Count() <= SSettings.AshleyGetItems);

                _ = await db.StateLoadPageAPIUpdate(1);

                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", "apiByPage");
            }



        }

        /// <summary>
        /// api
        /// </summary>
        /// <returns></returns>
        public void FillAshleyProductsByItem()
        {

            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                     SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                     SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
            {

                var stateItem = db.GetState();

                DateTime start = DateTime.Now;
                var skusCats = new List<SkuCategory>(db.GetProductAllSkus());
                int sum = skusCats.Count();
                int i = 1;
                //For(int j = 0; j < sum;)
                Parallel.For(0, sum, new ParallelOptions() { MaxDegreeOfParallelism = 3 }, (j, state) =>
                {

                    try
                    {
                        var skuCat = skusCats[j];

                        lock (stateItem)
                        {
                            if (stateItem.LastApiImportSku != null)
                            {
                                if (skuCat.Sku != stateItem.LastApiImportSku)
                                {
                                    return; //continue;
                                }
                                else
                                {
                                    stateItem.LastApiImportSku = null;
                                }

                            }
                        }



                        foreach (var sIgnore in SSettings.IgnoreSKUs)
                        {
                            if (skuCat.Sku.StartsWith(sIgnore))
                            {
                                return;
                            }
                        }

                        foreach (var sIgnore in SSettings.IgnoreCategories)
                        {
                            if (skuCat.Category.StartsWith(sIgnore))
                            {
                                return;
                            }
                        }


                        Program.LogIt(Program.LogType.Info, "Try Load sku:" + skuCat.Sku, "apiByItem");
                        DateTime startUrl = DateTime.Now;

                        var result = api.GetProductBySkuApi(skuCat.Sku).Result;

                        Program.LogIt(Program.LogType.Info, "Loaded sku:" + skuCat.Sku + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiByItem");
                        startUrl = DateTime.Now;
                        if (result != null)
                        {
                            var cat = string.Empty;
                            if (result.navigableCategories != null)
                            {
                                cat = result.navigableCategories.LastOrDefault();
                            }

                            db.ProductFullUpdateApi(result.sku, api.Serialize(result), cat, result.seriesId).Wait();

                        }

                        Program.LogIt(Program.LogType.Info, "p:" + i + " of " + sum + "  sql secs:" + (DateTime.Now - startUrl).TotalSeconds, "apiByItem");



                        i++;
                        //j++;
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, ex, "apiByItem");

                        return;
                    }
                });//Parallel

                _ = db.StateLastApiImportSkuUpdate(null).Result;

                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", "apiByItem");

            }


        }

        public async Task FillAshleyDirectUpdateProductsByItem()
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                  SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                  SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
            {

                var stateItem = db.GetState();

                DateTime start = DateTime.Now;
                var skusCats = new List<SkuCategory>(db.GetProductAllSkusDirect());
                int i = 1, skusLength = skusCats.Count();

                for (int j = 0; j < skusLength;)
                {
                    try
                    {
                        string sku = skusCats[j].Sku;


                        lock (stateItem)
                        {
                            if (stateItem.LastDirectImportSku != null)
                            {
                                if (sku != stateItem.LastDirectImportSku)
                                {
                                    j++; i++;
                                    continue;
                                }
                                else
                                {
                                    stateItem.LastDirectImportSku = null;
                                }

                            }
                        }



                        string category = skusCats[j].Category;
                        bool bIgnore = false;
                        foreach (var sIgnore in SSettings.IgnoreSKUs)
                        {
                            if (sku.StartsWith(sIgnore))
                            {
                                Program.LogIt(Program.LogType.Info, "Ignore sku:" + sku, "DirByItem");
                                bIgnore = true;
                                break;
                            }
                        }
                        if (bIgnore)
                        {
                            i++;
                            j++;
                            continue;
                        }
                        if (category != null)
                        {
                            foreach (var sIgnore in SSettings.IgnoreCategories)
                            {
                                if (category.StartsWith(sIgnore))
                                {
                                    bIgnore = true;
                                    Program.LogIt(Program.LogType.Info, "Ignore category:" + category, "DirByItem");
                                    break;
                                }
                            }
                            if (bIgnore)
                            {
                                i++;
                                j++;
                                continue;
                            }
                        }

                        Program.LogIt(Program.LogType.Info, "Try Load sku:" + sku, "DirByItem");
                        DateTime startUrl = DateTime.Now;



                        var result = api.GetProductDetailsDirectWithJson(sku);

                        Program.LogIt(Program.LogType.Info, "Loaded sku:" + sku + " seconds:" + (DateTime.Now - startUrl).Seconds, "DirByItem");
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

                            if (category != null)
                            {
                                foreach (var sIgnore in SSettings.IgnoreCategories)
                                {
                                    if (result.Product.defaultNavigableCategory.StartsWith(sIgnore))
                                    {
                                        Program.LogIt(Program.LogType.Info, "Ignore category:" + category, "DirByItem");
                                        bIgnore = true;
                                        break;
                                    }
                                }
                                if (bIgnore)
                                {
                                    i++;
                                    j++;
                                    continue;
                                }
                            }

                            await db.ProductUpdateFullDirect(availProd, result.Json, result.Product.defaultNavigableCategory, result.Product.statusCode, result.Product.seriesID);

                        }

                        Program.LogIt(Program.LogType.Info, "prod:" + i + " of " + skusLength, "DirByItem");

                        i++;
                        j++;
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, ex, "DirByItem");
                        if (ex.Message.Contains("HttpStatus:404"))
                        {
                            i++;
                            j++;

                        }
                        continue;
                    }
                }

                _ = db.StateLastDirectImportSkuUpdate(null);


                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", "DirByItem");

            }

            try
            {
                Program.LogIt(Program.LogType.Info, "Update Brands started", "DirByItem");

                new FurnitureDatabase.FDatabase().UpdateBrandNamesForProductsImported();

                Program.LogIt(Program.LogType.Info, "Update Brands finished", "DirByItem");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "Update Brands " + ex.ToString(), "DirByItem");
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
                int i = StateDTO.PageLoadProductDirect, sum = (i - 1) * SSettings.AshleyGetItems;
                DateTime start = DateTime.Now;
                do
                {
                    try
                    {
                        Program.LogIt(Program.LogType.Info, "Try Load page:" + i, "DirByPage");
                        DateTime startUrl = DateTime.Now;
                        result = api.GetAllProductDirect(i, SSettings.AshleyGetItems, SSettings.AshleyCustomer, api.Warehouse);
                        Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).Seconds, "DirByPage");

                        if (result != null && result.productDetails != null)
                        {
                            for (var j = 0; j < result.productDetails.Length; j++)
                            {
                                var availProd = new FurnitureDatabase.Model.ProductAvailableDTO();

                                var prodT = result.productDetails[j];
                                bool bSkip = false;
                                foreach (var sIgnore in SSettings.IgnoreSKUs)
                                {
                                    if (prodT.sku.StartsWith(sIgnore))
                                    {
                                        bSkip = true;
                                        break;
                                    }
                                }

                                if (bSkip) continue;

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

                                _ = await db.ProductUpdateOrInsertDirect(availProd, result.Json[j], i);
                            }
                        }
                        sum = (i - 1) * SSettings.AshleyGetItems;
                        Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.totalSearchCount, "DirByPage");

                        if (result.productDetails == null) break;

                        i++;
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, ex, "DirByPage");

                        continue;
                    }

                    if (result.productDetails.Count() < SSettings.AshleyGetItems) break;

                } while (result.productDetails.Count() <= SSettings.AshleyGetItems);

                _ = await db.StateLoadPageDirectUpdate(1);

                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", "DirByPage");
                //new FurnitureDatabase.FDatabase().UpdateBrandNamesForProductsImported();
            }

        }

        public async Task AddDirectProductFromAshleyDirect(string sku, string category, string brandName)
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
            {
                var productFromDirect = api.GetProductDetailsDirectWithJson(sku);
                var productJSON = Newtonsoft.Json.Linq.JObject.Parse(productFromDirect.Json);
                int qnty = 0;
                bool isOutOfStock = false, unavailable = false;
                float price = 0;
                string warehouse = "";
                if (productJSON["productAvailabilityInfo"] != null && productJSON["productAvailabilityInfo"].FirstOrDefault() != null)
                {
                    qnty = Int32.Parse(productJSON["productAvailabilityInfo"].FirstOrDefault()["firstDateQty"].ToString());
                    isOutOfStock = Boolean.Parse(productJSON["productAvailabilityInfo"].FirstOrDefault()["isOutOfStock"].ToString());
                    warehouse = productJSON["productAvailabilityInfo"].FirstOrDefault()["warehouse"].ToString();
                    unavailable = Boolean.Parse(productJSON["productAvailabilityInfo"].FirstOrDefault()["unavailable"].ToString());
                }
                if (productJSON["priceInfo"] != null && productJSON["priceInfo"].FirstOrDefault() != null)
                {
                    price = float.Parse(productJSON["priceInfo"].FirstOrDefault()["itemPrice"].ToString());
                }

                //var firstDateQty=productJSON["productAvailabilityInfo"].FirstOrDefault()["firstDateQty"];
                await db.ProductUpdateOrInsertDirect(new ProductAvailableDTO()
                {
                    Sku = sku,
                    IsOutOfStock = isOutOfStock,
                    Quantity = qnty,
                    Price = price,
                    Unavailable = unavailable,
                    Warehouse = warehouse
                }, productFromDirect.Json, 1);
                await db.UpdateProductDirectCategoryBrandSeria(sku, productFromDirect.Json, category, 
                    productJSON["seriesID"].ToString(), brandName, productJSON["statusCode"].ToString());
            }
        }
        public async Task<int>  AddAllMissingInDirectProducts()
        {
            int newProdCount = 0;
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey))
            {
                var prodsNotExisted = db.GetSKUsWhichAreInApiOnly();
                foreach(var sku in prodsNotExisted)
                {
                    var productAPIJSON = Newtonsoft.Json.Linq.JObject.Parse(sku.Data);

                    await this.AddDirectProductFromAshleyDirect(sku.Sku, sku.Category, productAPIJSON["brandName"].ToString());
                    
                    newProdCount++;
                }
            }
            return newProdCount;
        }

    }
}
