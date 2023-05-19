using FurnitureCommon;
using FurnitureDatabase.Model;
 
using Newtonsoft.Json;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureService
{

    public class ImportProducts
    {
        public class ExtPriceProductAPIValueComparer : ObjectsComparer.AbstractValueComparer<ExtPriceProductAPI>
        {
            public override bool Compare(ExtPriceProductAPI obj1, ExtPriceProductAPI obj2, ObjectsComparer.ComparisonSettings settings)
            {
                return ImportProducts.comparerExtPriceProductAPI.Compare(obj1, obj2); //Implement comparison logic here
            }

        }

        private FurnitureDatabase.FDatabase db = null;
        private ObjectsComparer.Comparer<ProductAPI> comparerProductAPI = null;
        public static ObjectsComparer.Comparer<ExtPriceProductAPI> comparerExtPriceProductAPI = new ObjectsComparer.Comparer<ExtPriceProductAPI>();
        private ObjectsComparer.Comparer<PackageApiPaged> comparerPackageApiPaged = null;
        private ObjectsComparer.Comparer<FurnitureCommon.Productdetail> comparerProductDirectDetail = null;


        public ImportProducts()
        {
            db = new FurnitureDatabase.FDatabase();

            comparerProductAPI = new ObjectsComparer.Comparer<ProductAPI>();
            comparerPackageApiPaged = new ObjectsComparer.Comparer<PackageApiPaged>();

            comparerProductAPI.AddComparerOverride<ExtPriceProductAPI>(new ExtPriceProductAPIValueComparer());
            comparerPackageApiPaged.AddComparerOverride<ExtPriceProductAPI>(new ExtPriceProductAPIValueComparer());


            comparerProductDirectDetail = new ObjectsComparer.Comparer<FurnitureCommon.Productdetail>();


        }



        public void AutoMapCustomCategory(string filterCategory = null, string filterSku = null)
        {
            try
            {
                Program.LogIt(Program.LogType.Info, "BeginAutoMap", "automap");
                var db1 = new FurnitureDatabase.FDatabase();

                List<ProductDirect> listSaved = db1.LoadItemsProductDirect();
                var mapCats = db1.GetListMapCategoryDTO();

                if (!String.IsNullOrEmpty(filterCategory))
                {
                    listSaved = listSaved.FindAll(c => c.defaultNavigableCategory == filterCategory);
                }
                if (!String.IsNullOrEmpty(filterSku))
                {
                    listSaved = listSaved.FindAll(c => c.sku == filterSku);
                }

                foreach (var prod in listSaved)
                {
                    if (String.IsNullOrEmpty(prod.CategoryWondersign))
                    {
                        if (!string.IsNullOrEmpty(prod.ProductName))
                        {

                            var mapProdCategories = mapCats.FirstOrDefault(c => c.AshleyCategory == prod.defaultNavigableCategory);
                            if (mapProdCategories != null)
                            {
                                db1.ProductMapCategoryToSize(prod, mapCats);
                            }
                            else
                            {
                                string catNew = prod.defaultNavigableCategory.Replace(" - ", "-");
                                Program.LogIt(Program.LogType.Error, "Not found category " + prod.defaultNavigableCategory, "automapNew");
                                _ = db1.MapCategoryInsert(prod.defaultNavigableCategory, catNew, "");
                                mapCats.Add(new MapCategoryDTO() { AshleyCategory = prod.defaultNavigableCategory, GregCategory = catNew });

                            }
                        }

                        if (string.IsNullOrEmpty(prod.CategoryWondersign))
                        {
                            Program.LogIt(Program.LogType.Info, prod.sku + " not found category", "automap");
                        }
                        else
                        {
                            Program.LogIt(Program.LogType.Info, prod.sku + " " + prod.CategoryWondersign, "automap");
                        }

                    }
                }

                Program.LogIt(Program.LogType.Info, "EndAutoMap", "automap");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), "automap");
            }
        }

        public void AutoMapCustomCategoryCustomer(string filterCategory = null, string filterSku = null)
        {
            try
            {
                Program.LogIt(Program.LogType.Info, "BeginAutoMap", "automap");
                var db1 = new FurnitureDatabase.FDatabase();

                List<ProductDirect> listSaved = db1.LoadItemsProductDirectCustomer(SSettings.AshleyCustomer);
                var mapCats = db1.GetListMapCategoryDTOCustomer(SSettings.AshleyCustomer);

                if (!String.IsNullOrEmpty(filterCategory))
                {
                    listSaved = listSaved.FindAll(c => c.defaultNavigableCategory == filterCategory);
                }
                if (!String.IsNullOrEmpty(filterSku))
                {
                    listSaved = listSaved.FindAll(c => c.sku == filterSku);
                }


                foreach (var prod in listSaved)
                {
                    if (SSettings.IgnoreCategoriesExport.FirstOrDefault(cat => prod.defaultNavigableCategory.StartsWith(cat)) != null)
                    {
                        continue;
                    }

                    if (String.IsNullOrEmpty(prod.CategoryWondersign))
                    {
                        if (!string.IsNullOrEmpty(prod.ProductName))
                        {

                            var mapProdCategories = mapCats.FirstOrDefault(c => c.AshleyCategory == prod.defaultNavigableCategory);
                            if (mapProdCategories != null)
                            {
                                db1.ProductMapCategoryToSize(prod, mapCats, SSettings.AshleyCustomer);
                            }
                            else
                            {
                                string catNew = prod.defaultNavigableCategory.Replace(" - ", "-");
                                Program.LogIt(Program.LogType.Error, "Not found category " + prod.defaultNavigableCategory, "automapNew");
                                _ = db1.MapCategoryInsertCustomer(prod.defaultNavigableCategory, catNew, "", SSettings.AshleyCustomer);
                                mapCats.Add(new MapCategoryDTO() { AshleyCategory = prod.defaultNavigableCategory, GregCategory = catNew });

                            }
                        }

                        if (string.IsNullOrEmpty(prod.CategoryWondersign))
                        {
                            Program.LogIt(Program.LogType.Info, prod.sku + " not found category", "automap");
                        }
                        else
                        {
                            Program.LogIt(Program.LogType.Info, prod.sku + " " + prod.CategoryWondersign, "automap");
                        }

                    }
                }

                Program.LogIt(Program.LogType.Info, "EndAutoMap", "automap");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), "automap");
            }
        }

        public async Task<ReturnExtPriceProductAPI> GetPrices(string skus)
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {

                return await api.GetPriceBySkuApiJson(skus);

            }
        }

        public void FillDirectItemFullDataByApisSku()
        {
            try
            {
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                         SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                         SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
                {

                    var stateItem = db.GetState(SSettings.AshleyCustomer);

                    DateTime start = DateTime.Now;

                    var skusCats = new List<SkuCategoryBrand>(db.GetProductAllSkusLastUpdated());

                    skusCats = skusCats.Where(c => c.Sku.StartsWith("PKG")).ToList();
                    //skusCats = skusCats.Where(c => c.Sku.StartsWith("PKG014806")).ToList();
                    // skusCats = skusCats.FindAll(x=>x.ComplexSku=="T758-3");

                    var apiproducts = db.GetProductAllApi(includePKG: true);

                    //apiproducts = apiproducts.Where(c => c.Sku.StartsWith("PKG")).ToList();

                    int skusCount = skusCats.Count();
                    int i = 1;
                    //For(int j = 0; j < sum;)
                    int threadingCount = SSettings.ExportBigCommerceThreadCount;
                    Parallel.For(0, skusCount, new ParallelOptions() { MaxDegreeOfParallelism = threadingCount }, (j, state) =>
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
                                        i++;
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

                            Program.LogIt(Program.LogType.Info, "Try Load sku:" + skuCat.Sku, "apiByItem2Direct");
                            DateTime startUrl = DateTime.Now;

                            ProductDirectWithJson result = api.GetProductDetailsDirectWithJson(skuCat.Sku);

                            ProductAPI productAPI = null;
                            var prodAPIDTO = apiproducts.FirstOrDefault(s => s.Sku == skuCat.Sku);

                            if (prodAPIDTO != null)
                            {
                                productAPI = AshleyApi.AshleyApiClient.Deserialize<ProductAPI>(prodAPIDTO.Data);
                            }


                            Program.LogIt(Program.LogType.Info, "Loaded sku:" + skuCat.Sku + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiByItem2Direct");
                            startUrl = DateTime.Now;
                            if (result != null)
                            {

                                var availProd = new ProductAvailableDTO();
                                if (productAPI != null)
                                {
                                    ProductDirect productDirect = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(result.Json);

                                    productDirect.AllPrice = productAPI.AllPrice;

                                    string statusCode1 = (productAPI.status != null) ? productAPI.status.Substring(0, 1) : null;
                                    if (!string.IsNullOrEmpty(statusCode1))
                                    {
                                        productDirect.statusCode = statusCode1;
                                        result.Product.statusCode = statusCode1;
                                    }


                                    result.Json = api.Serialize(productDirect);
                                }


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
                                bool bIgnore = false;
                                if (result.Product.defaultNavigableCategory != null)
                                {
                                    foreach (var sIgnore in SSettings.IgnoreCategories)
                                    {
                                        if (result.Product.defaultNavigableCategory.StartsWith(sIgnore))
                                        {
                                            Program.LogIt(Program.LogType.Info, "Ignore category:" + result.Product.defaultNavigableCategory, "apiByItem2Direct");
                                            bIgnore = true;
                                            break;
                                        }
                                    }
                                    if (bIgnore)
                                    {
                                        i++;

                                        return;
                                    }
                                }
                                string statusCode = (result.Product.statusCode != null) ? (result.Product.statusCode) : (result.Product.statusDescription?.Substring(0, 1));


                                db.ProductUpdateOrInsertDirectFull(availProd, result.Json,
                                    result.Product.defaultNavigableCategory,
                                 statusCode, result.Product.seriesID,
                                 skuCat.BrandName, skuCat.ComplexSku,
                                 result.Product.alternateDescription3).Wait();

                            }

                            Program.LogIt(Program.LogType.Info, "p:" + i + " of " + skusCount + "  sql secs:" + (DateTime.Now - startUrl).TotalSeconds, "apiByItem2Direct");



                            i++;
                            //j++;
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, ex, "apiByItem2Direct");

                            return;
                        }
                    });//Parallel

                    _ = db.StateLastApiImportSkuUpdate(null, SSettings.AshleyCustomer).Result;

                    Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", "apiByItem2Direct");

                }

                FillComplexSku();

                try
                {
                    Program.LogIt(Program.LogType.Info, "Try automap categories");

                    db.AutomapCategoriesToWondersignCategories();//.Wait();



                    Program.LogIt(Program.LogType.Info, "End automap categories");
                }
                catch (Exception ex)
                {
                    Program.LogIt(Program.LogType.Error, ex, "apiByItem2Direct");
                }


            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex, "apiByItem2Direct");
            }
        }

        public void FillComplexSku()
        {
            try
            {
                Program.LogIt(Program.LogType.Info, "Try rename complex skus and name", "apiByItem2Direct");


                var products = db.GetProductFullAll();
                var api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse);

                Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = 1 }, insert =>
                {
                    try
                    {

                        var complex = db.GetComplexSkuAndNameByProductData(products, insert);


                        string dimensions = "";
                        if (complex.Products.Count > 0)
                        {
                            if ((insert.standardDepth + insert.standardWidth + insert.standardHeight) != 0.0)
                            {
                                dimensions = "<br/><b>" + insert.ProductName + "</b><br/>" + insert.standardWidth + "W x " + insert.standardDepth + "D x " + insert.standardHeight + "H " + insert.standardShippingWeight.ToString("0.0") + " lbs";
                            }
                            foreach (var comProd in complex.Products)
                            {
                                if ((comProd.standardDepth + comProd.standardWidth + comProd.standardHeight) != 0.0)
                                {
                                    dimensions += "<br/><b>" + comProd.ProductName + "</b><br/>";
                                    dimensions += comProd.standardWidth + "W x " + comProd.standardDepth + "D x " + comProd.standardHeight + "H " + comProd.standardShippingWeight.ToString("0.0") + " lbs";
                                }
                            }
                        }
                        else
                        {
                            if ((insert.standardDepth + insert.standardWidth + insert.standardHeight) != 0.0)
                            {
                                dimensions += "<br/><b>" + insert.ProductName + "</b><br/>";
                                dimensions = insert.standardWidth + "W x " + insert.standardDepth + "D x " + insert.standardHeight + "H " + insert.standardShippingWeight.ToString("0.0") + " lbs";
                            }
                        }


                        db.ProductDirectUpdateComplexSkuName(insert.sku, complex.ComplexSKU, complex.ProductName, dimensions);

                        Program.LogIt(Program.LogType.Info, insert.sku + " to " + complex.ComplexSKU, "apiByItem2Direct");
                    }
                    catch (Exception exx)
                    {
                        Program.LogIt(Program.LogType.Error, exx.ToString(), "apiByItem2Direct");
                    }
                });


                Program.LogIt(Program.LogType.Info, "End rename complex skus and name", "apiByItem2Direct");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), "apiByItem2Direct");
            }
        }

        public void FillComplexSkuProductsCustomer()
        {
            var log = "FillComplexSkuProductsCustomer";
            try
            {
                Program.LogIt(Program.LogType.Info, "Try rename complex skus and name", log);

                var productsDTOs = db.GetProductAllCustomer(includePKG: true);

                List<ProductDirect> products = new List<ProductDirect>();

                foreach (var p in productsDTOs)
                {
                    if (p.FullData != null)
                    {
                        var prod = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(p.FullData);
                        prod.ProductName = p.ProductName;
                        prod.ProductNameCustom = p.ProductNameCustom;

                        products.Add(prod);
                    }
                }

                var api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse);

                //var productsSelected = products.Where(c => c.sku=="PKG010765").ToList();

                Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = 1 }, insert =>
                {
                    try
                    {
                        var complex = db.GetComplexSkuAndNameByProductDataPackage(products, insert);

                        string dimensions = "";
                        if (complex.Products.Count > 0)
                        {
                            foreach (var comProd in complex.Products)
                            {
                                if ((comProd.standardDepth + comProd.standardWidth + comProd.standardHeight) != 0.0)
                                {
                                    // dimensions += "<br/><b>" + comProd.ProductName + "</b><br/>"
                                    dimensions = comProd.standardWidth + "W x " + comProd.standardDepth + "D x " + comProd.standardHeight + "H " + comProd.standardShippingWeight.ToString("0.0") + " lbs";
                                }
                            }
                        }
                        else
                        {
                            if ((insert.standardDepth + insert.standardWidth + insert.standardHeight) != 0.0)
                            {
                                //dimensions += "<br/><b>" + insert.ProductName + "</b><br/>"
                                dimensions = insert.standardWidth + "W x " + insert.standardDepth + "D x " + insert.standardHeight + "H " + insert.standardShippingWeight.ToString("0.0") + " lbs";
                            }
                        }

                        if (!string.IsNullOrEmpty(complex.Error))
                        {
                            db.ProductUpdateComplexSkuCustomer(insert.sku, null, SSettings.AshleyCustomer, null);
                            Program.LogIt(Program.LogType.Info, insert.sku + " to null ", log);
                        }

                        if (insert.sku != complex.ComplexSKU || insert.ComplexSku == null)
                        {
                            db.ProductUpdateComplexSkuCustomer(insert.sku, complex.ComplexSKU, SSettings.AshleyCustomer, dimensions);
                            Program.LogIt(Program.LogType.Info, insert.sku + " to " + complex.ComplexSKU, log);
                        }
                        else
                        {

                            Program.LogIt(Program.LogType.Info, insert.sku + " Ignore ", log);
                        }

                    }
                    catch (Exception exx)
                    {
                        Program.LogIt(Program.LogType.Error, exx.ToString(), log);
                    }
                });


                Program.LogIt(Program.LogType.Info, "End rename complex skus and name", log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), log);
            }
        }

        public void FillComplexSkuAPIProducts()
        {
            try
            {
                Program.LogIt(Program.LogType.Info, "Try rename complex skus and name", "FillComplexSkuAPIProducts");

                var productsDTOs = db.GetProductAllApi(includePKG: false);

                List<ProductAPI> products = new List<ProductAPI>();

                foreach (var p in productsDTOs)
                {
                    products.Add(AshleyApi.AshleyApiClient.Deserialize<ProductAPI>(p.Data));
                }

                var api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse);

                Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = 1 }, insert =>
                {
                    try
                    {

                        var complex = db.GetComplexSkuAndNameByProductData(products, insert, api);
                        //var complex = db.GetComplexSkuAndNameByPackageData(products, insert.sku, insert.friendlyDescription , insert.pa)

                        if (insert.sku != complex.ComplexSKU)
                        {
                            db.ProductAPIUpdateComplexSku(insert.sku, complex.ComplexSKU);
                            Program.LogIt(Program.LogType.Info, insert.sku + " to " + complex.ComplexSKU, "FillComplexSkuAPIProducts");
                        }
                        else
                        {
                            Program.LogIt(Program.LogType.Info, insert.sku + " Ignore ", "FillComplexSkuAPIProducts");
                        }

                    }
                    catch (Exception exx)
                    {
                        Program.LogIt(Program.LogType.Error, exx.ToString(), "FillComplexSkuAPIProducts");
                    }
                });


                Program.LogIt(Program.LogType.Info, "End rename complex skus and name", "FillComplexSkuAPIProducts");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), "FillComplexSkuAPIProducts");
            }
        }

        //public void FillComplexSkuAPIPackageProducts()
        //{ var log = "FillComplexSkuAPIPackageProducts";
        //    try
        //    {

        //        Program.LogIt(Program.LogType.Info, "Try rename complex skus and name", log);

        //        var productsDTOs = db.GetProductAllApi();

        //        List<ProductAPI> products = new List<ProductAPI>();
        //        foreach (var p in productsDTOs)
        //        {
        //            products.Add(AshleyApi.AshleyApiClient.Deserialize<ProductAPI>(p.Data));
        //        }
        //         var packages = new List<PackageApi>();
        //        var packsDTO = db.GetPackageAllApi();
        //        foreach (var p in packsDTO)
        //        {
        //           var package=  AshleyApi.AshleyApiClient.Deserialize<PackageApi>(p.Data);
        //           packages.Add(package);
        //        }

        //        var api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
        //        SSettings.AshleyClientId, SSettings.AshleyUserPassword,
        //        SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse);

        //        Parallel.ForEach(packages, new ParallelOptions() { MaxDegreeOfParallelism = 1 }, insert =>
        //        {
        //            try
        //            {

        //                var complex = db.GetComplexSkuAndNameByPackageData(products, insert.sku,insert.alternateDescription3,insert.packageItemQuantityList);

        //                db.ProductAPIUpdateComplexSku(insert.sku, complex.ComplexSKU);

        //                Program.LogIt(Program.LogType.Info, insert.sku + " to " + complex.ComplexSKU, log);
        //            }
        //            catch (Exception exx)
        //            {
        //                Program.LogIt(Program.LogType.Error, exx.ToString(), log);
        //            }
        //        });


        //        Program.LogIt(Program.LogType.Info, "End rename complex skus and name", log);
        //    }
        //    catch (Exception ex)
        //    {
        //        Program.LogIt(Program.LogType.Error, ex.ToString(), log);
        //    }
        //}

        public async Task AuditDBviaAPI()
        {
            try
            {
                DateTime start = DateTime.Now;
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
                {

                    //var packagesApi = db.GetPackageAllApi("'Current','New'");
                    var packagesApi = db.GetPackageAllApi("'Discontinued'");

                    int length = packagesApi.Count();
                    int cnt = 0;

                    //packagesApi = packagesApi.Where(cc => cc.Sku == "PKG014251").ToArray();

                    foreach (var prodPKG in packagesApi)
                    {
                        try
                        {
                            cnt++;

                            var prodFull = AshleyApi.AshleyApiClient.Deserialize<FurnitureCommon.PackageApiFull>(prodPKG.Data);
                            var itemsSku = prodFull.GetAllSku(prodFull.packageItemQuantityList, new List<string>());

                            var price = api.GetPriceBySkuApiJson(String.Join(",", itemsSku)).Result;

                            // var price = api.GetPackagePriceBySkuJson(prodPKG.Sku).Result;

                            string noExistPKGsku = "";
                            foreach (var sku in itemsSku)
                            {
                                if (price.entities.FirstOrDefault(c => c.sku == sku) == null)
                                {
                                    noExistPKGsku += "," + sku;
                                }
                            }

                            if (noExistPKGsku != string.Empty)
                            {
                                Program.LogIt(Program.LogType.Info, prodPKG.Sku + " i:" + noExistPKGsku + " " + cnt + " of " + length, "AuditPKG-No-ExistInAPI");
                                db.ProductSetStatus(prodPKG.Sku, "Discontinued");
                            }
                            else
                            {
                                Program.LogIt(Program.LogType.Info, prodPKG.Sku + " " + cnt + " of " + length, "AuditPKGExistInAPI");
                                if (prodPKG.Status == "Discontinued")
                                {

                                    var sProduct = await api.GetPackageBySkuJson(prodPKG.Sku);

                                    PackageApiFull packageApiFull = AshleyApi.AshleyApiClient.Deserialize<PackageApiFull>(sProduct);

                                    if (packageApiFull != null)
                                    {
                                        if (packageApiFull.status != "Discontinued")
                                        {
                                            db.ProductSetStatus(prodPKG.Sku, packageApiFull.status);
                                        }
                                    }
                                }
                            }






                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, prodPKG.Sku + " " + cnt + " of " + length, "AuditPKG-No-ExistInAPI");

                            Program.LogIt(Program.LogType.Error, prodPKG.Sku + "\r\n" + ex, "AuditDBviaAPI-pkg-Error");
                        }

                    }




                    var prodsapi = db.GetProductAllApiReal();
                    length = prodsapi.Count();
                    cnt = 0;
                    foreach (var prod in prodsapi)
                    //Parallel.ForEach(prodsapi, new ParallelOptions() { MaxDegreeOfParallelism = SSettings.ExportBigCommerceThreadCount },  prod =>
                    {
                        cnt++;
                        try
                        {

                            var Prod = AshleyApi.AshleyApiClient.Deserialize<ProductAPI>(prod.Data);

                            ReturnExtPriceProductAPI price = null;

                            string sku = "";
                            if (Prod.kitIncludes.Length > 0)
                            {
                                sku = String.Join(",", Prod.kitIncludes.Select(c => c.sku).ToArray());
                            }
                            else
                            {
                                sku = prod.Sku;
                            }

                            price = api.GetPriceBySkuApiJson(sku).Result;

                            System.Threading.Thread.Sleep(300);
                            string noExist = "";
                            if (Prod.kitIncludes.Length == 0)
                            {
                                if (price.entities.FirstOrDefault(c => c.sku == Prod.sku) == null)
                                {
                                    noExist = prod.Sku;
                                }
                            }
                            else
                            {
                                foreach (var kit in Prod.kitIncludes)
                                {
                                    if (price.entities.FirstOrDefault(c => c.sku == kit.sku) == null)
                                    {
                                        noExist += "," + kit.sku;
                                    }
                                }
                            }

                            if (noExist != string.Empty)
                            {
                                Program.LogIt(Program.LogType.Info, prod.Sku + " i:" + noExist + " " + cnt + " of " + length, "AuditProduct-No-ExistInAPI");
                                db.ProductSetStatus(prod.Sku, "Discontinued");
                            }
                            else
                            {
                                Program.LogIt(Program.LogType.Info, prod.Sku + " " + cnt + " of " + length, "AuditProductExistInAPI");

                            }


                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Info, prod.Sku + " " + cnt + " of " + length, "AuditPKG-No-ExistInAPI");

                            Program.LogIt(Program.LogType.Error, prod.Sku + "\r\n" + ex, "AuditDBviaAPI-prod-Error");
                        }
                    }//);



                    Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", "AuditDBviaAPI");


                }
            }
            catch (Exception exx)
            {
                Program.LogIt(Program.LogType.Error, exx, "AuditDBviaAPI-Error");

            }

        }
        //public async Task FillAshleyPackageApiByPageV2(bool saveonlypageinfo)
        //{
        //    try
        //    {
        //        using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
        //            SSettings.AshleyClientId, SSettings.AshleyUserPassword,
        //            SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress))
        //        {
        //            DateTime? lastImport = db.GetLastPkgProductImportedDesc();

        //            List<ProductAPI> skusCatalog = new List<ProductAPI>();

        //            var prodsapi = db.GetProductAllApiReal();
        //            foreach (var p in prodsapi)
        //            {
        //                skusCatalog.Add(AshleyApi.AshleyApiClient.Deserialize<ProductAPI>(p.Data));
        //            }
        //            prodsapi = null;

        //            FurnitureCommon.PackageList result = null;

        //            int i = 1, sum = (i - 1) * SSettings.AshleyGetItems;
        //            DateTime start = DateTime.Now;



        //             db.ProductAPISetLastUpdatedFull(null,isPackage:true);

        //            do
        //            {
        //                try
        //                {
        //                    Program.LogIt(Program.LogType.Info, "Try Load Pkg page:" + i+" lastImport:"+lastImport, "apiPackByPage");
        //                    DateTime startUrl = DateTime.Now;
        //                    result = await api.GetPackagesAsync(i, SSettings.AshleyGetItems, null);


        //                    Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiPackByPage");


        //                    if (result != null && result.entities != null)
        //                    {

        //                        startUrl = DateTime.Now;

        //                        //foreach (var insert in result.entities)
        //                        //{

        //                        Parallel.ForEach(result.entities, new ParallelOptions() { MaxDegreeOfParallelism = SSettings.ExportBigCommerceThreadCount }, insert =>
        //                        {

        //                            try
        //                            {
        //                                if (insert.navigableCategories != null)
        //                                {
        //                                    foreach (var c in insert.navigableCategories)
        //                                    {
        //                                        if (SSettings.IgnoreCategories.Contains(c.Trim()))
        //                                        {
        //                                            return;
        //                                        }
        //                                    }
        //                                }
        //                                foreach (var sIgnore in SSettings.IgnoreSKUs)
        //                                {
        //                                    if (insert.id.StartsWith(sIgnore))
        //                                    {
        //                                        return;
        //                                    }
        //                                }

        //                                if (!insert.status.StartsWith("D"))
        //                                {

        //                                    ExtPriceProductAPI jsonPrice = api.GetPackagePriceBySkuJson(insert.id).Result;

        //                                    Program.LogIt(Program.LogType.Info, "s:" + insert.id + " " + insert.status, "apiPackByPage");

        //                                    var packFullInfo = "";
        //                                    ProductDirect ProductToSave = null;
        //                                    if (!saveonlypageinfo)
        //                                    {
        //                                        packFullInfo = api.GetPackageBySkuJson(insert.id).Result;

        //                                        ProductToSave= AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(packFullInfo);
        //                                        ProductToSave.AllPrice = jsonPrice;

        //                                        packFullInfo = api.Serialize(ProductToSave);


        //                                    }

        //                                    //var exist = AshleyApi.AshleyApiClient.Deserialize<FurnitureCommon.Pricepkg>(jsonPrice);
        //                                    insert.AllPrice = jsonPrice;
        //                                    string shortData = api.Serialize(insert);


        //                                    string brandName = null;
        //                                    var includedSku = insert.packageItemQuantityList?.FirstOrDefault();
        //                                    if (includedSku != null)
        //                                    {
        //                                        var skuOb = skusCatalog.FirstOrDefault(s => s.sku == includedSku.sku);
        //                                        if (skuOb != null)
        //                                        {
        //                                            brandName = skuOb.brandName;
        //                                        }
        //                                    } 

        //                                    db.PackageUpdateOrInsertApi(insert, shortData, packFullInfo, brandName, ""/*skuAndName.ComplexSKU*/, insert.packageName).Wait();


        //                                }
        //                                else
        //                                {
        //                                    Program.LogIt(Program.LogType.Info, "s:" + insert.id + " " + insert.status, "apiPackByPage");
        //                                    db.PackageUpdateOrInsertApi(insert, api.Serialize(insert), "", null, null, insert.packageName).Wait();
        //                                }

        //                            }
        //                            catch (Exception ex)
        //                            {
        //                                Program.LogIt(Program.LogType.Error, "id:" + insert.id + "\r\n" + ex.ToString(), "apiPackByPage");
        //                            }

        //                        });//ParallelForeach
        //                           //}//foreach

        //                        sum += result.entities.Length;

        //                    }

        //                    Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.metadata.totalRecords + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiPackByPage");

        //                    if (result.entities == null) break;
        //                    if (result.entities.Count() == 0) break;

        //                    i++;
        //                }
        //                catch (Exception ex)
        //                {
        //                    Program.LogIt(Program.LogType.Error, ex, "apiPackByPage");
        //                }

        //                if (result.entities.Count() < SSettings.AshleyGetItems) break;

        //            } while (result.entities.Count() <= SSettings.AshleyGetItems);


        //             db.ProductAPISetStatusDiscontinued(null,isPackage:true);



        //            Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", "apiPackByPage");


        //        }
        //    }catch(Exception exx)
        //    {
        //         Program.LogIt(Program.LogType.Error, exx, "apiPackByPage");

        //    }
        //}

        public async Task FillAshleyPackageApiByPage(bool saveonlypageinfo)
        {
            try
            {
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
                {
                    DateTime? lastImport = db.GetLastPkgProductImportedDesc();

                    List<ProductAPI> skusCatalog = new List<ProductAPI>();

                    var prodsapi = db.GetProductAllApiReal();
                    foreach (var p in prodsapi)
                    {
                        skusCatalog.Add(AshleyApi.AshleyApiClient.Deserialize<ProductAPI>(p.Data));
                    }
                    prodsapi = null;

                    List<PackageApiPaged> packageAPIfromDB = new List<PackageApiPaged>();

                    var productApisDTOs = db.GetPackageAllApi();
                    Program.LogIt(Program.LogType.Info, "Loaded  db.GetPackageAllApi() Count=" + productApisDTOs.Count(), "apiPackByPage");
                    foreach (var p in productApisDTOs)
                    {
                        try
                        {
                            var prod = AshleyApi.AshleyApiClient.Deserialize<PackageApiPaged>(p.Data);

                            packageAPIfromDB.Add(prod);
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, "Deserialize error sku=" + p.Sku + "\r\n" + ex.ToString(), "apiPackByPage");
                        }
                    }


                    FurnitureCommon.PackageList result = null;
                    int i = 1, sum = (i - 1) * SSettings.AshleyGetItems;
                    DateTime start = DateTime.Now;


                    int errorWebCount = 0;
                    do
                    {
                    NetworkError:
                        try
                        {


                            Program.LogIt(Program.LogType.Info, "Try Load Pkg page:" + i + " lastImport:" + lastImport, "apiPackByPage");
                            DateTime startUrl = DateTime.Now;
                            result = await api.GetPackagesAsync(i, SSettings.AshleyGetItems, lastImport);
                            errorWebCount = 0;

                            Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiPackByPage");


                            if (result != null && result.entities != null)
                            {

                                startUrl = DateTime.Now;

                                //foreach (var insert in result.entities)
                                //{
                                int threadcount = SSettings.ExportBigCommerceThreadCount;
                                Parallel.ForEach(result.entities, new ParallelOptions() { MaxDegreeOfParallelism = threadcount }, insert =>
                                {

                                    try
                                    {
                                        if (insert.navigableCategories != null)
                                        {
                                            foreach (var c in insert.navigableCategories)
                                            {
                                                if (SSettings.IgnoreCategories.Contains(c.Trim()))
                                                {
                                                    return;
                                                }
                                            }
                                        }
                                        foreach (var sIgnore in SSettings.IgnoreSKUs)
                                        {
                                            if (insert.id.StartsWith(sIgnore))
                                            {
                                                return;
                                            }
                                        }

                                        var existDBProduct = packageAPIfromDB.FirstOrDefault(p => p.id == insert.id);


                                        if (!insert.status.StartsWith("D"))
                                        {

                                            ExtPriceProductAPI jsonPrice = api.GetPackagePriceBySkuJson(insert.id).Result;


                                            Program.LogIt(Program.LogType.Info, "s:" + insert.id + " " + insert.status, "apiPackByPage");

                                            var packFullInfo = "";
                                            ProductDirect ProductToSave = null;
                                            if (!saveonlypageinfo)
                                            {
                                                packFullInfo = api.GetPackageBySkuJson(insert.id).Result;

                                                ProductToSave = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(packFullInfo);
                                                ProductToSave.AllPrice = jsonPrice;
                                                //int indexT = packFullInfo.LastIndexOf('}');
                                                //packFullInfo = packFullInfo.Insert(indexT, ",\"PricePKG\":" + jsonPrice);

                                                packFullInfo = api.Serialize(ProductToSave);


                                            }



                                            //var exist = AshleyApi.AshleyApiClient.Deserialize<FurnitureCommon.Pricepkg>(jsonPrice);
                                            insert.AllPrice = jsonPrice;
                                            string shortData = api.Serialize(insert);




                                            string brandName = null;
                                            var includedSku = insert.packageItemQuantityList?.FirstOrDefault();
                                            if (includedSku != null)
                                            {
                                                var skuOb = skusCatalog.FirstOrDefault(s => s.sku == includedSku.sku);
                                                if (skuOb != null)
                                                {
                                                    brandName = skuOb.brandName;
                                                }
                                            }

                                            if (!ComparePackageApiPaged(insert, existDBProduct))
                                            {
                                                db.PackageUpdateOrInsertApi(insert, shortData, packFullInfo, brandName, ""/*skuAndName.ComplexSKU*/, insert.packageName).Wait();
                                            }

                                        }
                                        else
                                        {
                                            Program.LogIt(Program.LogType.Info, "s:" + insert.id + " " + insert.status, "apiPackByPage");
                                            if (existDBProduct != null)
                                            {
                                                if (!ComparePackageApiPaged(insert, existDBProduct))
                                                {

                                                    db.PackageUpdateOrInsertApi(insert, api.Serialize(insert), "", null, null, insert.packageName).Wait();
                                                }
                                            }
                                        }


                                    }
                                    catch (Exception ex)
                                    {
                                        Program.LogIt(Program.LogType.Error, "id:" + insert.id + "\r\n" + ex.ToString(), "apiPackByPage");
                                    }

                                });//ParallelForeach
                                   //}//foreach

                                sum += result.entities.Length;

                            }

                            Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.metadata.totalRecords + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiPackByPage");

                            if (result.entities == null) break;
                            if (result.entities.Count() == 0) break;

                            i++;
                        }
                        catch (Exception ex)
                        {
                            errorWebCount++;

                            Program.LogIt(Program.LogType.Error, "Counter:" + errorWebCount + " " + ex, "apiPackByPage");

                            System.Threading.Thread.Sleep(3000);

                            if (errorWebCount < 3) goto NetworkError;
                        }

                        if (result.entities.Count() < SSettings.AshleyGetItems) break;

                    } while (result.entities.Count() <= SSettings.AshleyGetItems);



                    Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", "apiPackByPage");


                }
            }
            catch (Exception exx)
            {
                Program.LogIt(Program.LogType.Error, exx, "apiPackByPage");

            }
        }

        /// <summary>
        /// api
        /// </summary>
        /// <returns></returns>
        public async Task FillAshleyProductsByPageV2()
        {
            DateTime? lastImported = null;

            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {

                FurnitureCommon.EntityList result = null;
                var StateDTO = db.GetState(SSettings.AshleyCustomer);
                int i = StateDTO.PageLoadProductAPI, sum = (i - 1) * SSettings.AshleyGetItems;
                DateTime start = DateTime.Now;

                var dbProducts = db.GetProductAllLastUpdated();

                db.ProductAPISetLastUpdatedFull(null);


                lastImported = db.GetLastProductImportedDesc();

                string lastResultJson = "";

                do
                {

                    try
                    {
                        Program.LogIt(Program.LogType.Info, "Try Load page:" + i, "apiByPage");
                        DateTime startUrl = DateTime.Now;



                        lastResultJson = await api.GetProductAllApiJson(i, SSettings.AshleyGetItems, null);
                        result = JsonConvert.DeserializeObject<EntityList>(lastResultJson);


                        if (result.entities == null) break;


                        Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiByPage");


                        if (result != null && result.entities != null)
                        {

                            startUrl = DateTime.Now;

                            //foreach (var insert in result.entities)
                            //{
                            var resSkus = result.entities.Select(s => s.sku).ToArray();
                            var freightCosts = await GetPrices(String.Join(",", resSkus));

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

                                var extprice = freightCosts.entities.FirstOrDefault(x => x.sku == insert.sku);
                                insert.AllPrice = extprice;

                                db.ProductUpdateOrInsertApi(insert, api.Serialize(insert), insert.sku, insert.itemName, i, SSettings.AshleyCustomer).Wait();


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
                        Program.LogIt(Program.LogType.Error, lastResultJson + "\r\n" + ex.ToString(), "apiByPage");
                        if (result == null) break;
                        else
                        {
                            continue;
                        }
                    }

                    if (result == null)
                    {
                        Program.LogIt(Program.LogType.Error, "No data result==null " + lastResultJson, "apiByPage");
                        break;
                    }

                    //if (result.entities.Count() < SSettings.AshleyGetItems) break;

                } while (result.entities.Count() <= SSettings.AshleyGetItems);


                db.ProductAPISetStatusDiscontinued(null);

                _ = await db.StateLoadPageAPIUpdate(1, SSettings.AshleyCustomer);

                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", "apiByPage");
            }

        }



        /// <summary>
        /// 
        /// </summary>
        /// <param name="prod"></param>
        /// <param name="prodDB"></param>
        /// <returns>return false if products are different </returns>
        public bool CompareProductAPI(ProductAPI prod, ProductAPI prodDB)
        {
            IEnumerable<ObjectsComparer.Difference> differences;
            bool isEqual = false;

            isEqual = comparerProductAPI.Compare(prod, prodDB, out differences);

            if (differences.Count() > 0)
            {
                string result = "";
                foreach (var d in differences)
                {
                    if (SSettings.AshleyIgnoreChangedFields.FirstOrDefault(w => w == d.MemberPath) != null)
                    {
                        continue;
                    }

                    if (d.MemberPath == "lastModifiedDateTime" || d.MemberPath.StartsWith("lastModifiedFields")) continue;

                    result = "\"" + d.MemberPath + "\",\"" + d.Value1 + "\",\"" + d.Value2 + "\"\r\n";
                    Program.LogItRaw(Program.LogType.Info, "\"" + prod.sku + "\"," + result, "CompareProductAPI.csv");
                }


            }

            return isEqual;
        }

        public bool CompareProductdetail(FurnitureCommon.Productdetail prod, FurnitureCommon.Productdetail prodDB)
        {
            IEnumerable<ObjectsComparer.Difference> differences;
            bool isEqual = false;

            isEqual = comparerProductDirectDetail.Compare(prod, prodDB, out differences);

            if (differences.Count() > 0)
            {
                string result = "";
                foreach (var d in differences)
                {
                    if (SSettings.AshleyIgnoreChangedFields.FirstOrDefault(w => w == d.MemberPath) != null)
                    {
                        continue;
                    }

                    if (d.MemberPath == "lastModifiedDateTime" || d.MemberPath.StartsWith("lastModifiedFields")) continue;

                    result = "\"" + d.MemberPath + "\",\"" + d.Value1 + "\",\"" + d.Value2 + "\"\r\n";
                    Program.LogItRaw(Program.LogType.Info, "\"" + prod.sku + "\"," + result, "CompareProductAPI.csv");
                }


            }

            return isEqual;
        }

        public bool ComparePackageApiPaged(PackageApiPaged prod, PackageApiPaged prodDB)
        {
            IEnumerable<ObjectsComparer.Difference> differences;
            bool isEqual = false;

            isEqual = comparerPackageApiPaged.Compare(prod, prodDB, out differences);

            if (differences.Count() > 0)
            {
                string result = "";
                foreach (var d in differences)
                {
                    if (SSettings.AshleyIgnoreChangedFields.FirstOrDefault(w => w == d.MemberPath) != null)
                    {
                        continue;
                    }

                    if (d.MemberPath == "lastModifiedDateTime" || d.MemberPath.StartsWith("lastModifiedFields")) continue;

                    result = "\"" + d.MemberPath + "\",\"" + d.Value1 + "\",\"" + d.Value2 + "\"\r\n";
                    Program.LogItRaw(Program.LogType.Info, "\"" + prod.id + "\"," + result, "ComparePackageApiPaged.csv");
                }
            }

            return isEqual;
        }

        /// <summary>
        /// api
        /// </summary>
        /// <returns></returns>
        public async Task FillAshleyProductsByPage()
        {
            DateTime? lastImported = null;

            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {

                FurnitureCommon.EntityList result = null;
                var StateDTO = db.GetState(SSettings.AshleyCustomer);
                int i = StateDTO.PageLoadProductAPI, sum = (i - 1) * SSettings.AshleyGetItems;
                DateTime start = DateTime.Now;

                List<FurnitureCommon.ProductDirect> dbProducts = db.GetProductAllLastUpdated();

                Program.LogIt(Program.LogType.Info, "Loaded  db.dbProducts() Count=" + dbProducts.Count(), "apiByPage");

                List<ProductAPI> productAPIfromDB = new List<ProductAPI>();

                var productApisDTOs = db.GetProductAllApi();

                Program.LogIt(Program.LogType.Info, "Loaded  db.GetProductAllApi() Count=" + productApisDTOs.Count(), "apiByPage");

                foreach (var p in productApisDTOs)
                {
                    try
                    {
                        var prod = AshleyApi.AshleyApiClient.Deserialize<ProductAPI>(p.Data);

                        productAPIfromDB.Add(prod);
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, "Deserialize error sku=" + p.Sku + "\r\n" + ex.ToString(), "apiByPage");
                    }
                }

                lastImported = db.GetLastProductImportedDesc();



                string lastResultJson = "";

                do
                {

                    try
                    {
                        Program.LogIt(Program.LogType.Info, "Try Load page:" + i, "apiByPage");
                        DateTime startUrl = DateTime.Now;


                        lastResultJson = await api.GetProductAllApiJson(i, SSettings.AshleyGetItems, lastImported);
                        result = JsonConvert.DeserializeObject<EntityList>(lastResultJson);


                        if (result.entities == null) break;


                        Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).TotalSeconds + " Total products:" + result.metadata.totalRecords, "apiByPage");


                        if (result != null && result.entities != null)
                        {

                            startUrl = DateTime.Now;

                            //foreach (var insert in result.entities)
                            //{
                            var resSkus = result.entities.Select(s => s.sku).ToArray();
                            var freightCosts = await GetPrices(String.Join(",", resSkus));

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

                                var extprice = freightCosts.entities.FirstOrDefault(x => x.sku == insert.sku);
                                insert.AllPrice = extprice;

                                var existDBProduct = productAPIfromDB.FirstOrDefault(p => p.sku == insert.sku);

                                if (existDBProduct != null && existDBProduct.AllPrice != null)
                                {
                                    if (insert.AllPrice.expressFreight == 0)
                                    {
                                        insert.AllPrice.expressFreight = existDBProduct.AllPrice.expressFreight;
                                    }
                                }


                                if (!CompareProductAPI(insert, existDBProduct))
                                {
                                    db.ProductUpdateOrInsertApi(insert, api.Serialize(insert), insert.sku, insert.itemName, i, SSettings.AshleyCustomer).Wait();
                                }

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
                        Program.LogIt(Program.LogType.Error, lastResultJson + "\r\n" + ex.ToString(), "apiByPage");
                        if (result == null) break;
                        else
                        {
                            continue;
                        }
                    }

                    if (result == null)
                    {
                        Program.LogIt(Program.LogType.Error, "No data result==null " + lastResultJson, "apiByPage");
                        break;
                    }

                    //if (result.entities.Count() < SSettings.AshleyGetItems) break;

                } while (result.entities.Count() <= SSettings.AshleyGetItems);

                _ = await db.StateLoadPageAPIUpdate(1, SSettings.AshleyCustomer);

                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", "apiByPage");
            }







        }



        public async Task FillAshleyProductsByDivisions()
        {
            string log = "DirectByDivisions";

            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {

                DateTime start = DateTime.Now;
                List<ItemStatusWeeklyResultsDirect> items = new List<ItemStatusWeeklyResultsDirect>();
                foreach (var div in api.divisions)
                {
                    var prods = api.GetAllProductDirectByDivisions(SSettings.AshleyCustomer, SSettings.AshleyWarehouse, div);

                    Program.LogIt(Program.LogType.Info, "Load division: " + div + " " + prods.totalRecordCount + " records", log);

                    if (prods.itemStatusWeeklyResults != null && prods.itemStatusWeeklyResults.Length > 0)
                    {
                        items.AddRange(prods.itemStatusWeeklyResults);
                    }
                    foreach (var p in prods.itemStatusWeeklyResults)
                    {
                        var prod = new ItemStatusWeeklyResultsDirectDB()
                        {
                            DateUpdated = DateTime.Now,
                            Sku = p.itemNumber,
                            Customer = SSettings.AshleyCustomer,
                            description = p.description,
                            status = p.status,
                            itemCubesFt = p.itemCubesFt,
                            itemCubesM = p.itemCubesM,
                            itemFreight = p.itemFreight,
                            itemSellPrice = p.itemSellPrice,
                            Warehouse = p.warehouse,
                            week1Date = p.week1Date,
                            week1Qty = p.week1Qty,
                            week2Date = p.week2Date,
                            week2Qty = p.week2Qty,
                            week3Date = p.week3Date,
                            week3Qty = p.week3Qty,
                            week4Date = p.week4Date,
                            week4Qty = p.week4Qty,
                            week5Date = p.week5Date,
                            week5Qty = p.week5Qty,
                            week6Date = p.week6Date,
                            week6Qty = p.week6Qty,
                            week7Date = p.week7Date,
                            week7Qty = p.week7Qty
                        };


                        await db.ProductUpdateListDirect(prod);
                    }
                }





                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", log);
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
                     SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {

                var stateItem = db.GetState(SSettings.AshleyCustomer);

                DateTime start = DateTime.Now;
                var skusCats = new List<SkuCategoryBrand>(db.GetProductAllSkus());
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
                        if (result.Product != null)
                        {
                            var cat = string.Empty;
                            if (result.Product.navigableCategories != null)
                            {
                                cat = result.Product.navigableCategories.LastOrDefault();
                            }

                            db.ProductFullUpdateApi(result.Product.sku, result.Json, cat, result.Product.seriesId).Wait();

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

                _ = db.StateLastApiImportSkuUpdate(null, SSettings.AshleyCustomer).Result;

                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", "apiByItem");

            }


        }



        public void FillAshleyDirectUpdateProductsByItem()
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                  SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                  SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {

                var stateItem = db.GetState(SSettings.AshleyCustomer);

                DateTime start = DateTime.Now;
                var skusCats = new List<SkuCategoryBrand>(db.GetProductAllSkusDirect());
                int i = 1, skusLength = skusCats.Count();

                Parallel.ForEach(skusCats, new ParallelOptions() { MaxDegreeOfParallelism = 3 }, insert =>
                {
                    try
                    {


                        lock (stateItem)
                        {
                            if (stateItem.LastDirectImportSku != null)
                            {
                                if (insert.Sku != stateItem.LastDirectImportSku)
                                {
                                    i++;
                                    return;
                                }
                                else
                                {
                                    stateItem.LastDirectImportSku = null;
                                }
                            }
                        }




                        bool bIgnore = false;
                        foreach (var sIgnore in SSettings.IgnoreSKUs)
                        {
                            if (insert.Sku.StartsWith(sIgnore))
                            {
                                Program.LogIt(Program.LogType.Info, "Ignore sku:" + insert.Sku, "DirByItem");
                                bIgnore = true;
                                break;
                            }
                        }
                        if (bIgnore)
                        {
                            i++;
                            return;
                        }
                        if (insert.Category != null)
                        {
                            foreach (var sIgnore in SSettings.IgnoreCategories)
                            {
                                if (insert.Category.StartsWith(sIgnore))
                                {
                                    bIgnore = true;
                                    Program.LogIt(Program.LogType.Info, "Ignore category:" + insert.Category, "DirByItem");
                                    break;
                                }
                            }
                            if (bIgnore)
                            {
                                i++;
                                return;
                            }
                        }

                        Program.LogIt(Program.LogType.Info, "Try Load sku:" + insert.Sku, "DirByItem");
                        DateTime startUrl = DateTime.Now;



                        var result = api.GetProductDetailsDirectWithJson(insert.Sku);

                        Program.LogIt(Program.LogType.Info, "Loaded sku:" + insert.Sku + " seconds:" + (DateTime.Now - startUrl).Seconds, "DirByItem");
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

                            if (insert.Category != null)
                            {
                                foreach (var sIgnore in SSettings.IgnoreCategories)
                                {
                                    if (result.Product.defaultNavigableCategory.StartsWith(sIgnore))
                                    {
                                        Program.LogIt(Program.LogType.Info, "Ignore category:" + insert.Category, "DirByItem");
                                        bIgnore = true;
                                        break;
                                    }
                                }
                                if (bIgnore)
                                {
                                    i++;

                                    return;
                                }
                            }

                            string statusCode = String.IsNullOrEmpty(result.Product.statusCode) ? (result.Product.statusDescription?.Substring(0, 1)) : (result.Product.statusCode);

                            new FurnitureDatabase.FDatabase().ProductUpdateFullDirect(availProd, result.Json, result.Product.defaultNavigableCategory, statusCode, result.Product.seriesID).Wait(0);

                        }

                        Program.LogIt(Program.LogType.Info, "prod:" + i + " of " + skusLength, "DirByItem");

                        i++;

                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, ex, "DirByItem");
                        if (ex.Message.Contains("HttpStatus:404"))
                        {
                            i++;
                        }
                        return;
                    }


                });

                #region old code
                //for (int j = 0; j < skusLength;)
                //{
                //    try
                //    {
                //        string sku = skusCats[j].Sku;

                //        if(!sku.Contains("PKG"))
                //        {
                //            j++;
                //            continue;
                //        }

                //        lock (stateItem)
                //        {
                //            if (stateItem.LastDirectImportSku != null)
                //            {
                //                if (sku != stateItem.LastDirectImportSku)
                //                {
                //                    j++;i++;
                //                    continue;
                //                }
                //                else
                //                {
                //                    stateItem.LastDirectImportSku = null;
                //                }

                //            }
                //        }



                //        string category = skusCats[j].Category;
                //        bool bIgnore = false;
                //        foreach (var sIgnore in SSettings.IgnoreSKUs)
                //        {
                //            if (sku.StartsWith(sIgnore))
                //            {
                //                Program.LogIt(Program.LogType.Info, "Ignore sku:" + sku, "DirByItem");
                //                bIgnore = true;
                //                break;
                //            }
                //        }
                //        if (bIgnore)
                //        {
                //            i++;
                //            j++;
                //            continue;
                //        }
                //        if (category != null)
                //        {
                //            foreach (var sIgnore in SSettings.IgnoreCategories)
                //            {
                //                if (category.StartsWith(sIgnore))
                //                {
                //                    bIgnore = true;
                //                    Program.LogIt(Program.LogType.Info, "Ignore category:" + category, "DirByItem");
                //                    break;
                //                }
                //            }
                //            if (bIgnore)
                //            {
                //                i++;
                //                j++;
                //                continue;
                //            }
                //        }

                //        Program.LogIt(Program.LogType.Info, "Try Load sku:" + sku, "DirByItem");
                //        DateTime startUrl = DateTime.Now;



                //        var result = api.GetProductDetailsDirectWithJson(sku);

                //        Program.LogIt(Program.LogType.Info, "Loaded sku:" + sku + " seconds:" + (DateTime.Now - startUrl).Seconds, "DirByItem");
                //        if (result != null)
                //        {
                //            var availProd = new FurnitureDatabase.Model.ProductAvailableDTO();
                //            availProd.Sku = result.Product.sku;
                //            if (result.Product.priceInfo != null)
                //            {
                //                availProd.Price = result.Product.priceInfo.FirstOrDefault().itemPrice;
                //            }

                //            if (result.Product.productAvailabilityInfo != null)
                //            {
                //                var avail = result.Product.productAvailabilityInfo.FirstOrDefault();

                //                availProd.Quantity = avail.firstDateQty;
                //                availProd.IsOutOfStock = avail.isOutOfStock;
                //                availProd.Unavailable = avail.unavailable;
                //                availProd.Warehouse = api.Warehouse;
                //            }

                //            if (category != null)
                //            {
                //                foreach (var sIgnore in SSettings.IgnoreCategories)
                //                {
                //                    if (result.Product.defaultNavigableCategory.StartsWith(sIgnore))
                //                    {
                //                        Program.LogIt(Program.LogType.Info, "Ignore category:" + category, "DirByItem");
                //                        bIgnore = true;
                //                        break;
                //                    }
                //                }
                //                if (bIgnore)
                //                {
                //                    i++;
                //                    j++;
                //                    continue;
                //                }
                //            }

                //            string statusCode = (result.Product.statusCode != null) ? (result.Product.statusCode) : (result.Product.statusDescription?.Substring(0, 1));

                //            await db.ProductUpdateFullDirect(availProd, result.Json, result.Product.defaultNavigableCategory, statusCode, result.Product.seriesID);

                //        }

                //        Program.LogIt(Program.LogType.Info, "prod:" + i + " of " + skusLength , "DirByItem");

                //        i++;
                //        j++;
                //    }
                //    catch (Exception ex)
                //    {
                //        Program.LogIt(Program.LogType.Error, ex, "DirByItem");
                //        if (ex.Message.Contains("HttpStatus:404"))
                //        {
                //            i++;
                //            j++;

                //        }
                //        continue;
                //    }
                //}
                #endregion

                _ = db.StateLastDirectImportSkuUpdate(null, SSettings.AshleyCustomer);


                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", "DirByItem");

            }






            try
            {
                Program.LogIt(Program.LogType.Info, "AddAllMissingInDirectProducts started", "DirByItem");
                new ImportProducts().AddAllMissingInDirectProducts().Wait();
                Program.LogIt(Program.LogType.Info, "AddAllMissingInDirectProducts finished", "DirByItem");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "Update AddAllMissingInDirectProducts " + ex.ToString(), "DirByItem");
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
        #region ByCustomer
        public async Task FillAshleyDirectUpdateProductsByPageAndCustomer(bool isPkg = false)
        {
            string log = "DirectProdByPage";
            if (isPkg) log = "DirectPkgByPage";

            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                 SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                 SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress,
                 SSettings.AshleyWarehouse
                 ))
            {
                FurnitureCommon.ProductDirectSearchResult result = null;
                var StateDTO = db.GetState(SSettings.AshleyCustomer);
                int i = StateDTO.PageLoadProductDirect, sum = (i - 1) * SSettings.AshleyGetItems;
                DateTime start = DateTime.Now;

                var productdetailfromDB = db.GetAllProductImportDetailByCustomer(SSettings.AshleyCustomer);

                do
                {
                    try
                    {
                        Program.LogIt(Program.LogType.Info, "Try Load page:" + i, log);
                        DateTime startUrl = DateTime.Now;
                        if (isPkg)
                        {
                            result = api.GetAllProductPackagesDirect(i, SSettings.AshleyGetItems, SSettings.AshleyCustomer, api.Warehouse);
                        }
                        else
                        {
                            result = api.GetAllProductDirect(i, SSettings.AshleyGetItems, SSettings.AshleyCustomer, api.Warehouse);
                        }
                        Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).Seconds, log);

                        if (result != null && result.productDetails != null)
                        {
                            var skuss = result.productDetails.Select(c => c.sku + "-" + c.itemStatus?.Substring(0, 1)).ToArray();
                            Program.LogIt(Program.LogType.Info, "Loaded:" + String.Join(",", skuss), log);



                            for (var j = 0; j < result.productDetails.Length; j++)
                            {
                                var availProd = new ProductAvailableDTO();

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
                                    if (avail != null)
                                    {
                                        availProd.Quantity = avail.firstDateQty;
                                        availProd.IsOutOfStock = avail.isOutOfStock;
                                        availProd.Unavailable = avail.unavailable;
                                        availProd.Warehouse = api.Warehouse;
                                    }
                                }

                                var existDBProduct = productdetailfromDB.FirstOrDefault(p => p.Sku == prodT.sku);


                                List<string> newSkuPkgs = new List<string>();
                                Productdetail existProdDetail = null;
                                if (existDBProduct != null)
                                {
                                    existProdDetail = AshleyApi.AshleyApiClient.Deserialize<Productdetail>(existDBProduct.Data);
                                }

                                if (!CompareProductdetail(prodT, existProdDetail))
                                {
                                    _ = await db.ProductUpdateOrInsertDirectCustomer(availProd, result.Json[j], i, SSettings.AshleyCustomer, SSettings.AshleyWarehouse, prodT.alternateDescription3);
                                    Program.LogIt(Program.LogType.Info, "Saved:" + availProd.Sku, log);

                                    #region  InternalItems

                                    foreach (var t in prodT.itemComponentQuantityList)
                                    {
                                        var prodFound = productdetailfromDB.FirstOrDefault(p => p.Sku == t.sku);
                                        if (prodFound == null)
                                        {
                                            newSkuPkgs.Add(t.sku);
                                        }
                                    }

                                    foreach (var tt in prodT.packageItemQuantityList)
                                    {
                                        newSkuPkgs.Add(tt.sku);
                                        if (tt.includes != null && tt.includes.Length > 0)
                                        {
                                            foreach (var ttt in tt.includes)
                                            {
                                                newSkuPkgs.Add(ttt.sku);
                                            }
                                        }

                                    }

                                    foreach (var itemPKG in newSkuPkgs)
                                    {
                                        var prodFound = productdetailfromDB.FirstOrDefault(p => p.Sku == itemPKG);
                                        if (prodFound != null)
                                        {
                                            continue;
                                        }
                                        Program.LogIt(Program.LogType.Info, "New found :" + itemPKG, log);
                                        var resultPKG = api.GetAllProductDirect(1, SSettings.AshleyGetItems, SSettings.AshleyCustomer, api.Warehouse, itemPKG);
                                        if (resultPKG.productDetails != null)
                                        {
                                            for (int ii = 0; ii < resultPKG.productDetails.Length; ii++)
                                            {
                                                if (resultPKG.productDetails[ii].sku == itemPKG)
                                                {
                                                    var availP = new ProductAvailableDTO();
                                                    var comPkg = resultPKG.productDetails[ii];

                                                    availP.Sku = comPkg.sku;

                                                    _ = await db.ProductUpdateOrInsertDirectCustomer(availP, resultPKG.Json[ii], 1, SSettings.AshleyCustomer, SSettings.AshleyWarehouse,
                                                             resultPKG.productDetails[ii].alternateDescription3);
                                                    productdetailfromDB.Add(db.GetProductBySkuDirectCustomer(comPkg.sku));
                                                    Program.LogIt(Program.LogType.Info, "Saved found :" + comPkg.sku, log);
                                                }
                                            }
                                        }

                                    }

                                    #endregion

                                }
                                else
                                {
                                    Program.LogIt(Program.LogType.Info, "Ignore:" + availProd.Sku, log);
                                }
                            }

                        }
                        sum = (i - 1) * SSettings.AshleyGetItems;
                        Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.totalSearchCount, log);

                        if (result.productDetails == null) break;

                        i++;
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, ex, log);

                        continue;
                    }

                    if (result.productDetails.Count() < SSettings.AshleyGetItems) break;

                } while (result.productDetails.Count() <= SSettings.AshleyGetItems);

                _ = await db.StateLoadPageDirectUpdate(1, SSettings.AshleyCustomer);

                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", log);
                //new FurnitureDatabase.FDatabase().UpdateBrandNamesForProductsImported();
            }

        }

        public void FillAshleyDirectUpdateProductsByCustomer()
        {
            string log = "DirectUpdateProductsByCustomer";

            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                  SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                  SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {

                var stateItem = db.GetState(SSettings.AshleyCustomer);

                DateTime start = DateTime.Now;
                var skusCats = new List<SkuCategoryBrand>(db.GetProductAllSkusDirectCustomer($"Where Customer='{SSettings.AshleyCustomer}'  "));//and FullData is null
                int i = 1, skusLength = skusCats.Count();
                int threadsCount = SSettings.ExportBigCommerceThreadCount;
                Parallel.ForEach(skusCats, new ParallelOptions() { MaxDegreeOfParallelism = threadsCount }, async insert =>
                {
                    string workingSku = "";
                    try
                    {
                        lock (stateItem)
                        {
                            if (stateItem.LastDirectImportSku != null)
                            {
                                if (insert.Sku != stateItem.LastDirectImportSku)
                                {
                                    i++;
                                    return;
                                }
                                else
                                {
                                    stateItem.LastDirectImportSku = null;
                                }
                            }
                        }


                        bool bIgnore = false;
                        foreach (var sIgnore in SSettings.IgnoreSKUs)
                        {
                            if (insert.Sku.StartsWith(sIgnore))
                            {
                                Program.LogIt(Program.LogType.Info, "Ignore sku:" + insert.Sku, log);
                                bIgnore = true;
                                break;
                            }
                        }
                        if (bIgnore)
                        {
                            i++;
                            return;
                        }
                        if (insert.Category != null)
                        {
                            foreach (var sIgnore in SSettings.IgnoreCategories)
                            {
                                if (insert.Category.StartsWith(sIgnore))
                                {
                                    bIgnore = true;
                                    Program.LogIt(Program.LogType.Info, "Ignore category:" + insert.Category, "DirByItem");
                                    break;
                                }
                            }
                            if (bIgnore)
                            {
                                i++;
                                return;
                            }
                        }

                        Program.LogIt(Program.LogType.Info, "Try Load sku:" + insert.Sku, log);
                        DateTime startUrl = DateTime.Now;
                        workingSku = insert.Sku;
                        var result = api.GetProductDetailsDirectWithJson(insert.Sku);

                        Program.LogIt(Program.LogType.Info, "Loaded sku:" + insert.Sku + " seconds:" + (DateTime.Now - startUrl).Seconds, log);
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
                                availProd.Customer = SSettings.AshleyCustomer;
                            }

                            if (insert.Category != null)
                            {
                                foreach (var sIgnore in SSettings.IgnoreCategories)
                                {
                                    if (result.Product.defaultNavigableCategory.StartsWith(sIgnore))
                                    {
                                        Program.LogIt(Program.LogType.Info, "Ignore category:" + insert.Category, log);
                                        bIgnore = true;
                                        break;
                                    }
                                }
                                if (bIgnore)
                                {
                                    i++;

                                    return;
                                }
                            }

                            string statusCode = String.IsNullOrEmpty(result.Product.statusCode) ? (result.Product.statusDescription?.Substring(0, 1)) : (result.Product.statusCode);

                            int res = await new FurnitureDatabase.FDatabase().ProductUpdateFullDirectCustomer(
                                availProd, result.Json,
                                result.Product.defaultNavigableCategory, statusCode, result.Product.seriesID,
                                result.Product.seriesShowroom, SSettings.AshleyCustomer);

                        }

                        Program.LogIt(Program.LogType.Info, "prod:" + i + " of " + skusLength, log);

                        i++;

                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, "sku:" + workingSku + " " + ex, log);
                        if (ex.Message.Contains("HttpStatus:404"))
                        {
                            i++;
                        }
                        return;
                    }


                });

                _ = db.StateLastDirectImportSkuUpdate(null, SSettings.AshleyCustomer);

                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", log);
            }

        }

        #endregion

        public async Task<int> AddDirectProductFromAshleyDirect(string sku, string category, string brandName)
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {
                var productFromDirect = api.GetProductDetailsDirectWithJson(sku);
                if (string.IsNullOrEmpty(productFromDirect.Json)) return 0;

                var productJSON = Newtonsoft.Json.Linq.JObject.Parse(productFromDirect.Json);
                int qnty = 0;
                bool isOutOfStock = false, unavailable = false;
                float price = 0;
                string warehouse = "";
                if (productJSON["productAvailabilityInfo"] != null && productJSON["productAvailabilityInfo"].FirstOrDefault() != null)
                {
                    var prodAvailInfo = productJSON["productAvailabilityInfo"].FirstOrDefault();
                    if (prodAvailInfo["firstDateQty"] != null)
                    {
                        qnty = Int32.Parse(prodAvailInfo["firstDateQty"].ToString());
                    }
                    if (prodAvailInfo["isOutOfStock"] != null)
                    {
                        isOutOfStock = Boolean.Parse(prodAvailInfo["isOutOfStock"].ToString());
                    }
                    if (prodAvailInfo["warehouse"] != null)
                    {
                        warehouse = prodAvailInfo["warehouse"].ToString();
                    }
                    if (prodAvailInfo["unavailable"] != null)
                    {
                        unavailable = Boolean.Parse(prodAvailInfo["unavailable"].ToString());
                    }
                }
                if (productJSON["priceInfo"] != null && productJSON["priceInfo"].FirstOrDefault() != null
                    && productJSON["priceInfo"].FirstOrDefault()["itemPrice"] != null)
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
                await db.UpdateProductDirectCategoryBrandSeria(sku,
                    productFromDirect.Json,
                    category,
                    productJSON["seriesID"].ToString() != null ? productJSON["seriesID"].ToString() : "",
                    brandName,
                    productJSON["statusCode"] != null ? productJSON["statusCode"].ToString() : "");

                return 1;
            }
        }

        public async Task<int> AddAllMissingInDirectProducts()
        {
            int newProdCount = 0;

            var prodsNotExisted = db.GetSKUsWhichAreInApiOnly();

            Program.LogIt(Program.LogType.Info, "ImportProducts AddAllMissingInDirectProducts Start", "DirByItem");

            //foreach (var sku in prodsNotExisted)
            Parallel.ForEach(prodsNotExisted, new ParallelOptions() { MaxDegreeOfParallelism = 3 }, sku =>
            {
                try
                {
                    var productAPIJSON = Newtonsoft.Json.Linq.JObject.Parse(sku.Data);

                    var res = this.AddDirectProductFromAshleyDirect(sku.Sku, sku.Category, (productAPIJSON["brandName"] != null) ? productAPIJSON["brandName"].ToString() : "").Result;

                    newProdCount += res;

                    Program.LogIt(Program.LogType.Info, "sku:" + sku.Sku + " added " + newProdCount, "DirByItem");
                }
                catch (Exception ex)
                {
                    Program.LogIt(Program.LogType.Error, "sku:" + sku.Sku + " " + ex.ToString(), "DirByItem");
                }
            });

            Program.LogIt(Program.LogType.Info, "ImportProducts AddAllMissingInDirectProducts Finish", "DirByItem");
            return newProdCount;
        }

        public async Task CoasterAPIProductsFillToDatabase()
        {
            DateTime? lastImported = null;
            var start = DateTime.Now;
            using (CoasterAPI.CoasterApiClient api = new CoasterAPI.CoasterApiClient(SSettings.CoasterBaseUrl, SSettings.CoasterKeyCode))
            {
                Program.LogIt(Program.LogType.Info, "CoasterAPI products loading start", "apiByPage");

                var categoryListAPI = await api.GetCategoriesAll();
                var priceListAPI = await api.GetPrices();
                var inventoryListAPI = await api.GetInventoryList();
                var collectionListAPI = await api.GetCollections();
                var mainInGroupListAPI = (await api.GetGroups()).Select(x => x.MainProductNumber).Distinct().ToList();
                
                var stylesListAPI = await api.GetStyles();

                //var productListAPI = await api.GetProductsAll(1, 1);
                var productListAPI = await api.GetProductsAll();
                var changedProducts = await api.GetProductChanges();
                foreach (var productAPI in productListAPI)
                {
                    var sku = productAPI.ProductNumber;
                    bool isProductInDB = await db.IsCoasterProductAlreadyInDB(sku);
                    bool isProductInChanged = changedProducts.Items.FirstOrDefault(x => x.ItemNo == sku) != null;
                    if (isProductInDB && !isProductInChanged)
                    {
                        continue;
                    }
                    if (productAPI.IsDiscontinued)
                    {
                        if (isProductInDB)
                        {
                            await db.SetCoasterProductDiscontinued(sku, true);
                        }
                        continue;
                    }
                    
                    double price = -1;
                    string categoryFullName = "";
                    int inventoryCount = 0;
                    string collectionName = "";
                    string styleName = "";
                    string subBrand = productAPI.SubBrand;
                    string groupNumber = productAPI.GroupNumber;
                    double weight = productAPI.BoxWeight;
                    string dimensions = "";
                    if (productAPI.BoxSize != null)
                    {
                        dimensions = productAPI.BoxSize.Length + "W x " + productAPI.BoxSize.Length + "D x " + productAPI.BoxSize.Height + "H " + productAPI.BoxWeight + " lbs";
                    }

                    var categoryAPI = categoryListAPI.FirstOrDefault(x => x.CategoryCode == productAPI.CategoryCode);                    
                    if (categoryAPI != null)
                    {
                        categoryFullName = categoryAPI.CategoryName;
                        var subCategoryAPI = categoryAPI.SubCategoryList.FirstOrDefault(x => x.SubCategoryCode == productAPI.SubCategoryCode);
                        if (subCategoryAPI != null)
                        {
                            categoryFullName += " - " + subCategoryAPI.SubCategoryName;
                        }
                    }                    
                    if (priceListAPI.Length > 0 && priceListAPI[0].PriceList != null)
                    {
                        var priceAPI = priceListAPI[0].PriceList.FirstOrDefault(x => x.ProductNumber == productAPI.ProductNumber);
                        if (priceAPI != null)
                        {
                            price = priceAPI.Price;
                        }
                    }                    
                    if (inventoryListAPI.Length > 0 && inventoryListAPI[0].InventoryList != null)
                    {
                        var inventoryAPI = inventoryListAPI[0].InventoryList.FirstOrDefault(x => x.ProductNumber == productAPI.ProductNumber);
                        if (inventoryAPI != null)
                        {
                            inventoryCount = inventoryAPI.QtyAvail;
                        }
                    }
                    if (collectionListAPI.Length > 0)
                    {
                        var collectionAPI = collectionListAPI.FirstOrDefault(x => x.CollectionCode == productAPI.CollectionCode);
                        if (collectionAPI != null)
                        {
                            collectionName = collectionAPI.CollectionName;
                        }
                    }
                    if (stylesListAPI.Length > 0)
                    {
                        var styleAPI = stylesListAPI.FirstOrDefault(x => x.StyleCode  == productAPI.StyleCode);
                        if (styleAPI != null)
                        {
                            styleName = styleAPI.StyleName;
                        }
                    }
                    bool isMainProduct = mainInGroupListAPI.Contains(sku);

                    if (isProductInDB)
                    {
                        await db.CoasterProductUpdate(sku, productAPI.Name, api.Serialize(productAPI), subBrand, categoryFullName, collectionName, dimensions, price, inventoryCount, SSettings.AshleyCustomer, groupNumber, isMainProduct, styleName);
                    }
                    else
                    {
                        await db.CoasterProductInsert(sku, productAPI.Name, api.Serialize(productAPI), subBrand, categoryFullName, collectionName, dimensions, price, inventoryCount, SSettings.AshleyCustomer, groupNumber, isMainProduct, styleName);
                    }                    
                }


            }

            Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", "apiByPage");
        }


    }
}
