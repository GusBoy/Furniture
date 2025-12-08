using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using BigCommerceAPI;
using BigCommerceAPI.Data;
using FurnitureCommon;
using FurnitureCommon.Filters;

namespace FurnitureService
{
    public class ExportProducts
    {
        private NotifyLog notifyLog = null;
        public ExportProducts(NotifyLog notifyLog)
        {
            this.notifyLog = notifyLog;
        }

       

        private double GetPriceMultiplier(string sku,bool isSale=false)
        {
            if (isSale)
            {
                if (sku.StartsWith("CST-"))
                {
                    return SSettings.ExportSaleCoasterPriceMultiplier;
                }
                return SSettings.ExportSalePriceMultiplier;

            }

            if (sku.StartsWith("CST-"))
            {
                return SSettings.ExportCoasterPriceMultiplier;
            }

            return SSettings.ExportPriceMultiplier;
        }


        public bool GlobalIgnore(string sku)
        {
            if (Regex.Match(sku, @"\d{12}").Success)
                return true;
            if (sku.StartsWith("MPP"))
                return true;
            
            return false;
        }
        public Category GetLeveledName(List<Category> bcats, string leveledName, ref int? parentId)
        {
            var levelArray = leveledName.Split('-');
            //first lavel 0
           

            var beginCats = bcats.FindAll(cc => cc.parent_id == 0);
            Category FindCat = null;
            foreach (var la in levelArray)
            {
                var laTrim = la.Trim();
                FindCat = null;
                foreach (var c0 in beginCats)
                {
                    if (  c0.name.ToLower() == laTrim.ToLower())
                    {
                        FindCat = new Category() { id = c0.id, parent_id = c0.parent_id, 
                                                   name = c0.name, 
                                                   image_url=c0.image_url, 
                                                   custom_url=c0.custom_url 
                                                 };
                        parentId = FindCat.id;
                        break;
                    }
                }
                if(FindCat==null)
                {
                    return FindCat;
                }

                beginCats = bcats.FindAll(cc => cc.parent_id == FindCat.id);


            }

            return FindCat;
            
        }

        public List<Brand> SyncBrandsBigCommerce(string customer="")
        {
        TooManyRequests:
            string log = "Brands";
            try
            {
                Program.LogIt(Program.LogType.Info, "SyncBrandsBigCommerce Start",log );

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

                List<FurnitureDatabase.Model.BrandDTO> brands = null;
                if (string.IsNullOrEmpty(customer))
                {
                    brands = db.GetBrandsListDirect();
                }
                else
                {
                   brands = db.GetBrandsListDirectCustomer(SSettings.AshleyCustomer);
                }

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause,
                       new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, log);
                     })

                    );
                var bigBrands = bcapi.BrandGetAll().data.ToList();

                Parallel.ForEach(brands, new ParallelOptions() { MaxDegreeOfParallelism = 1 }, brand =>
                {
                    if (String.IsNullOrEmpty(brand.BrandName)) return;

                    string brandCmp =  "/" +Utils.CleanString(brand.BrandName)+"/"; 
                    Brand ifExist = null;

                    string cleanBrand = Utils.CleanString(brand.BrandName);
                    foreach(var br in bigBrands)
                    {
                        if( Utils.CleanString(br.name) == cleanBrand)
                        {
                            ifExist = br;
                            break;
                        }
                    }
                    
                    if (ifExist == null)
                    {
                        var brandNew = new Brand()
                        {
                            meta_keywords = new string[] { brand.BrandName },
                            name = brand.BrandName,
                            custom_url = new Custom_Url() { url = "/" +Utils.CleanString(brand.BrandName) + "/", is_customized = false }
                        };

                        try
                        {
                            BrandReturn brandReturn = bcapi.BrandCreate(brandNew);
                            bigBrands.Add(brandReturn.data);
                            Program.LogIt(Program.LogType.Info, "Brand added (" + brand.BrandName + ")", log);
                            Program.LogIt(Program.LogType.Info, "Brand added (" + brand.BrandName + ")", "BigCom");
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, "SyncBrandsBigCommerce "+brandNew.name+" "+ ex.ToString(),log);
                        }
                    }
                    else
                    {
                        Program.LogIt(Program.LogType.Info, "Brand skip " + brand.BrandName);
                    }
                });                

                Program.LogIt(Program.LogType.Info, "SyncBrandsBigCommerce Finished", log);

                return bigBrands;
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "SyncBrandsBigCommerce " + ex.ToString(),log);

                if (ex.ToString().Contains("Too Many Requests."))
                {
                    Program.LogIt(Program.LogType.Info, "pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", log);
                    System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                    goto TooManyRequests;
                }

            }

            return null;
        }

        //public void FillPictureCategory()
        //{

        //    try
        //    {
        //        Program.LogIt(Program.LogType.Info, "FillPictureCategory Start", "FillPicture");

        //        FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
        //        List<FurnitureDatabase.Model.BrandDTO> brands = db.GetBrandsListDirect();

        //        var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken);
        //        var bigBrands = bcapi.BrandGetAll().data.ToList();

        //        Parallel.ForEach(brands, new ParallelOptions() { MaxDegreeOfParallelism = 1 }, brand =>
        //        {
        //            if (String.IsNullOrEmpty(brand.BrandName)) return;

        //            var ifExist = bigBrands.FirstOrDefault(x => x.name == brand.BrandName);
        //            if (ifExist == null)
        //            {
        //                var brandNew = new Brand()
        //                {
        //                    meta_keywords = new string[] { brand.BrandName },
        //                    name = brand.BrandName,
        //                    custom_url = new Custom_Url() { url = "/" + Utils.CleanString(brand.BrandName) + "/", is_customized = false }
        //                };

        //                try
        //                {
        //                    BrandReturn brandReturn = bcapi.BrandCreate(brandNew);
        //                    bigBrands.Add(brandReturn.data);

        //                    Program.LogIt(Program.LogType.Info, "Brand added (" + brand.BrandName + ")", "FillPicture");
        //                }
        //                catch (Exception ex)
        //                {
        //                    Program.LogIt(Program.LogType.Error, "FillPictureCategory " + ex.ToString());
        //                }
        //            }
        //            else
        //            {
        //                Program.LogIt(Program.LogType.Info, "FillPictureCategory skip " + brand.BrandName);
        //            }
        //        });

        //        Program.LogIt(Program.LogType.Info, "FillPictureCategory Finished", "FillPicture");

               
        //    }
        //    catch (Exception ex)
        //    {
        //        Program.LogIt(Program.LogType.Error, "FillPictureCategory " + ex.ToString(), "FillPicture");
        //    }

           

        //}

        public List<Category> SyncCategoryBigCommerce()
        {
            try
            {
                string log = "SyncCategoryBigCommerce";
                Program.LogIt(Program.LogType.Info, "SyncCategoryBigCommerce Start",log);

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                var hierCats =  db.GetHierarchyCategoriesDirectVer2(SSettings.IgnoreCategoriesExport);


                var categories = new List<FurnitureDatabase.Model.CategoryDTO>();
            
                foreach (var hc in hierCats)
                {
                    categories.Add(new FurnitureDatabase.Model.CategoryDTO() { CategoryName = hc.CategoryName, CategoryLeveledName = hc.CategoryLeveledName, ParentId = hc.ParentId, CategoryId = hc.CategoryId });

                    categories = db.GetHierarchyCategoriesDirectVer2Plan(categories,hc);
                }

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause,
                       new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, log);
                     }
                    ));

                var bigCategories = bcapi.CategoryGetAll().data.ToList();

               
                foreach (var cat in categories)
                {
                    int? ParentId = null;

                    var ifExist = GetLeveledName(new List<Category>(bigCategories), cat.CategoryLeveledName,ref ParentId);
                    if (ifExist == null)
                    { 
                        var catNew = new Category()
                        {
                            default_product_sort = "use_store_settings",
                            //image_url
                            is_visible = true,
                           // layout_file = "category_with_facets.html",
                            meta_keywords = new string[] { cat.CategoryName },
                            name = cat.CategoryName,
                            custom_url = new Custom_Url() { url = "/" + Utils.CleanString(cat.CategoryLeveledName.Replace("-","/")).Replace(" ","-") + "/", is_customized = false }
                        };
                        
                        catNew.parent_id = ParentId==null?(0):(ParentId);

                        try
                        {
                            CategoryReturn catReturn = bcapi.CategoryCreate(catNew);
                            bigCategories.Add(catReturn.data);
                          
                            Program.LogIt(Program.LogType.Info, "Category added ("+ cat.CategoryLeveledName+")", "BigCom");

                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, "SyncCategoryBigCommerce " + ex.ToString());
                        }
                    }else
                    {
                        Program.LogIt(Program.LogType.Info, "Category skip " + cat.CategoryLeveledName);
                        try
                        {
                            bool changed = false;

                            if (string.IsNullOrEmpty(ifExist.image_url))
                            {
                                var returnProd = bcapi.ProductGetAllByCategory(1, 1, ifExist.id);
                                if (returnProd.data.Length > 0)
                                {
                                    var image = returnProd.data[0].images.FirstOrDefault(c => c.is_thumbnail == true);
                                    if (image != null)
                                    {
                                        ifExist.image_url = image.url_standard?.Replace("?c=1", "");
                                        changed = true;
                                        Program.LogIt(Program.LogType.Info, "Category Update Image URL (" + cat.CategoryLeveledName + ")", "BigCom");
                                    }
                                }else //get image from subcategories
                                {
                                    var subcat = bigCategories.FirstOrDefault(c => c.parent_id == ifExist.id && !String.IsNullOrEmpty(c.image_url));
                                    if(subcat!=null)
                                    {
                                        ifExist.image_url = subcat.image_url;
                                          changed = true;
                                        Program.LogIt(Program.LogType.Info, "Category Update Image URL by subcat (" + cat.CategoryLeveledName + ")", "BigCom");
                                    }

                                }



                            }
                            string urlExist = string.Empty;
                            if(ifExist.custom_url!=null)
                            {
                              urlExist=ifExist.custom_url.url;
                            }else
                            {
                                 ifExist.custom_url = new Custom_Url();
                                 Program.LogIt(Program.LogType.Error, "Category Custom_url=null  URL (" + cat.CategoryLeveledName + ")", "BigCom");
                            }

                            if (!urlExist.Trim('/').Contains("/"))
                            {
                                string url = Utils.CleanString(cat.CategoryLeveledName.Replace("-", "/"));
                                if (url.Contains("/")) { 

                                    ifExist.custom_url.url = ("/" + url + "/").Replace(" ","-");
                                    ifExist.custom_url.is_customized = true;
                                    changed = true;
                                    Program.LogIt(Program.LogType.Info, "Category Update  URL (" + cat.CategoryLeveledName + ")" +ifExist.custom_url.url, "BigCom");
                                }
                            }

                            if (changed)
                            {
                                CategoryReturn catReturn = bcapi.CategoryUpdate(ifExist);
                            }
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, "SyncCategoryBigCommerce " + ex.ToString());
                        }


                    }
                }

                Program.LogIt(Program.LogType.Info, "SyncCategoryBigCommerce Finished", "BigCom");

                return bigCategories;
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "SyncCategoryBigCommerce " + ex.ToString(), "BigCom");
            }

            return null;
        }

        public List<Category> SyncCategoryBigCommerceCustomer()
        {
            TooManyRequests:
            string log = "BigCom";
            try
            { 
                Program.LogIt(Program.LogType.Info, "SyncCategoryBigCommerce Start",log);

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                var hierCats =  db.GetHierarchyCategoriesDirectVer2Customer(SSettings.AshleyCustomer,SSettings.IgnoreCategoriesExport);


                var categories = new List<FurnitureDatabase.Model.CategoryDTO>();
            
                foreach (var hc in hierCats)
                {
                    categories.Add(new FurnitureDatabase.Model.CategoryDTO() { CategoryName = hc.CategoryName, CategoryLeveledName = hc.CategoryLeveledName, ParentId = hc.ParentId, CategoryId = hc.CategoryId });

                    categories = db.GetHierarchyCategoriesDirectVer2Plan(categories,hc);
                }

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause,
                       new Action( () =>{
                           Program.LogIt(Program.LogType.Info, "Pause Req:" + SSettings.ExportBigCommercePause + " Threads:" + SSettings.ExportBigCommerceThreadCount, log);
                     })
                    );
                var bigCategories = bcapi.CategoryGetAll().data.ToList();

               
                foreach (var cat in categories)
                {
                    int? ParentId = null;

                    var ifExist = GetLeveledName(new List<Category>(bigCategories), cat.CategoryLeveledName,ref ParentId);
                    if (ifExist == null)
                    { 
                        var catNew = new Category()
                        {
                            default_product_sort = "use_store_settings",
                            //image_url
                            is_visible = true,
                           // layout_file = "category_with_facets.html",
                            meta_keywords = new string[] { cat.CategoryName },
                            name = cat.CategoryName,
                            custom_url = new Custom_Url() { url = "/" + Utils.CleanString(cat.CategoryLeveledName.ToLowerInvariant().Replace("-","/")).Replace(" ","-") /*+ "/"*/, is_customized = true }
                        };
                        
                        catNew.parent_id = ParentId==null?(0):(ParentId);

                        try
                        {
                            CategoryReturn catReturn = bcapi.CategoryCreate(catNew);
                            bigCategories.Add(catReturn.data);
                          
                            Program.LogIt(Program.LogType.Info, "Category added ("+ cat.CategoryLeveledName+")", log);

                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, "SyncCategoryBigCommerce " + ex.ToString());
                        }
                    }else
                    {
                        Program.LogIt(Program.LogType.Info, "Category skip " + cat.CategoryLeveledName);
                        try
                        {
                            bool changed = false;

                            if (string.IsNullOrEmpty(ifExist.image_url))
                            {
                                var returnProd = bcapi.ProductGetAllByCategory(1, 1, ifExist.id);
                                if (returnProd.data.Length > 0)
                                {
                                    var image = returnProd.data[0].images.FirstOrDefault(c => c.is_thumbnail == true);
                                    if (image != null)
                                    {
                                        ifExist.image_url = image.url_standard?.Replace("?c=1", "");
                                        changed = true;
                                        Program.LogIt(Program.LogType.Info, "Category Update Image URL (" + cat.CategoryLeveledName + ")", log);
                                    }
                                }else //get image from subcategories
                                {
                                    var subcat = bigCategories.FirstOrDefault(c => c.parent_id == ifExist.id && !String.IsNullOrEmpty(c.image_url));
                                    if(subcat!=null)
                                    {
                                        ifExist.image_url = subcat.image_url;
                                          changed = true;
                                        Program.LogIt(Program.LogType.Info, "Category Update Image URL by subcat (" + cat.CategoryLeveledName + ")", log);
                                    }

                                }



                            }
                            string urlExist = ifExist.custom_url.url;

                            if (!urlExist.Trim('/').Contains("/"))
                            {
                                string url = Utils.CleanString(cat.CategoryLeveledName.Replace("-", "/"));
                                if (url.Contains("/"))
                                {
                                    ifExist.custom_url.url = "/" + url + "/";
                                    ifExist.custom_url.is_customized = true;
                                    changed = true;
                                    Program.LogIt(Program.LogType.Info, "Category Update  URL (" + cat.CategoryLeveledName + ")", "BigCom");
                                }
                            }

                            if (changed)
                            {
                                CategoryReturn catReturn = bcapi.CategoryUpdate(ifExist);
                            }
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, "SyncCategoryBigCommerce " + ex.ToString());
                        }


                    }
                }

                Program.LogIt(Program.LogType.Info, "SyncCategoryBigCommerce Finished", log);

                return bigCategories;
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "SyncCategoryBigCommerce " + ex.ToString(), log);

                if (ex.ToString().Contains("Too Many Requests."))
                {
                    Program.LogIt(Program.LogType.Info, "pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", log);
                    System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                    goto TooManyRequests;
                }

            }

            return null;
        }

        public async Task ClearOutOfStockProducts()
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress,SSettings.AshleyWarehouse))
            {
                var db = new FurnitureDatabase.FDatabase();

                var sku2deleteList = await db.GetProductsImportedSKUOutOfStock();
                var bcapi = new BigCommerceAPI.BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause,
                       new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, "ClearOutOfStockProducts");
                     })
                       );
                int i = 0;

                // foreach (var sku in sku2deleteList)
                Parallel.ForEach(sku2deleteList, new ParallelOptions() { MaxDegreeOfParallelism = 5 }, sku => {
                    try
                    {
                        i++;
                        var bcProduct = bcapi.ProductGetSku( UrlHelper.Encode(sku));
                        if (bcProduct != null)
                        {
                            bcapi.ProductDelete(""+bcProduct.id);
                            Program.LogIt(Program.LogType.Info, i + " of " + sku2deleteList.Count + " sku=" + sku + " deleted.", "ClearOutOfStockProducts");
                        } else
                        {
                            Program.LogIt(Program.LogType.Info, i + " of " + sku2deleteList.Count + " sku=" + sku + " doesn't exist.", "ClearOutOfStockProducts");
                        }
                    } catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, "ClearOutOfStockProducts sku=" + sku + "\r\n" + ex.ToString(), "ClearOutOfStockProducts");
                    }
                });

            }
        }

        public void DeleteDiscontinuedProductsV3(List<MainProductDirect> groupedMainProducts)
        {
            string log = "Discontinued";
            
           
            try
            {
              
                Program.LogIt(Program.LogType.Info, "DeleteDiscontinuedProducts Start", log);

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                List<FurnitureDatabase.Model.SkuCategoryBrand> mains =  db.GetDiscontinuedProductSkuAll();

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause
                    ,  new Action( () =>{
                        Program.LogIt(Program.LogType.Info, "Pause Req:" + SSettings.ExportBigCommercePause + " Threads:" + SSettings.ExportBigCommerceThreadCount, log);
                     })
                    );

                var mainsApi = db.GetDiscontinuedProductSkuAPIAll();

                foreach(var m in mainsApi)
                {
                    var found = mains.FirstOrDefault(c => c.Sku == m.Sku);
                    if(found ==null)
                    {
                        mains.Add(m);
                    }
                }
                int realDeletedDisconProd = 0;
                int realDeletedDisconProdVariant = 0;
                object locker = new object();
                Parallel.ForEach(mains, new ParallelOptions() { MaxDegreeOfParallelism = SSettings.ExportBigCommerceThreadCount }, mainSku =>
                {
                       TooManyRequests:
                       try
                        {

                        var prodDiscontinued = bcapi.ProductGetSku(mainSku.ComplexSku);
                        if (prodDiscontinued != null && prodDiscontinued.variants!=null)
                        {
                            List<string> skusProdPaired = new List<string>();

                            foreach (var vars in prodDiscontinued.variants)
                            {
                                if (prodDiscontinued.sku != vars.sku)
                                {
                                    skusProdPaired.Add(vars.sku.Replace("[" + prodDiscontinued.id, ""));
                                }
                            } 

                            foreach(var skuP in skusProdPaired)
                            {
                                var prodWithVariant =  bcapi.ProductGetSku(skuP);
                                if (prodWithVariant!=null && prodWithVariant.variants != null)
                                {
                                    foreach (var v in prodWithVariant.variants)
                                    {
                                        if (v.sku == prodDiscontinued.sku + "[" + prodWithVariant.id)
                                        {
                                           foreach(var op in v.option_values)
                                           {
                                                try
                                                {
                                                    bcapi.OptionValuesDeleteProduct(prodWithVariant.id, op.option_id, op.id);
                                                    

                                                    Program.LogIt(Program.LogType.Info, "delete opvalueid=" + op.id, log);
                                                }catch(Exception exx1)
                                                {
                                                     Program.LogIt(Program.LogType.Error, "delete opvalueid=" + op.id+" "+exx1, log);
                                                }
                                           }
                                            try
                                            {
                                                bcapi.VariantsDelete(v);
                                                lock (locker)
                                                {
                                                    realDeletedDisconProdVariant++;
                                                }

                                                Program.LogIt(Program.LogType.Info, "delete variant=" + v.sku, log);
                                            }catch(Exception exx2)
                                            {
                                                Program.LogIt(Program.LogType.Error, "delete variant=" + v.sku+" "+exx2, log);
                                            }
                                        }
                                    }

                                    var prod4delImages = groupedMainProducts.FirstOrDefault(pp => pp.Info.ComplexSku == prodDiscontinued.sku);
                                    if (prod4delImages!= null && prod4delImages.Info.ImageByComplexSku.ContainsKey(prodDiscontinued.sku))
                                    {
                                        var images4del = prod4delImages.Info.ImageByComplexSku[prodDiscontinued.sku];
                                        for (int i = 0; i < images4del.Length; i++)
                                        {
                                            var im = images4del[i];
                                            images4del[i] = im.Substring(im.LastIndexOf('/'));
                                        }

                                        foreach (var im in prodWithVariant.images)
                                        {
                                            foreach (var im4 in images4del)
                                            {
                                                if (im.image_file.Contains(im4))
                                                {
                                                    bcapi.ProductImageDelete(im);
                                                }
                                            }
                                        }
                                    }else
                                    {
                                        if (prod4delImages != null)
                                        {
                                            Program.LogIt(Program.LogType.Error, "Doesn't exist in Main ComplexSku=" + prod4delImages.Info.ComplexSku + " prodDiscontinued.sku = " + prodDiscontinued.sku+" "+mainSku.BrandName, log);
                                        }
                                        else
                                        {
                                            Program.LogIt(Program.LogType.Error, "Doesn't exist prodDiscontinued.sku = " + prodDiscontinued.sku+" "+mainSku.BrandName, log);
                                        }
                                    }



                                }
                            }
                            try
                            {
                                bcapi.ProductDelete("" + prodDiscontinued.id);

                                lock(locker)
                                {
                                    realDeletedDisconProd++;
                                }

                                Program.LogIt(Program.LogType.Info, "delete discontinued product =" + prodDiscontinued.sku+" "+mainSku.BrandName, log);

                            }catch(Exception exx3)
                            {
                                 Program.LogIt(Program.LogType.Error, "delete discontinued product =" + prodDiscontinued.sku+" "+mainSku.BrandName+" "+exx3, log);
                            }
                            
                        }

                        _=db.ProductDeleteFullDirectAndApi(mainSku.Sku);
                        
                        notifyLog.AddNotify(notifyLog.DiscontinuedProducts, mainSku.ComplexSku);

                         Program.LogIt(Program.LogType.Info, "delete db discontinued product ="+mainSku.Sku+" "+mainSku.ComplexSku, log);
                         
                        }
                    catch (Exception ex)
                    {

                        Program.LogIt(Program.LogType.Error, "DeleteDiscontinuedProducts s:" + mainSku.Sku + " " + mainSku.ComplexSku + "\r\n" + ex.ToString());

                        if (ex.ToString().Contains("Too Many Requests."))
                        {
                            Program.LogIt(Program.LogType.Info, "pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", log);
                            System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                            goto TooManyRequests;
                        }
                    }

                });

               notifyLog.AddNotify(notifyLog.DiscontinuedProductsCount, realDeletedDisconProd+" variants:"+realDeletedDisconProdVariant );

                Program.LogIt(Program.LogType.Info, "DeleteDiscontinuedProducts Finished", log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "DeleteDiscontinuedProducts " + ex.ToString(), log);
                    
                   
            }
          
        }


        #region V2 
       
        public void DeleteDiscontinuedProducts()
        {
            string log = "Discontinued";
            
              TooManyRequests:
            try
            {
              
                Program.LogIt(Program.LogType.Info, "DeleteDiscontinuedProducts Start", log);

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                List<FurnitureDatabase.Model.SkuCategoryBrand> mains =  db.GetDiscontinuedProductSkuAll();

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause
                    ,  new Action( () =>{
                        Program.LogIt(Program.LogType.Info, "Pause Req:" + SSettings.ExportBigCommercePause + " Threads:" + SSettings.ExportBigCommerceThreadCount, log);
                     })
                    );

                var mainsApi = db.GetDiscontinuedProductSkuAPIAll();

                foreach(var m in mainsApi)
                {
                    var found = mains.FirstOrDefault(c => c.Sku == m.Sku);
                    if(found ==null)
                    {
                        mains.Add(m);
                    }
                }
                int realDeletedDisconProd = 0;
                int realDeletedDisconProdVariant = 0;
                object locker = new object();
                Parallel.ForEach(mains, new ParallelOptions() { MaxDegreeOfParallelism = SSettings.ExportBigCommerceThreadCount }, mainSku =>
                {
                       try
                        {

                        var prodDiscontinued = bcapi.ProductGetSku(mainSku.ComplexSku);
                        if (prodDiscontinued != null && prodDiscontinued.variants!=null)
                        {
                            List<string> skusProdPaired = new List<string>();

                            foreach (var vars in prodDiscontinued.variants)
                            {
                                if (prodDiscontinued.sku != vars.sku)
                                {
                                    skusProdPaired.Add(vars.sku.Replace("[" + prodDiscontinued.id, ""));
                                }
                            } 

                            foreach(var skuP in skusProdPaired)
                            {
                                var prodWithVariant =  bcapi.ProductGetSku(skuP);
                                if (prodWithVariant!=null && prodWithVariant.variants != null)
                                {
                                    foreach (var v in prodWithVariant.variants)
                                    {
                                        if (v.sku == prodDiscontinued.sku + "[" + prodWithVariant.id)
                                        {
                                           foreach(var op in v.option_values)
                                           {
                                                try
                                                {
                                                    bcapi.OptionValuesDeleteProduct(prodWithVariant.id, op.option_id, op.id);
                                                    

                                                    Program.LogIt(Program.LogType.Info, "delete opvalueid=" + op.id, log);
                                                }catch(Exception exx1)
                                                {
                                                     Program.LogIt(Program.LogType.Error, "delete opvalueid=" + op.id+" "+exx1, log);
                                                }
                                           }
                                            try
                                            {
                                                bcapi.VariantsDelete(v);
                                                lock (locker)
                                                {
                                                    realDeletedDisconProdVariant++;
                                                }

                                                Program.LogIt(Program.LogType.Info, "delete variant=" + v.sku, log);
                                            }catch(Exception exx2)
                                            {
                                                Program.LogIt(Program.LogType.Error, "delete variant=" + v.sku+" "+exx2, log);
                                            }
                                        }
                                    }
                                }
                            }
                            try
                            {
                                bcapi.ProductDelete("" + prodDiscontinued.id);

                                lock(locker)
                                {
                                    realDeletedDisconProd++;
                                }

                                Program.LogIt(Program.LogType.Info, "delete discontinued product =" + prodDiscontinued.sku, log);

                            }catch(Exception exx3)
                            {
                                 Program.LogIt(Program.LogType.Error, "delete discontinued product =" + prodDiscontinued.sku+" "+exx3, log);
                            }
                            
                        }

                        _=db.ProductDeleteFullDirectAndApi(mainSku.Sku);
                        
                        notifyLog.AddNotify(notifyLog.DiscontinuedProducts, mainSku.ComplexSku);

                         Program.LogIt(Program.LogType.Info, "delete db discontinued product ="+mainSku.Sku+" "+mainSku.ComplexSku, log);
                         
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, "DeleteDiscontinuedProducts s:"+mainSku.Sku+" "+mainSku.ComplexSku +"\r\n"+ ex.ToString());
                        }

                });

               notifyLog.AddNotify(notifyLog.DiscontinuedProductsCount, realDeletedDisconProd+" variants:"+realDeletedDisconProdVariant );

                Program.LogIt(Program.LogType.Info, "DeleteDiscontinuedProducts Finished", log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "DeleteDiscontinuedProducts " + ex.ToString(), log);
                    
                    if (ex.ToString().Contains("Too Many Requests."))
                    {
                        Program.LogIt(Program.LogType.Info, "pause="+ SSettings.ExportBigCommercePause/1000+" sec",log);
                        System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                        goto TooManyRequests;
                    }
            }
          
        }

        public void DeleteDiscontinuedProductsCustomer()
        {
            string log = "DeleteDiscontinuedProductsCustomer";
              TooManyRequests:
            try
            {
              
                Program.LogIt(Program.LogType.Info, "DeleteDiscontinuedProducts Start", log);

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                List<FurnitureDatabase.Model.SkuCategoryBrand> mains =  db.GetDiscontinuedProductSkuAllCustomer(SSettings.AshleyCustomer);

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause
                    ,  new Action( () =>{
                        Program.LogIt(Program.LogType.Info, "Pause Req:" + SSettings.ExportBigCommercePause + " Threads:" + SSettings.ExportBigCommerceThreadCount, log);
                     })
                    );

             
                Parallel.ForEach(mains, new ParallelOptions() { MaxDegreeOfParallelism = SSettings.ExportBigCommerceThreadCount }, mainSku =>
                {
                       try
                        {

                        var prodDiscontinued = bcapi.ProductGetSku(mainSku.ComplexSku);
                        if (prodDiscontinued != null && prodDiscontinued.variants!=null)
                        {
                            List<string> skusProdPaired = new List<string>();

                            foreach (var vars in prodDiscontinued.variants)
                            {
                                if (prodDiscontinued.sku != vars.sku)
                                {
                                    skusProdPaired.Add(vars.sku.Replace("[" + prodDiscontinued.id, ""));
                                }
                            } 

                            foreach(var skuP in skusProdPaired)
                            {
                                var prodWithVariant =  bcapi.ProductGetSku(skuP);
                                if (prodWithVariant!=null && prodWithVariant.variants != null)
                                {
                                    foreach (var v in prodWithVariant.variants)
                                    {
                                        if (v.sku == prodDiscontinued.sku + "[" + prodWithVariant.id)
                                        {
                                           foreach(var op in v.option_values)
                                           {
                                                try
                                                {
                                                    bcapi.OptionValuesDeleteProduct(prodWithVariant.id, op.option_id, op.id);

                                                    Program.LogIt(Program.LogType.Info, "delete opvalueid=" + op.id, log);
                                                }catch(Exception exx1)
                                                {
                                                     Program.LogIt(Program.LogType.Error, "delete opvalueid=" + op.id+" "+exx1, log);
                                                }
                                           }
                                            try
                                            {
                                                bcapi.VariantsDelete(v);
                                                Program.LogIt(Program.LogType.Info, "delete variant=" + v.sku, log);
                                            }catch(Exception exx2)
                                            {
                                                Program.LogIt(Program.LogType.Error, "delete variant=" + v.sku+" "+exx2, log);
                                            }
                                        }
                                    }
                                }
                            }
                            try
                            {
                                bcapi.ProductDelete("" + prodDiscontinued.id);
                                Program.LogIt(Program.LogType.Info, "delete discontinued product =" + prodDiscontinued.sku, log);
                            }catch(Exception exx3)
                            {
                                 Program.LogIt(Program.LogType.Error, "delete discontinued product =" + prodDiscontinued.sku+" "+exx3, log);
                            }
                            
                        }

                        _=db.ProductDeleteFullDirectCustomer(mainSku.Sku,SSettings.AshleyCustomer);
                             Program.LogIt(Program.LogType.Info, "delete db discontinued product ="+mainSku.Sku+" "+mainSku.ComplexSku, log);
                         
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, "DeleteDiscontinuedProducts s:"+mainSku.Sku+" "+mainSku.ComplexSku +"\r\n"+ ex.ToString());
                        }
                });

                Program.LogIt(Program.LogType.Info, "DeleteDiscontinuedProducts Finished", log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "DeleteDiscontinuedProducts " + ex.ToString(), log);
                    
                    if (ex.ToString().Contains("Too Many Requests."))
                    {
                        Program.LogIt(Program.LogType.Info, "pause="+ SSettings.ExportBigCommercePause/1000+" sec",log);
                        System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                        goto TooManyRequests;
                    }
            }
          
        }


        public async Task ExportRemapV3Customer()
        {

            string log = "ExportRemapV3Customer";
           //  new ImportProducts().AutoMapCustomCategory("Furniture - Living Room - Loveseats");

             DeleteDiscontinuedProductsCustomer();

             SyncBrandsBigCommerce(SSettings.AshleyCustomer);



            var bigCats = SyncCategoryBigCommerceCustomer();

            if (bigCats == null)
            {
                Program.LogIt(Program.LogType.Error, "ExportToBigCommerce Can't find categories", log);
                return;
            }
            try
            {
                var db = new FurnitureDatabase.FDatabase();

                 var mains = db.GetProductsDirectDateAvailableCustomer(SSettings.AshleyCustomer,SSettings.IgnoreSkusExport,checkDateAvail:false);// SSettings.IgnoreCategoriesExport
                 
            
                Program.LogIt(Program.LogType.Info, "End GetProductsDirectDateAvailable", log);
               
                Program.LogIt(Program.LogType.Info, "Start FillSingleProduct", log);
                mains = new GroupProducts().FillSingleProduct(mains, ready4Export: false, SSettings.IgnoreCategoriesExport);
                 Program.LogIt(Program.LogType.Info, "End FillSingleProduct", log);  

                Program.LogIt(Program.LogType.Info, "Start GroupByAll2All", log);
                mains = new GroupProducts().GroupByAll2All(mains);

                Program.LogIt(Program.LogType.Info, "End GroupByAll2All", log);


             //   mains = mains.Where(c => c.Entities.Count>0).ToList();  //only variants
                

                //var arr = new string[]{
                // "D596-124"
                //};

                // mains = mains.FindAll(c => arr.Contains(c.Info.ComplexSku) || c.Entities.Exists(cc => arr.Contains(cc.ComplexSku)));

                //mains = mains.FindAll(cc => cc.Info.SyncError != null);

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause,new Action( () =>{
                        Program.LogIt(Program.LogType.Info, "Pause Req:" + SSettings.ExportBigCommercePause + " Threads:" + SSettings.ExportBigCommerceThreadCount, log);
                     })
                    );

                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                var bigBrands = bcapi.BrandGetAll().data.ToList();

                var state = db.GetState(SSettings.AshleyCustomer);
 
                int cnt = -1;
                var mainsCount = mains.Count;
                //if (state.LastBigCommerceUploadSku != null)
                //{
                //    foreach (var main in mains)
                //    {
                //        cnt++;
                //        if (main.Info.sku == state.LastBigCommerceUploadSku)
                //        {
                //            state.LastBigCommerceUploadSku = null;
                //            break;
                //        }
                //    }
                //}

                //if (mains.Count > cnt && cnt != -1)
                //{
                //    mains.RemoveRange(0, cnt);
                //}
                int threadsCnt = SSettings.ExportBigCommerceThreadCount;
                Parallel.ForEach(mains, new ParallelOptions() { MaxDegreeOfParallelism = threadsCnt }, main =>
                {
                    cnt++;

                    if (main.Info.Sync2BC == null) return;

                    TooManyRequests:

                    try
                    {
                        Program.LogIt(Program.LogType.Info, "\t\t\t\t" + cnt + " of " + mainsCount);

                        var locDb = new FurnitureDatabase.FDatabase();

                        Product prod = new Product();

                        Program.LogIt(Program.LogType.Info, "Try Save " + main.Info.sku,log);

                        var ProductReturn1 = ProductRemapV2Customer(bcapi, bigCategories, main, bigBrands);

                        if (ProductReturn1 == null)
                        {
                            Program.LogIt(Program.LogType.Info, "Skip :" + main.Info.sku + "  " + main.Info.ComplexSku +" cats="+main.Info.CategoryWondersign+ "  " + bcapi.LastJsonRequest?.xRateLimitRequestsLeft + " Quota:"
                                + bcapi.LastJsonRequest?.xRateLimitRequestsQuota + " TimeResetMs:"
                                + bcapi.LastJsonRequest?.xRateLimitTimeResetMs + " TimeWindowMs:"
                                + bcapi.LastJsonRequest?.xRateLimitTimeWindowMs, "Remap");
                        }
                        else
                        {
                            Program.LogIt(Program.LogType.Info, "Saved " + main.Info.sku +" "+main.Info.ComplexSku+" cats="+main.Info.CategoryWondersign+ " Left:"
                                + bcapi.LastJsonRequest?.xRateLimitRequestsLeft + " Quota:"
                                + bcapi.LastJsonRequest?.xRateLimitRequestsQuota + " TimeResetMs:"
                                + bcapi.LastJsonRequest?.xRateLimitTimeResetMs + " TimeWindowMs:"
                                + bcapi.LastJsonRequest?.xRateLimitTimeWindowMs, "RemapSaved");
                            _ = locDb.StateLastBigCommerceUploadUpdate(main.Info.sku, ProductReturn1.id).Result;
                        }
                    }
                    catch (Exception ex)
                    {

                        Program.LogIt(Program.LogType.Error, "sku:" + main.Info.sku + "  " +main.Info.ComplexSku +" "+ ex.ToString(),log);


                        if (ex.Message.Length > 600)
                        {
                            db.StateLastBigCommerceUploadUpdateError(main.Info.sku, ex.Message.Substring(0, 599)).Wait();
                        }
                        else
                        {
                            db.StateLastBigCommerceUploadUpdateError(main.Info.sku, ex.Message).Wait();
                        }

                        if (ex.ToString().Contains("Too Many Requests."))
                        {
                            Program.LogIt(Program.LogType.Info, "pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", log);
                            System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                            goto TooManyRequests;
                        }

                        //workingSku
                    }

                });//foreach 




                //await db.StateLastBigCommerceUploadUpdate2NULL(SSettings.AshleyCustomer);
                Program.LogIt(Program.LogType.Info, "Remap Finished.", log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(),log);
                return;
            }

        }

        public void DeleteDiscontinuedShopifyProducts(bool isCustomer = false)
        {
            string log = "DiscontinuedShopifyProducts";


            try
            {

                Program.LogIt(Program.LogType.Info, "DeleteDiscontinuedShopify Start", log);

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                List<FurnitureDatabase.Model.SkuCategoryBrand> mains = null;
                if (isCustomer)
                {
                    mains = db.GetDiscontinuedProductSkuAllCustomer(SSettings.AshleyCustomer);
                }
                else
                {
                    mains = db.GetDiscontinuedProductSkuAll();
                }

                ShopifyApi.ShopifyClient shClient = new ShopifyApi.ShopifyClient(SSettings.ShopifyClientId, SSettings.ShopifyAccessToken, 30);


                var mainsShopify = db.ShopifyGetProductsCustomer(SSettings.AshleyCustomer);//

                int realDeletedDisconProd = 0;

                object locker = new object();
                int threads = SSettings.ExportBigCommerceThreadCount;
                Parallel.ForEach(mains, new ParallelOptions() { MaxDegreeOfParallelism = threads }, mainSku =>
                {
                    var prodShopDb = mainsShopify.FirstOrDefault(c => c.Sku == mainSku.Sku);
                    if (prodShopDb != null)
                    {
                    TooManyRequests:
                        try
                        {

                            var variants = db.ShopifyGetVariants(prodShopDb.SyncId).Result;


                            foreach (var v in variants)
                            {
                                var vv = shClient.DeleteVariant(v.SyncProdId, v.SyncVariantId).Result;

                            }

                            _ = db.ShopifyDeleteVariant(prodShopDb.SyncId).Result;

                            string sResult = shClient.ProductDelete(prodShopDb.SyncId).Result;
                            Program.LogIt(Program.LogType.Info, "delete discontinued product =" + prodShopDb.Sku + " id=" + prodShopDb.SyncId + " created:" + prodShopDb.SyncDate + " error:" + sResult, log);

                            _ = db.ShopifyProductDelete(mainSku.Sku, SSettings.AshleyCustomer);

                            lock (locker)
                            {
                                realDeletedDisconProd++;
                            }
                        }
                        catch (Exception exx3)
                        {
                            Program.LogIt(Program.LogType.Error, "delete discontinued product =" + prodShopDb.Sku + " " + exx3, log);
                            if (exx3.ToString().Contains("Too Many Requests."))
                            {
                                Program.LogIt(Program.LogType.Info, "pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", log);
                                System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                                goto TooManyRequests;
                            }
                        }
                    }

                });
                notifyLog.AddNotify(notifyLog.DiscontinuedShopifyProductsCount, realDeletedDisconProd);


                Program.LogIt(Program.LogType.Info, "DeleteDiscontinuedProducts Finished", log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "DeleteDiscontinuedProducts " + ex.ToString(), log);


            }

        }

        public async Task DeleteShopifyProductsDoesnotExits()
        {
            string log = "DeleteShopifyProductsDoesnotExits";

            try
            {

                Program.LogIt(Program.LogType.Info, log+"Start", log);

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                List<FurnitureDatabase.Model.SkuCategoryBrand> mains = null;
                
                 
                ShopifyApi.ShopifyClient shClient = new ShopifyApi.ShopifyClient(SSettings.ShopifyClientId, SSettings.ShopifyAccessToken, 30);
 

                var variantsForDelete = await db.ShopifyGetVariantsThatDoesnotExist();
                 
                object locker = new object();
                int threads = SSettings.ExportBigCommerceThreadCount;
                Parallel.ForEach(variantsForDelete, new ParallelOptions() { MaxDegreeOfParallelism = threads }, varDelete =>
                {

                    TooManyRequests:
                        try
                        {
                        string stexDelVar = "(404 Not Found)";
                            try
                             {
                                _ = shClient.DeleteVariant(varDelete.SyncProdId, varDelete.SyncVariantId).Result;
                             }catch(Exception exDelVar)
                            {
                            stexDelVar=exDelVar.ToString();
                            Program.LogIt(Program.LogType.Error, "shopify exception variant SyncProdId=" + varDelete.SyncProdId + " SyncVariantId=" + varDelete.SyncVariantId + " " + exDelVar, log);
                             }

                        if(stexDelVar.Contains("(404 Not Found)"))
                        {
                            _ = db.ShopifyDeleteVariant(varDelete.SyncId).Result;
                            Program.LogIt(Program.LogType.Info, "delete does not exists variant SyncProdId=" + varDelete.SyncProdId, log);
                        }
                        

                         
                        }
                        catch (Exception exx3)
                        {
                            Program.LogIt(Program.LogType.Error, "delete  variant SyncId =" + varDelete.SyncId + " " + exx3, log);
                            if (exx3.ToString().Contains("Too Many Requests."))
                            {
                                Program.LogIt(Program.LogType.Info, "pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", log);
                                System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                                goto TooManyRequests;
                            }
                        }
                });


                var productsForDelete = await db.ShopifyGetProductsThatDoesnotExist();

                Parallel.ForEach(productsForDelete, new ParallelOptions() { MaxDegreeOfParallelism = threads }, prodDelete =>
                {

                TooManyRequests:
                    try
                    {

                        string stexDelVar1 = "(404 Not Found)";
                        try
                        {
                            _ = shClient.ProductDelete(prodDelete.SyncId).Result;

                        }catch(Exception exDelProd)
                        {
                            stexDelVar1=exDelProd.ToString();
                            Program.LogIt(Program.LogType.Error, "shopify exception product SyncProdId=" + prodDelete.SyncId + " " + exDelProd, log);
                        }
                        if (stexDelVar1.Contains("(404 Not Found)"))
                        {
                              _ = db.ShopifyProductDelete(prodDelete.SyncId, SSettings.AshleyCustomer).Result;
                            Program.LogIt(Program.LogType.Info, "delete does not exists product SyncProdId=" + prodDelete.SyncId + " ComplexSku=" + prodDelete.ComplexSku + " Url=" + prodDelete.Url, log);
                        }
                    }
                    catch (Exception exx3)
                    {
                        Program.LogIt(Program.LogType.Error, "delete product SyncProdId=" + prodDelete.SyncId + " ComplexSku=" + prodDelete.ComplexSku + " Url=" + prodDelete.Url + " " + exx3, log);
                        if (exx3.ToString().Contains("Too Many Requests."))
                        {
                            Program.LogIt(Program.LogType.Info, "pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", log);
                            System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                            goto TooManyRequests;
                        }
                    }


                });


                notifyLog.AddNotify(notifyLog.DiscontinuedShopifyProductsCount, 0);

                 
                Program.LogIt(Program.LogType.Info, log+" Finished", log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, log + " " + ex.ToString(), log);
            }

        }

        public void DeleteShopifyProducts(bool isCustomer=false)
        {
            string log = "DeleteShopifyProducts";
            
             
            try
            {
              
                Program.LogIt(Program.LogType.Info, "DeleteShopifyProducts Start", log);

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                
                 
                ShopifyApi.ShopifyClient shClient = new ShopifyApi.ShopifyClient(SSettings.ShopifyClientId, SSettings.ShopifyAccessToken,30);


                var mainsShopify = db.ShopifyGetProductsCustomer(SSettings.AshleyCustomer);//

                int realDeletedDisconProd = 0;
              
                object locker = new object();
                int threads = SSettings.ExportBigCommerceThreadCount;
                Parallel.ForEach(mainsShopify, new ParallelOptions() { MaxDegreeOfParallelism =  threads}, mainSku =>
                { 
                        var prodShopDb = mainSku;
                        if (prodShopDb != null)
                        {
                            TooManyRequests:
                            try
                            {

                             var variants  = db.ShopifyGetVariants(prodShopDb.SyncId).Result;


                            foreach (var v in variants)
                            {
                                var vv = shClient.DeleteVariant(v.SyncProdId, v.SyncVariantId).Result;
                                
                            }

                            _= db.ShopifyDeleteVariant(prodShopDb.SyncId).Result;

                            string sResult = shClient.ProductDelete(prodShopDb.SyncId).Result;
                                Program.LogIt(Program.LogType.Info, "delete product =" + prodShopDb.Sku + " id=" + prodShopDb.SyncId + " created:" + prodShopDb.SyncDate + " error:" + sResult, log);
                              
                                  _ =db.ShopifyProductDelete(mainSku.Sku,SSettings.AshleyCustomer);

                                lock (locker)
                                {
                                    realDeletedDisconProd++;
                                }
                            }
                            catch (Exception exx3)
                        {
                            Program.LogIt(Program.LogType.Error, "delete   product =" + prodShopDb.Sku + " " + exx3, log);
                            if (exx3.ToString().Contains("Too Many Requests."))
                            {
                                Program.LogIt(Program.LogType.Info, "pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", log);
                                System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                                goto TooManyRequests;
                            }
                        }
                    }
                          
                });
                    notifyLog.AddNotify(notifyLog.DiscontinuedShopifyProductsCount,realDeletedDisconProd);

             
                Program.LogIt(Program.LogType.Info, "Delete Products Finished", log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "Delete Products " + ex.ToString(), log);
                    
                   
            }
          
        }
         
        public  decimal GetPriceShopify(ProductDirect prod,double ExportShopifyPriceMultiplier)
        {
            decimal priceRes = 999999;
            foreach (var pri in prod.priceInfo)
            {
                float freightPrice = 0;
                if (prod.AllPrice != null)
                {
                    if (prod.AllPrice.expressFreight.HasValue)
                    {
                        freightPrice = prod.AllPrice.expressFreight.Value;
                    }
                }
                string price = "" + Utils.RoundDownToNintyNine(pri.itemPrice * ExportShopifyPriceMultiplier + freightPrice);
                priceRes = Convert.ToDecimal(price);
            }

            return priceRes;
        }
      
        public async Task  ExportShopifyCustomer(bool isCustomer=false)
          {
             string log = "taskExportShopifyCustomer";
            try
            {
                ShopifyApi.ShopifyClient shClient = new ShopifyApi.ShopifyClient(SSettings.ShopifyClientId, SSettings.ShopifyAccessToken,30);

                
                bool pass = true;
                if (pass)
                {
                    if (isCustomer)
                    {
                        new ImportProducts(notifyLog).AutoMapCustomCategoryCustomer();
                    }
                    else
                    {
                        new ImportProducts(notifyLog).AutoMapCustomCategory();
                    }

                    //DeleteDiscontinuedShopifyProducts(isCustomer);
                   await DeleteShopifyProductsDoesnotExits();


                }//false


                var db = new FurnitureDatabase.FDatabase();

                List<MainProductDirect> mains = null;

                if(isCustomer)
                {
                     mains = db.GetProductsDirectDateAvailableCustomer(SSettings.AshleyCustomer,SSettings.IgnoreSkusExport,checkDateAvail:false);// SSettings.IgnoreCategoriesExport
                 
                }else
                {
                    mains = db.GetProductsDirectDateAvailable(IgnoreSkus: SSettings.IgnoreSkusExport, 
                   ignoreCategories:SSettings.IgnoreCategoriesExport,
                   ignoreSeries:SSettings.IgnoreSeriesExport,
                   checkDateAvail:false);// SSettings.IgnoreCategoriesExport
                }
                 
                 
                var mainsShopify = db.ShopifyGetProductsCustomer(SSettings.AshleyCustomer);// SSettings.IgnoreCategoriesExport
                
                Program.LogIt(Program.LogType.Info, "End GetProductsDirectDateAvailable", log);
               
                Program.LogIt(Program.LogType.Info, "Start FillSingleProduct", log);
                mains = new GroupProducts().FillSingleProduct(mains, ready4Export: false, SSettings.IgnoreCategoriesExport);
                 Program.LogIt(Program.LogType.Info, "End FillSingleProduct", log);


                #region ExpressOnly
                List<FurnitureCommon.MainProductDirect> mainExpress = new List<MainProductDirect>();

                foreach (var m in mains)
                {
                    
                    List<ProductDirect> availableList = new List<ProductDirect>();
                    foreach (var item in m.Entities)
                    {
                        if (item.isExpressShip)
                        {

                            availableList.Add(item);
                        }
                    }
                    m.Entities = availableList;

                    if (m.Info.isExpressShip)
                    {
                        mainExpress.Add(m);
                    }
                }

                mains = mainExpress;
                #endregion




                //Program.LogIt(Program.LogType.Info, "Start GroupByAll2All", log);

                foreach (var m in mains)
                {
                    var priceRes = (float)GetPriceShopify(m.Info, SSettings.ExportShopifyPriceMultiplier);

                    m.Info.priceInfo.FirstOrDefault().itemPrice = priceRes;
                }
                
                mains = new GroupProducts().GroupByAll2All(mains,addImages:false);

                //Program.LogIt(Program.LogType.Info, "End GroupByAll2All", log);



                  //mains = mains.FindAll(cc => cc.Info.sku == "A4000509" || cc.Info.sku=="A4000510");
              
                Program.LogIt(Program.LogType.Info, "IsExpressShip count="+ mains.Count(),log);
                if (pass)
                {
                    #region Categories
                    HashSet<string> checkCats = new HashSet<string>();

                    foreach (var ucProd in mains)
                    {
                        var ucsplit = ucProd.Info.CategoryWondersign.Split(';');
                        foreach (var ucSimple in ucsplit)
                        {
                            string catName = ucSimple.Trim();
                            if (catName.Contains("Direct Express")) continue;

                            ucProd.Info.CategoryWondersign = catName;
                            if (!checkCats.Contains(catName))
                            {
                                checkCats.Add(catName);
                            }
                        }
                    }


                    var existingColls = await shClient.GetSmartCollections();

                    foreach (var uc in checkCats)
                    {
                        if (uc == null) continue;


                        try
                        {

                            string tag = uc.Replace(" - ", "-").ToLower();

                            if (!existingColls.Exists(cc => cc.Title == uc))
                            {
                                Program.LogIt(Program.LogType.Info, "Try create collection = " + uc, log);
                                if(uc.Trim()==string.Empty)
                                {
                                    Program.LogIt(Program.LogType.Error, "Error create empty collection ", log);
                                    continue;
                                }
                                string sres = await shClient.CreateSmartCollection(uc, tag);

                                if (sres != "")
                                {
                                    Program.LogIt(Program.LogType.Error, "Error create collection " + sres, log);
                                }
                            }
                            else
                            {
                                Program.LogIt(Program.LogType.Info, "Ignore create collection " + uc, log);
                            }

                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, "creating collections=" + ex.ToString(), log);
                            return;
                        }
                    }
                    #endregion
                }

              //  mains = mains.FindAll(c=>c.Info.sku=="D813-01" || c.Info.sku=="D813-02");
                //mains = mains.FindAll(c => c.Entities.Count>0);

                DateTimeOffset? theLastUpdatePublished = DateTime.Now.AddDays(-1) ;
                List<MainProductDirect> mainsUpdateVariants = new List<MainProductDirect>();

                 int threadsCnt = SSettings.ExportBigCommerceThreadCount;
                   int cnt = 0, shopUpdated=0, shopCreated=0, shopError=0;
                Parallel.ForEach(mains, new ParallelOptions() { MaxDegreeOfParallelism = threadsCnt },  prod =>
                {
                    // foreach(var prod in mains)
                    //{
                    try
                    {
                        cnt++;
                        var existsProd = mainsShopify.FirstOrDefault(c => c.Sku == prod.Info.sku);
                        if (existsProd != null)
                        {
                            existsProd.Processed = true;
                            if (existsProd.SyncDate > prod.Info.LastUpdateFull)
                            {
                                Program.LogIt(Program.LogType.Info, "Ignore update product due updates:" + prod.Info.sku, log);
                                
                                return;
                            }
                        }
                         
                        if (prod.Entities != null && prod.Entities.Count > 0)
                        {
                            mainsUpdateVariants.Add(prod);
                        }

                        string ProdName = String.IsNullOrEmpty(prod.Info.ProductNameCustom) ? Utils.CreateProductName4Export(prod) : prod.Info.ProductNameCustom;
                       
                          
                        if (existsProd == null)
                        {

                            Program.LogIt(Program.LogType.Info, "Try create prod:" + prod.Info.ComplexSku + " price:" +   prod.Info.priceInfo.FirstOrDefault().itemPrice  + "   " + cnt + " of " + mains.Count, log);

                          var res =  shClient.CreateProduct(prod).Result;
 
                            if (res.Result != "")
                            {
                                Program.LogIt(Program.LogType.Error, "Error create product:" + res.Result, log);
                                db.ShopifyProductCustomerInsert(SSettings.AshleyCustomer, prod.Info.sku, null, DateTime.Now,null,prod.Info.ComplexSku,res.Result);
                            }

                            if (res.Data != null)
                            {
                                Program.LogIt(Program.LogType.Info, "Created product id:" +(long) res.Data, log);
                                lock(log)
                                {
                                    db.ShopifyProductCustomerInsert(SSettings.AshleyCustomer, prod.Info.sku, (long)res.Data, DateTime.Now,res.ProductUrl,prod.Info.ComplexSku);
                                    shopCreated++;
                                }
                                
                            }

                        }
                        else
                        {

                            Program.LogIt(Program.LogType.Info, "Try update prod:" + prod.Info.ComplexSku + " price:" + prod.Info.priceInfo.FirstOrDefault().itemPrice + "   " + cnt + " of " + mains.Count, log);

                            try
                            {
                                var delete = shClient.ProductDelete(existsProd.SyncId).Result;
                            }
                            catch (Exception exs)
                            { 
                                if(exs.ToString().Contains("(404 Not Found)"))
                                {
                                      Program.LogIt(Program.LogType.Error, "Product"+existsProd.ComplexSku+" for update not found id=" +existsProd.SyncId, log);
                                }else
                                {
                                    throw exs;
                                }
                            }

                            var res =  shClient.CreateProduct(prod).Result;
 
                            shopUpdated++;
                            
                           if (res.Result != "")
                            {
                                Program.LogIt(Program.LogType.Error, "Error update product:" + res.Result, log);
                                db.ShopifyProductCustomerInsert(SSettings.AshleyCustomer, prod.Info.sku, null, DateTime.Now,null,prod.Info.ComplexSku,res.Result);
                            }

                            if (res.Data != null)
                            {
                                Program.LogIt(Program.LogType.Error, "Updated product id:" +(long) res.Data, log);
                                lock(log)
                                {
                                    db.ShopifyProductCustomerUpdateOrInsert(SSettings.AshleyCustomer, prod.Info.sku, (long)res.Data, DateTime.Now,res.ProductUrl,prod.Info.ComplexSku);
                                    shopCreated++;
                                }
                                
                            }
                        }

                    }
                    catch (Exception ex)
                    {
                        shopError++;
                        Program.LogIt(Program.LogType.Error,  prod.Info.sku+ " " + ex.ToString(), log);
                    }
                //}foreach
                });//foreach Parallel

                #region UpdateVariants
                Program.LogIt(Program.LogType.Info, "Start upload variants",log);
             

               mainsShopify = db.ShopifyGetProductsCustomer(SSettings.AshleyCustomer);

                 int cntVar = 0;
                Parallel.ForEach(mainsUpdateVariants, new ParallelOptions() { MaxDegreeOfParallelism = threadsCnt },  prod =>
                {
                    cntVar++;
                    if (prod.Entities != null && prod.Entities.Count > 0)
                    {
                        try
                        {
                            var existsProd = mainsShopify.FirstOrDefault(c => c.Sku == prod.Info.sku);
                            var prodShVariants = shClient.GetVariants(existsProd.SyncId).Result;
                            var prodSh  = shClient.GetProduct(existsProd.SyncId).Result;

                             
                            var vars4Delete = new List<ShopifySharp.ProductVariant>();
                            vars4Delete.AddRange(prodShVariants);

                            //prodShVariants.length> mainProdDirect.Entities) for delete
                           
                            foreach(var variant in prod.Entities)
                            {

                                var prodVar = mainsShopify.FirstOrDefault(c => c.ComplexSku == variant.ComplexSku);
                                string ProdName = String.IsNullOrEmpty(variant.ProductNameCustom) ? Utils.CreateProductName4ExportDirect(variant) : variant.ProductNameCustom;

                                var foundVariant =prodShVariants.FirstOrDefault(cc => cc.SKU == variant.ComplexSku);
                                if (foundVariant != null)
                                {

                                    vars4Delete.Remove(foundVariant);
                                    // if (variant.sku == mainProdDirect.Info.ComplexSku)
                                    //foundVariant.Title = ProdName;
                                    //foundVariant.Price = (decimal)variant.priceInfo.FirstOrDefault().itemPrice;
                                    //foundVariant.Weight = Convert.ToDecimal(variant.standardShippingWeight);
                                    //foundVariant.Option1 = ProdName;
                                    // mainProdDirect.OptionSelected

                                    var variantProd= mainsShopify.FirstOrDefault(cc => cc.ComplexSku == foundVariant.SKU);

                                    var prodShVariant  = shClient.GetProduct(variantProd.SyncId).Result;

                                    foundVariant.Metafields = new ShopifySharp.MetaField[]
                                    {
                                        new ShopifySharp.MetaField() { Key = "variant_url", Namespace = "custom", Value = prodVar.Url },
                                        new ShopifySharp.MetaField() { Key = "variant_option_value", Namespace = "custom", Value = ProdName },
                                        new ShopifySharp.MetaField() { Key = "variant_swatch_image", Namespace = "custom", Value =  prodShVariant.Images.FirstOrDefault().Src }
                                    };

                                    //var image = variant.image.Substring(variant.image.LastIndexOf('/'));

                                    //var imageSh = prodSh.Images.FirstOrDefault(i => i.Src.Contains(image));
                                    //if (imageSh != null)
                                    //{
                                        //foundVariant.ImageId = prodShVariant.Images.FirstOrDefault().Id;
                                    //}
                                      foundVariant.InventoryQuantity = null;//DUE BUG
                                    Program.LogIt(Program.LogType.Info, "Try update variant prod="+prod.Info.sku+" variant="+foundVariant.SKU+" "+cntVar+" of "+mainsUpdateVariants.Count,log);
                                    var variantupdated = shClient.UpdateVariant(foundVariant).Result;
                                    Program.LogIt(Program.LogType.Info, "Update variant prod="+prod.Info.sku+" variant="+foundVariant.SKU,log);

                                    _ = db.ShopifyVariantProductUpdateOrInsert(new FurnitureDatabase.Model.ShopifyVariant()
                                    {
                                        Id =   Guid.NewGuid(),
                                        SyncId = existsProd.SyncId,
                                        SyncProdId = variantProd.SyncId,
                                        SyncVariantId = variantupdated.Id.Value

                                    }).Result;

                                }
                                else
                                {

                                      var mainShopVariant = mainsShopify.FirstOrDefault(cc => cc.Sku == variant.sku);

                                    var newVariant = new ShopifySharp.ProductVariant()
                                    {
                                        Title = ProdName,
                                        Price = (decimal)variant.priceInfo.FirstOrDefault().itemPrice,
                                        //CompareAtPrice=compareAtPrice,
                                        Option1 = ProdName,
                                        SKU = variant.ComplexSku,
                                        InventoryManagement = "shopify",
                                        Barcode = variant.upc,
                                        Weight = Convert.ToDecimal(variant.standardShippingWeight),
                                        WeightUnit = "lb",
                                        Metafields = new ShopifySharp.MetaField[] {
                                            new ShopifySharp.MetaField() { Key = "variant_url", Namespace = "custom", Value = mainShopVariant.Url },
                                            new ShopifySharp.MetaField() { Key = "variant_option_value", Namespace = "custom", Value = ProdName },
                                            new ShopifySharp.MetaField() { Key = "variant_swatch_image", Namespace = "custom", Value = mainShopVariant.Url }
                                        }
                                    };
                                    newVariant.InventoryQuantity = null;//DUE BUG
                                    Program.LogIt(Program.LogType.Info, "Try Create Variant prod="+prod.Info.sku+" variant="+newVariant.SKU,log);
                                    var variantupdated = shClient.CreateVariant(mainShopVariant.SyncId, newVariant).Result;
                                    Program.LogIt(Program.LogType.Info, "Create Variant prod="+prod.Info.sku+" variant="+newVariant.SKU,log);
                              
                                     var variantProd= mainsShopify.FirstOrDefault(cc => cc.ComplexSku == foundVariant.SKU);
                                    _ = db.ShopifyVariantProductUpdateOrInsert(new FurnitureDatabase.Model.ShopifyVariant()
                                    {
                                        Id = Guid.NewGuid(),
                                        SyncId = mainShopVariant.SyncId,
                                        SyncProdId = variantProd.SyncId,
                                        SyncVariantId = variantupdated.Id.Value

                                    }).Result;
                                }
                            }

                            foreach (var varDel in vars4Delete)
                            {
                                if (prod.Info.ComplexSku!=varDel.SKU)
                                {
                                    if (shClient.DeleteVariant(existsProd.SyncId, varDel.Id.Value).Result)
                                    {
                                         Program.LogIt(Program.LogType.Info, "Delete Variant prod="+prod.Info.sku+" variant="+varDel.SKU,log);
                                    }
                                }
                            }

                        }
                        catch (Exception ex)
                        {
                            shopError++;
                            Program.LogIt(Program.LogType.Error, prod.Info.sku + " " + ex.ToString(), log);
                        }
                    }
                });//foreach Parallel


                #endregion


                //delete unproccessed products


                //var unproccessed = mainsShopify.FindAll(c => c.Processed == false);
                //cnt = 0;
                //foreach(var unprod in unproccessed)
                //{
                //    try
                //    {
                       
                //      await  shClient.ProductDelete(unprod.SyncId);
                //        Program.LogIt(Program.LogType.Info,  unprod.Sku+ " unproccessed deleted shopify. "+cnt+" of "+unproccessed.Count, log);
                //     var resDelete = await  db.ProductDeleteShopify(unprod.Sku,SSettings.AshleyCustomer);
                //        if (resDelete > 0)
                //        {
                //            Program.LogIt(Program.LogType.Info, unprod.Sku + " unproccessed deleted in db.", log);
                //        }else
                //        {
                //            Program.LogIt(Program.LogType.Info, unprod.Sku + " unproccessed not found in db for delete.", log);
                //        }

                //        cnt++;
                //    }
                //    catch (Exception ex)
                //    {
                //        string err = ex.ToString();
                //        if (err.Contains("(404 Not Found)"))
                //        {
                //            var resDelete = await db.ProductDeleteShopify(unprod.Sku, SSettings.AshleyCustomer);
                //            if (resDelete > 0)
                //            {
                //                Program.LogIt(Program.LogType.Info, unprod.Sku + "excep unproccessed deleted in db.", log);
                //            }
                //            else
                //            {
                //                Program.LogIt(Program.LogType.Info, unprod.Sku + "excep unproccessed not found in db for delete.", log);
                //            }
                //        }
                //        shopError++;
                //        Program.LogIt(Program.LogType.Error,  unprod.Sku+ " " +err, log);
                //    }
                //}




                 notifyLog.AddNotify(notifyLog.ShopifyProductsUpdated,shopUpdated);
 
                 notifyLog.AddNotify(notifyLog.ShopifyProductsCreated,shopCreated);
  
                 notifyLog.AddNotify(notifyLog.ShopifyProductsError,shopError);


                 Program.LogIt(Program.LogType.Info, "Finished Export to shopify",log);
                  

                return;

       
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), log);
                return;
            }

        }

         


         public async Task ExportToBigCommerceV3Customer()
          {
             string log = "ExportToBigCommerceV3Customer";
            try
            {
                new ImportProducts(notifyLog).AutoMapCustomCategoryCustomer();

                DeleteDiscontinuedProductsCustomer();

                SyncBrandsBigCommerce(SSettings.AshleyCustomer);

                var bigCats = SyncCategoryBigCommerceCustomer();

                if (bigCats == null)
                {
                    Program.LogIt(Program.LogType.Error, "ExportToBigCommerce Can't find categories", log);
                    return;
                }
                 

                var db = new FurnitureDatabase.FDatabase();
                Program.LogIt(Program.LogType.Info, "Start GetProductsDirectDateAvailableCustomer", log);
                var mains = db.GetProductsDirectDateAvailableCustomer(SSettings.AshleyCustomer,SSettings.IgnoreSkusExport,checkDateAvail:false);// SSettings.IgnoreCategoriesExport
                 
            
                Program.LogIt(Program.LogType.Info, "End GetProductsDirectDateAvailable", log);
               
                Program.LogIt(Program.LogType.Info, "Start FillSingleProduct", log);
                mains = new GroupProducts().FillSingleProduct(mains, ready4Export: false, SSettings.IgnoreCategoriesExport);
                 Program.LogIt(Program.LogType.Info, "End FillSingleProduct", log);  

                Program.LogIt(Program.LogType.Info, "Start GroupByAll2All", log);
                mains = new GroupProducts().GroupByAll2All(mains);

                Program.LogIt(Program.LogType.Info, "End GroupByAll2All", log);
               
              //  mains = mains.FindAll(c => c.Info.ComplexSku == "70200/17/66" || c.Info.ComplexSku == "70200/16/67" );
 
                //mains = mains.FindAll(c => c.Info.sku == "A3000045" || c.Info.sku == "A3000144" || c.Info.sku == "A3000145" || c.Info.sku == "A3000146");
                //mains = mains.FindAll(c => c.Info.sku == "7500118" || c.Info.sku == "7500418"
                //|| c.Info.sku == "7500918" || c.Info.sku == "7500218" || c.Info.sku == "7500518"
                //|| c.Info.sku == "7500718" || c.Info.sku == "7500818"
                //);

                //mains = mains.FindAll(cc => cc.Info.SyncError != null);

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause,
                      new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, log);
                     })
                    );

                int? ChannelId = null;

                if(!String.IsNullOrEmpty( SSettings.BigCommmerceChannel))
                {
                    try
                    {
                        ChannelResponse channelResponse = bcapi.ChannelGetAll();
                        if(channelResponse.data==null)
                        {
                              Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found", log);
                              return;
                        }

                        var channel = channelResponse.data.FirstOrDefault(c => c.name == SSettings.BigCommmerceChannel);

                        if(channel==null)
                        {
                              Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found", log);
                              return;
                        }

                        ChannelId = channel.id;

                    }catch(Exception )
                    {
                         Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found", log);
                        return;
                   
                    }

                }


                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                var bigBrands = bcapi.BrandGetAll().data.ToList();

                var state = db.GetState(SSettings.AshleyCustomer);

                //var rDetectLeftRight = new Regex("(-(?<side>[LR])\\d-[SI])|(-\\d(?<side>[LR])-[SI])");

                //var testing = new[] {  "5900538","EB2120-156","EB2120-157","Q721003K","B446/65/21/26/46/91","T891/2(2)","P802/838/835" };

                //List<MainProductDirect> tempMains = new List<MainProductDirect>();

                //foreach (var test in testing)
                //{
                //    var obj = mains.FirstOrDefault(t => t.Info.sku == test || t.Entities.Exists(tt => tt.sku == test));
                //    if (obj != null)
                //    {
                //        tempMains.Add(obj);
                //    }
                //}
                //mains = tempMains;


                int cnt = -1;  
                var mainsCount = mains.Count;
                if (state.LastBigCommerceUploadSku != null)
                {
                    foreach (var main in mains)
                    {
                        cnt++;
                        if (main.Info.ComplexSku == state.LastBigCommerceUploadSku)
                        {
                            state.LastBigCommerceUploadSku = null;
                            break;
                        }
                    }
                }

                if (mains.Count > cnt && cnt != -1)
                {
                    mains.RemoveRange(0, cnt);
                }

                var FirstLevel = true;// true;
                 int cntThreads = SSettings.ExportBigCommerceThreadCount;
                if (FirstLevel)
                {
                   
                    Parallel.ForEach(mains, new ParallelOptions() { MaxDegreeOfParallelism = cntThreads }, main =>
                     {
                         cnt++;

                     TooManyRequests:

                         try
                         {
                             Program.LogIt(Program.LogType.Info, "\t\t\t\t" + cnt + " of " + mainsCount, log);

                             if(main.Info.Sync2BCdate!=null && main.Info.LastUpdateFull<main.Info.Sync2BCdate)
                             {
                                 return;
                             }


                             var locDb = new FurnitureDatabase.FDatabase();

                             Product prod = new Product();

                             Program.LogIt(Program.LogType.Info, "Try Save " + main.Info.sku, log);

                             var ProductReturn1 = AddProductOrUpdateV3Customer(bcapi, bigCategories, main, bigBrands,ChannelId);

                             Program.LogIt(Program.LogType.Info, "Saved " + main.Info.sku + " Left:"
                                 + bcapi.LastJsonRequest?.xRateLimitRequestsLeft + " Quota:"
                                 + bcapi.LastJsonRequest?.xRateLimitRequestsQuota + " TimeResetMs:"
                                 + bcapi.LastJsonRequest?.xRateLimitTimeResetMs + " TimeWindowMs:"
                                 + bcapi.LastJsonRequest?.xRateLimitTimeWindowMs);

                             _ = locDb.StateLastBigCommerceUploadUpdateCustomer(main.Info.ComplexSku, ProductReturn1.id,false,SSettings.AshleyCustomer).Result;
                         }
                         catch (Exception ex)
                         {

                             Program.LogIt(Program.LogType.Error, "sku:" + main.Info.sku + "  " + ex.ToString(), log);

                             try { 
                             if (ex.Message.Length > 600)
                             {
                                 db.StateLastBigCommerceUploadUpdateErrorCustomer(main.Info.sku, ex.Message.Substring(0, 599),SSettings.AshleyCustomer).Wait();
                             }
                             else
                             {
                                 db.StateLastBigCommerceUploadUpdateErrorCustomer(main.Info.sku, ex.Message, SSettings.AshleyCustomer).Wait();
                             }
                             }catch(Exception )
                             {
                                Program.LogIt(Program.LogType.Error, "Exception with db  pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", log);
                                System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                             }

                             if (ex.ToString().Contains("Too Many Requests."))
                             {
                                 Program.LogIt(Program.LogType.Info, "pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", log);
                                 System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                                 goto TooManyRequests;
                             }

                    //workingSku
                }

                     });//foreach 

                }

              
            cnt = 0; 
            Parallel.ForEach(mains, new ParallelOptions() { MaxDegreeOfParallelism =cntThreads }, main =>
            {  
                cnt++;

                TooManyRequests:

                try
                { 
                    Program.LogIt(Program.LogType.Info, "Update Variants\t\t\t\t" + cnt + " of " + mainsCount,log + "variants");

                    var locDb = new FurnitureDatabase.FDatabase();

                    Program.LogIt(Program.LogType.Info, "Saved " + main.Info.sku+" Left:"
                        +bcapi.LastJsonRequest?.xRateLimitRequestsLeft+" Quota:"
                        +bcapi.LastJsonRequest?.xRateLimitRequestsQuota + " TimeResetMs:" 
                        +bcapi.LastJsonRequest?.xRateLimitTimeResetMs + " TimeWindowMs:" 
                        +bcapi.LastJsonRequest?.xRateLimitTimeWindowMs );

                  
                    if(main.Info.Sync2BC==null)
                    {
                         Program.LogIt(Program.LogType.Error, "" + main.Info.ComplexSku+" no Sync2BC",log + "variants");
                        return;
                    }

                    //if ( main.Info.LastUpdateFull < main.Info.Sync2BCdate)
                    //{
                    //    return;
                    //}

                    ProductReturn ProductReturn1 = new ProductReturn();
                    ProductReturn1.id = main.Info.Sync2BC.Value;
                    ProductReturn1.sku = main.Info.ComplexSku;
                    


                    if (main.Entities != null && main.Entities.Count > 0)
                    {
                            var ArrayOptionsOriginal = bcapi.OptionsGetByProduct(ProductReturn1.id);
                            var OptionOriginal = ArrayOptionsOriginal.data.FirstOrDefault(nn => nn.display_name == "Color" || 
                            nn.display_name =="Right/Left" || 
                            nn.display_name =="Left/Right" 
                            );

                            if (OptionOriginal != null)
                            {
                                bcapi.OptionsDeleteById(ProductReturn1.id, OptionOriginal);
                            }

                        if (main.OptionSelected == "Colors")
                        {
                         
                          CreateOrUpdateColorOptionsV3(bcapi, main, ProductReturn1,null);
                        }
                        else
                        if (main.OptionSelected == "Options")
                        {
                              CreateOrUpdateColorOptionsV3(bcapi, main, ProductReturn1,null);
                        
                          
                        }else
                        if (main.OptionSelected.Contains("Left/Right"))
                        {
                              CreateOrUpdateColorOptionsV3(bcapi, main, ProductReturn1,new string[] { "Left Arm", "Right Arm" });
                             
                         
                        }else
                        if (main.OptionSelected.Contains("Right/Left"))
                        {
                              CreateOrUpdateColorOptionsV3(bcapi, main, ProductReturn1,new string[] {  "Right Arm","Left Arm" });
                        }

                        //Left/Right-Colors

                    }
                    else //delete options and variants
                    {
                        var ArrayOptionsOriginal = bcapi.OptionsGetByProduct(ProductReturn1.id);

                        if (ArrayOptionsOriginal != null)
                        {
                            foreach (var opt in ArrayOptionsOriginal.data)
                            {
                                bcapi.OptionsDeleteById(ProductReturn1.id, opt);
                            }
                        }

                          var variantArrayResponse = bcapi.VariantsGetAll(ProductReturn1.id);
                          if(variantArrayResponse!=null)
                          {
                            foreach (var v in variantArrayResponse.data)
                            {
                                if (v.sku != ProductReturn1.sku)
                                {
                                    bcapi.VariantsDelete(v);
                                }
                            }
                        }


                    }

                    
                }
                catch (Exception ex)
                {
                  
                    Program.LogIt(Program.LogType.Error,"sku:"+main.Info.sku+"  " + ex.ToString(), log + "variants");

                   
                    if (ex.Message.Length>600)
                    {
                        db.StateLastBigCommerceUploadUpdateErrorCustomer(main.Info.sku, ex.Message.Substring(0,599),SSettings.AshleyCustomer).Wait();
                    }else
                    {
                        db.StateLastBigCommerceUploadUpdateErrorCustomer(main.Info.sku, ex.Message,SSettings.AshleyCustomer).Wait();
                    }

                    if (ex.ToString().Contains("Too Many Requests."))
                    {
                        Program.LogIt(Program.LogType.Info, "pause="+ SSettings.ExportBigCommercePause/1000+" sec",log);
                        System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                        goto TooManyRequests;
                    }

                    //workingSku
                }

            });//foreach 



            await db.StateLastBigCommerceUploadUpdate2NULL(SSettings.AshleyCustomer);
            Program.LogIt(Program.LogType.Info, "ExportToBigCommerce Finished.", log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), log);
                return;
            }

        }

        

        public async Task ExportToBigCommerceV3(bool  imagesAndVariants=true)
          {
            DateTime Start = DateTime.Now;
               var FirstLevel = true;//true 
             string log = "BigCom";
            try
            {
                 Program.LogIt(Program.LogType.Info, "ExportToBigCommerceV3 Start", log);
                if (FirstLevel)
                {
                    new ImportProducts(notifyLog).AutoMapCustomCategory();

                    SyncBrandsBigCommerce();

                    var bigCats = SyncCategoryBigCommerce();

                    if (bigCats == null)
                    {
                        Program.LogIt(Program.LogType.Error, "ExportToBigCommerce Can't find categories", log);
                        return;
                    }
                }

                var db = new FurnitureDatabase.FDatabase();
                Program.LogIt(Program.LogType.Info, "Start GetProductsDirectDateAvailable", log);
                var mains = db.GetProductsDirectDateAvailable(IgnoreSkus: SSettings.IgnoreSkusExport, 
                   ignoreCategories:SSettings.IgnoreCategoriesExport,
                   ignoreSeries:SSettings.IgnoreSeriesExport,
                   checkDateAvail:false);// SSettings.IgnoreCategoriesExport
                 

            
                Program.LogIt(Program.LogType.Info, "End GetProductsDirectDateAvailable", log);
               
                Program.LogIt(Program.LogType.Info, "Start FillSingleProduct", log);
                mains = new GroupProducts().FillSingleProduct(mains, ready4Export: false, SSettings.IgnoreCategoriesExport,SSettings.IgnoreSeriesExport);
                 Program.LogIt(Program.LogType.Info, "End FillSingleProduct", log);  

                Program.LogIt(Program.LogType.Info, "Start GroupByAll2All", log);
                StringBuilder errors = new StringBuilder();
                mains = new GroupProducts().GroupByAll2All(mains,true,errors);
                Program.LogIt(Program.LogType.Info, "End GroupByAll2All", log);

                if(errors.Length > 0)
                {
                  Program.LogIt(Program.LogType.Error, errors.ToString(), log);
                }    



                 Program.LogIt(Program.LogType.Info, "Begin compare prods name", log);
                Dictionary<string, int> dicProdNames = new Dictionary<string, int>(); 
                for(int i=0;i<mains.Count;i++)
                {
                    string prodName= String.IsNullOrEmpty( mains[i].Info.ProductNameCustom)?Utils.CreateProductName4Export( mains[i]): mains[i].Info.ProductNameCustom;
                    
                    if( dicProdNames.ContainsKey( prodName ))
                    {
                        prodName += (" "+mains[i].Info.ComplexSku);
                        mains[i].Info.IsDuplicatedName = true;
                        Program.LogIt(Program.LogType.Info, "Duplicated name:"+prodName, log);
                     
                    }else
                    {
                        dicProdNames.Add(prodName, i);
                    }

                    mains[i].Info.ProductName = prodName;
                }
                Program.LogIt(Program.LogType.Info, "End compare prods name", log);

                if (SSettings.TestMode)
                {
                    // mains = mains.FindAll(c => c.Entities.Count>0);
                  //  mains = mains.Where(cc => cc.Info.sku == "CST-106377").Take(2).ToList();

                    // mains = mains.Where(p => p.Info.ComplexSku.StartsWith("10006/16/46/65/08")).ToList();
                    //bigCategories = bigCategories.FindAll(cc => cc.custom_url.url.Contains("LivingRoom/Sectionals/Stationary")).ToList();

                    //|| c.Info.sku == "7500918" || c.Info.sku == "7500218" || c.Info.sku == "7500518"
                    //|| c.Info.sku == "7500718" || c.Info.sku == "7500818"
                    //);where sku='CST-100206' or sku='CST-100205'
                    //  mains = mains.FindAll(cc => cc.Info.sku.StartsWith("CST-100206") || cc.Info.sku.StartsWith("CST-100205"));

                    // mains = mains.FindAll(cc => cc.Info.sku.StartsWith("PKG000037"));

                    // string[] checkIt = new string[] {"CST-224031Q", "CST-802439", "CST-224451Q-S5", "CST-650354-S2", "CST-224401KW-S5", "CST-609540LRP", "CST-500500", "CST-301301", "CST-600002", "CST-602304P", "CST-509731-S2", "CST-509881-S3", "CST-800901-S3", "CST-609542", "CST-609543", "CST-609543P", "CST-602562P", "CST-350132F", "CST-224463", "CST-224405", "CST-224451Q", "CST-224401KE-S5", "CST-224401KW-S4", "CST-130006", "CST-215961Q", "CST-215961Q-S4", "CST-215961Q-S5", "CST-215964", "CST-223391KE", "CST-223391KE-S5", "CST-223391KW", "CST-223391KW-S4", "CST-223391KW-S5", "CST-223392", "CST-223394"," CST-224031KE-S4"," CST-222721KE-S4"," CST-603394P-S2"};

                    // mains = mains.FindAll(cc =>checkIt.Contains(cc.Info.sku));
                     //  mains = mains.FindAll(cc => cc.Info.sku.StartsWith("CST-"));
                    //  mains = mains.FindAll(cc => cc.Info.sku.StartsWith("CST-224491KW"));
                }

                DeleteDiscontinuedProductsV3(mains);

          

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause,
                      new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, log);
                     })
                    );

                int? ChannelId = null;

                if(!String.IsNullOrEmpty( SSettings.BigCommmerceChannel))
                {
                    try
                    {
                        ChannelResponse channelResponse = bcapi.ChannelGetAll();
                        if(channelResponse.data==null)
                        {
                              Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found", log);
                              return;
                        }

                        var channel = channelResponse.data.FirstOrDefault(c => c.name == SSettings.BigCommmerceChannel);

                        if(channel==null)
                        {
                             notifyLog.AddNotify(notifyLog.ChannelNotFound, SSettings.BigCommmerceChannel);
                              Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found", log);
                              return;
                        }

                        ChannelId = channel.id;

                    }catch(Exception ex)
                    {
                          notifyLog.AddNotify(notifyLog.ChannelNotFound, SSettings.BigCommmerceChannel);
                        Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found\r\n"+ex.ToString(), log);
                        return;
                   
                    }

                }


                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                var bigBrands = bcapi.BrandGetAll().data.ToList();

                var state = db.GetState(SSettings.AshleyCustomer);

                //var rDetectLeftRight = new Regex("(-(?<side>[LR])\\d-[SI])|(-\\d(?<side>[LR])-[SI])");

                //var testing = new[] {  "5900538","EB2120-156","EB2120-157","Q721003K","B446/65/21/26/46/91","T891/2(2)","P802/838/835" };

                //List<MainProductDirect> tempMains = new List<MainProductDirect>();

                //foreach (var test in testing)
                //{
                //    var obj = mains.FirstOrDefault(t => t.Info.sku == test || t.Entities.Exists(tt => tt.sku == test));
                //    if (obj != null)
                //    {
                //        tempMains.Add(obj);
                //    }
                //}
                //mains = tempMains;


                int cnt = -1;  
                var mainsCount = mains.Count;
                if (state.LastBigCommerceUploadSku != null)
                {
                    foreach (var main in mains)
                    {
                        cnt++;
                        if (main.Info.ComplexSku == state.LastBigCommerceUploadSku)
                        {
                            state.LastBigCommerceUploadSku = null;
                            break;
                        }
                    }
                }

                if (mains.Count > cnt && cnt != -1)
                {
                    mains.RemoveRange(0, cnt);
                }

                notifyLog.AddNotify(notifyLog.SkippedExportToBigcommerce, cnt);
                int productsRealUpdated = 0;

                int productsCoasterUpdated = 0;
                int productsCoasterInserted = 0;
           
                 int cntThreads = SSettings.ExportBigCommerceThreadCount;
                int newAddedProducts = 0;
                    object locker = new object();
                if (FirstLevel)
                {
                    Parallel.ForEach(mains, new ParallelOptions() { MaxDegreeOfParallelism = cntThreads }, main =>
                     {
                         cnt++;

                     TooManyRequests:

                         try
                         {
                             Program.LogIt(Program.LogType.Info, main.Info.sku+ "\t\t\t\t" + cnt + " of " + mainsCount, log);

                             if(main.Info.Sync2BCdate!=null && main.Info.LastUpdateFull<main.Info.Sync2BCdate)
                             {
                                 return;
                             }


                             var locDb = new FurnitureDatabase.FDatabase();

                             Product prod = new Product();

                             Program.LogIt(Program.LogType.Info, "Try Save " + main.Info.sku, log);

                             var ProductReturn1 = AddProductOrUpdateV3(bcapi, bigCategories, main, bigBrands,ChannelId,imagesAndVariants);
                             
                             if(main.Info.IsDuplicatedName)
                             {
                                  db.StateLastBigCommerceUploadUpdateError(main.Info.sku, "HttpStatus:409 The product name is a duplicate.Service.").Wait();
                             }

                             lock (locker)
                             {
                                 if (main.Info.sku.StartsWith("CST-"))
                                 {
                                     productsCoasterUpdated++;
                                 }

                                 productsRealUpdated++;
                                 if(ProductReturn1.IsNew)
                                 {
                                     newAddedProducts++;
                                     if (main.Info.sku.StartsWith("CST-"))
                                     {
                                         productsCoasterInserted++;
                                     }
                                 }
                             }

                             Program.LogIt(Program.LogType.Info, "Saved " + main.Info.sku + " Left:"
                                 + bcapi.LastJsonRequest?.xRateLimitRequestsLeft + " Quota:"
                                 + bcapi.LastJsonRequest?.xRateLimitRequestsQuota + " TimeResetMs:"
                                 + bcapi.LastJsonRequest?.xRateLimitTimeResetMs + " TimeWindowMs:"
                                 + bcapi.LastJsonRequest?.xRateLimitTimeWindowMs);

                             _ = locDb.StateLastBigCommerceUploadUpdate(main.Info.ComplexSku, ProductReturn1.id).Result;
                         }
                         catch (Exception ex)
                         {

                             Program.LogIt(Program.LogType.Error, "sku:" + main.Info.sku + "  " + ex.ToString(), log);


                             if (ex.Message.Length > 600)
                             {
                                 db.StateLastBigCommerceUploadUpdateError(main.Info.sku, ex.Message.Substring(0, 599)).Wait();
                             }
                             else
                             {
                                 db.StateLastBigCommerceUploadUpdateError(main.Info.sku, ex.Message).Wait();
                             }

                             if (ex.ToString().Contains("Too Many Requests."))
                             {
                                 Program.LogIt(Program.LogType.Info, "pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", log);
                                 System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                                 goto TooManyRequests;
                             }

                    //workingSku
                }

                     });//foreach 
                }

                
                notifyLog.AddNotify(notifyLog.CoasterAPIProductsInserted, productsCoasterInserted);
                notifyLog.AddNotify(notifyLog.CoasterAPIProductsUpdated, productsCoasterUpdated);
                notifyLog.AddNotify(notifyLog.ProductsRealUpdated, productsRealUpdated);
                notifyLog.AddNotify(notifyLog.NewAddedProducts, newAddedProducts);
                

                cnt = 0;
           var variantProductRealUpdated = 0;
                if (imagesAndVariants)
                {
                    Parallel.ForEach(mains, new ParallelOptions() { MaxDegreeOfParallelism = cntThreads }, main =>
                     {
                         cnt++;

                     TooManyRequests:

                         try
                         {
                             Program.LogIt(Program.LogType.Info, "Update Variants\t\t\t\t" + cnt + " of " + mainsCount, log + "variants");

                             var locDb = new FurnitureDatabase.FDatabase();

                             Program.LogIt(Program.LogType.Info, "Try variants for " + main.Info.sku + " Left:"
                                 + bcapi.LastJsonRequest?.xRateLimitRequestsLeft + " Quota:"
                                 + bcapi.LastJsonRequest?.xRateLimitRequestsQuota + " TimeResetMs:"
                                 + bcapi.LastJsonRequest?.xRateLimitTimeResetMs + " TimeWindowMs:"
                                 + bcapi.LastJsonRequest?.xRateLimitTimeWindowMs);


                             if (main.Info.Sync2BC == null)
                             {
                                 Program.LogIt(Program.LogType.Error, "" + main.Info.ComplexSku + " no Sync2BC", log + "variants");
                                 return;
                             }

                             if (main.Info.LastUpdateFull < main.Info.Sync2BCdate)
                             {
                                 return;
                             }

                             ProductReturn ProductReturn1 = new ProductReturn();
                             ProductReturn1.id = main.Info.Sync2BC.Value;
                             ProductReturn1.sku = main.Info.ComplexSku;


                             if (main.Entities != null && main.Entities.Count > 0)
                             {
                                 var ArrayOptionsOriginal = bcapi.OptionsGetByProduct(ProductReturn1.id);
                                 var OptionOriginal = ArrayOptionsOriginal.data.FirstOrDefault(nn => nn.display_name == "Colors" ||
                                 nn.display_name == "Right/Left" || nn.display_name == "Options" ||
                                 nn.display_name == "Left/Right"
                                 );

                                 if (OptionOriginal != null)
                                 {
                                     bcapi.OptionsDeleteById(ProductReturn1.id, OptionOriginal);
                                 }
                                 try
                                 {
                                     if (main.OptionSelected == "Colors")
                                     {
                                         CreateOrUpdateColorOptionsV3(bcapi, main, ProductReturn1, null);
                                     }
                                     else
                                     if (main.OptionSelected == "Options")
                                     {
                                         CreateOrUpdateColorOptionsV3(bcapi, main, ProductReturn1, null);


                                     }
                                     else
                                     if (main.OptionSelected.Contains("Left/Right"))
                                     {
                                         CreateOrUpdateColorOptionsV3(bcapi, main, ProductReturn1, new string[] { "Left Arm", "Right Arm" });


                                     }
                                     else
                                     if (main.OptionSelected.Contains("Right/Left"))
                                     {
                                         CreateOrUpdateColorOptionsV3(bcapi, main, ProductReturn1, new string[] { "Right Arm", "Left Arm" });
                                     }
                                 }
                                 catch (Exception exx)
                                 {


                                     Program.LogIt(Program.LogType.Error, "sku:" + main.Info.sku + "  " + exx.ToString(), log + "variants");

                                     if (exx.ToString().Contains("Too Many Requests."))
                                     {
                                         Program.LogIt(Program.LogType.Info, "pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", log);
                                         System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                                         goto TooManyRequests;
                                     }

                            #region DeleteOptions
                            var variants = bcapi.VariantsGetAll(ProductReturn1.id);
                                     var optionsRes = bcapi.OptionsGetByProduct(ProductReturn1.id);

                                     if (variants != null && variants.data != null)
                                     {
                                         foreach (var v in variants.data)
                                         {
                                             if (v.sku != ProductReturn1.sku)
                                             {
                                                 bcapi.VariantsDelete(v);
                                                 Program.LogIt(Program.LogType.Info, "Ex VariantDelete=" + v.sku + " sku=" + ProductReturn1.sku, log + "variants");
                                             }
                                         }
                                     }

                                     if (optionsRes != null && optionsRes.data != null)
                                     {
                                         foreach (var o in optionsRes.data)
                                         {
                                             bcapi.OptionsDeleteById(ProductReturn1.id, o);
                                             Program.LogIt(Program.LogType.Info, "Ex OptionDelete=" + o.name + " sku=" + ProductReturn1.sku, log + "variants");
                                         }
                                     }
                            #endregion

                        }

                                 variantProductRealUpdated++;
                        //Left/Right-Colors

                    }
                             else //delete options and variants
                    {
                                 bool deletedOptionsOrVariant = false;

                                 var ArrayOptionsOriginal = bcapi.OptionsGetByProduct(ProductReturn1.id);

                                 if (ArrayOptionsOriginal != null)
                                 {
                                     foreach (var opt in ArrayOptionsOriginal.data)
                                     {
                                         bcapi.OptionsDeleteById(ProductReturn1.id, opt);
                                         deletedOptionsOrVariant = true;
                                     }
                                 }

                                 var variantArrayResponse = bcapi.VariantsGetAll(ProductReturn1.id);
                                 if (variantArrayResponse != null)
                                 {
                                     foreach (var v in variantArrayResponse.data)
                                     {
                                         if (v.sku != ProductReturn1.sku)
                                         {
                                             bcapi.VariantsDelete(v);
                                             deletedOptionsOrVariant = true;
                                         }
                                     }
                                 }

                                 if (deletedOptionsOrVariant)
                                 {
                                     variantProductRealUpdated++;
                                 }



                             }


                         }
                         catch (Exception ex)
                         {

                             Program.LogIt(Program.LogType.Error, "sku:" + main.Info.sku + "  " + ex.ToString(), log + "variants");


                             if (ex.Message.Length > 600)
                             {
                                 db.StateLastBigCommerceUploadUpdateError(main.Info.sku, ex.Message.Substring(0, 599)).Wait();
                             }
                             else
                             {
                                 db.StateLastBigCommerceUploadUpdateError(main.Info.sku, ex.Message).Wait();
                             }

                             if (ex.ToString().Contains("Too Many Requests."))
                             {
                                 Program.LogIt(Program.LogType.Info, "pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", log);
                                 System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                                 goto TooManyRequests;
                             }

                    //workingSku
                }

                     });//foreach 
                }
            notifyLog.AddNotify(notifyLog.VariantProductRealUpdated, variantProductRealUpdated+" time:"+Math.Round((DateTime.Now-Start).TotalMinutes,2)+" minutes" );


            await db.StateLastBigCommerceUploadUpdate2NULL(SSettings.AshleyCustomer);
            Program.LogIt(Program.LogType.Info, "ExportToBigCommerce Finished.", log);

             var stats = await db.GetErrorStatistics();

            notifyLog.AddNotify("-------------------------","--------Database statistics--------");

            foreach (var stat in stats)
            {
               notifyLog.AddNotify(stat.Key,stat.Value);
            }

            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), log);
                return;
            }

        }

        public void ExportToBigCommerceVariantsV3()
        {
            string log = "BigComVariants";
            try
            {
                Program.LogIt(Program.LogType.Info, "ExportToBigCommerceV3 Start", log);

                var db = new FurnitureDatabase.FDatabase();
                Program.LogIt(Program.LogType.Info, "Start GetProductsDirectDateAvailable", log);
                var mains = db.GetProductsDirectDateAvailable(IgnoreSkus: SSettings.IgnoreSkusExport,
                   ignoreCategories: SSettings.IgnoreCategoriesExport,
                   ignoreSeries: SSettings.IgnoreSeriesExport,
                   checkDateAvail: false);// SSettings.IgnoreCategoriesExport


                Program.LogIt(Program.LogType.Info, "End GetProductsDirectDateAvailable", log);

                Program.LogIt(Program.LogType.Info, "Start FillSingleProduct", log);
                mains = new GroupProducts().FillSingleProduct(mains, ready4Export: false, SSettings.IgnoreCategoriesExport, SSettings.IgnoreSeriesExport);
                Program.LogIt(Program.LogType.Info, "End FillSingleProduct", log);

                Program.LogIt(Program.LogType.Info, "Start GroupByAll2All", log);
                mains = new GroupProducts().GroupByAll2All(mains);

                Program.LogIt(Program.LogType.Info, "End GroupByAll2All", log);


                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken, SSettings.ExportBigCommercePause,
                      new Action(() =>
                      {
                          Program.LogIt(Program.LogType.Info, "Pause Req:" + SSettings.ExportBigCommercePause + " Threads:" + SSettings.ExportBigCommerceThreadCount, log);
                      })
                    );

                int? ChannelId = null;

                if (!String.IsNullOrEmpty(SSettings.BigCommmerceChannel))
                {
                    try
                    {
                        ChannelResponse channelResponse = bcapi.ChannelGetAll();
                        if (channelResponse.data == null)
                        {
                            Program.LogIt(Program.LogType.Error, "Channel " + SSettings.BigCommmerceChannel + " not found", log);
                            return;
                        }

                        var channel = channelResponse.data.FirstOrDefault(c => c.name == SSettings.BigCommmerceChannel);

                        if (channel == null)
                        {
                            Program.LogIt(Program.LogType.Error, "Channel " + SSettings.BigCommmerceChannel + " not found", log);
                            return;
                        }

                        ChannelId = channel.id;

                    }
                    catch (Exception )
                    {
                        Program.LogIt(Program.LogType.Error, "Channel " + SSettings.BigCommmerceChannel + " not found", log);
                        return;

                    }

                }


                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                var bigBrands = bcapi.BrandGetAll().data.ToList();


                int cnt = -1;
                var mainsCount = mains.Count;
                int cntThreads = SSettings.ExportBigCommerceThreadCount;

                cnt = 0;
                Parallel.ForEach(mains, new ParallelOptions() { MaxDegreeOfParallelism = cntThreads }, main =>
                 {
                     cnt++;

                 TooManyRequests:

                     try
                     {
                         Program.LogIt(Program.LogType.Info, "Update Variants\t\t\t\t" + cnt + " of " + mainsCount, log);

                         var locDb = new FurnitureDatabase.FDatabase();

                         Program.LogIt(Program.LogType.Info, "Saved " + main.Info.sku + " Left:"
                            + bcapi.LastJsonRequest?.xRateLimitRequestsLeft + " Quota:"
                            + bcapi.LastJsonRequest?.xRateLimitRequestsQuota + " TimeResetMs:"
                            + bcapi.LastJsonRequest?.xRateLimitTimeResetMs + " TimeWindowMs:"
                            + bcapi.LastJsonRequest?.xRateLimitTimeWindowMs);


                         if (main.Info.Sync2BC == null)
                         {
                             Program.LogIt(Program.LogType.Error, "" + main.Info.ComplexSku + " no Sync2BC", log);
                             return;
                         }

                         ProductReturn ProductReturn1 = new ProductReturn();
                         ProductReturn1.id = main.Info.Sync2BC.Value;
                         ProductReturn1.sku = main.Info.ComplexSku;



                         if (main.Entities != null && main.Entities.Count > 0)
                         {
                             var ArrayOptionsOriginal = bcapi.OptionsGetByProduct(ProductReturn1.id);
                             var OptionOriginal = ArrayOptionsOriginal.data.FirstOrDefault(nn => nn.display_name == "Color" ||
                             nn.display_name == "Right/Left" ||
                             nn.display_name == "Left/Right"
                             );

                             if (OptionOriginal != null)
                             {
                                 bcapi.OptionsDeleteById(ProductReturn1.id, OptionOriginal);
                             }

                             if (main.OptionSelected == "Colors")
                             {

                                 CreateOrUpdateColorOptionsV3(bcapi, main, ProductReturn1, null);
                             }
                             else
                            if (main.OptionSelected == "Options")
                             {
                                 CreateOrUpdateColorOptionsV3(bcapi, main, ProductReturn1, null);


                             }
                             else
                            if (main.OptionSelected.Contains("Left/Right"))
                             {
                                 CreateOrUpdateColorOptionsV3(bcapi, main, ProductReturn1, new string[] { "Left Arm", "Right Arm" });


                             }
                             else
                            if (main.OptionSelected.Contains("Right/Left"))
                             {
                                 CreateOrUpdateColorOptionsV3(bcapi, main, ProductReturn1, new string[] { "Right Arm", "Left Arm" });
                             }

                            //Left/Right-Colors

                        }
                         else //delete options and variants
                        {
                             var ArrayOptionsOriginal = bcapi.OptionsGetByProduct(ProductReturn1.id);

                             if (ArrayOptionsOriginal != null)
                             {
                                 foreach (var opt in ArrayOptionsOriginal.data)
                                 {
                                     bcapi.OptionsDeleteById(ProductReturn1.id, opt);
                                 }
                             }

                             var variantArrayResponse = bcapi.VariantsGetAll(ProductReturn1.id);
                             if (variantArrayResponse != null)
                             {
                                 foreach (var v in variantArrayResponse.data)
                                 {
                                     if (v.sku != ProductReturn1.sku)
                                     {
                                         bcapi.VariantsDelete(v);
                                     }
                                 }
                             }


                         }


                     }
                     catch (Exception ex)
                     {

                         Program.LogIt(Program.LogType.Error, "sku:" + main.Info.sku + "  " + ex.ToString(), log);

                         if (ex.ToString().Contains("Too Many Requests."))
                         {
                             Program.LogIt(Program.LogType.Info, "pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", log);
                             System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                             goto TooManyRequests;
                         }

                        //workingSku
                    }

                 });//foreach 

                Program.LogIt(Program.LogType.Info, "ExportToBigCommerceVariants Finished.", log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), log);
                return;
            }

        }

         public async Task ExportAuditImages(bool justReport=true)
          {
             string log = "ExportAuditImages";
            try
            {
             
                 
                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId,
                    SSettings.BigCommmerceAccessToken,
                    SSettings.ExportBigCommercePause,
                     new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, log);
                     })
                    );

                var locDb = new FurnitureDatabase.FDatabase();
           
                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                 //var bigCategories = bcapi.CategoryGetAll().data.Where(c=>c.custom_url.url=="/bedroom/kids-bedroom-sets/twin/").ToList();
                var bigBrands = bcapi.BrandGetAll().data.ToList();
                int catsAmount = 0;

                //var dbproducts=locDb.GetProductDataAllDirect();

                var db = new FurnitureDatabase.FDatabase();
                Program.LogIt(Program.LogType.Info, "Start GetProductsDirectDateAvailable", log);
                var mains = db.GetProductsDirectDateAvailable(IgnoreSkus: SSettings.IgnoreSkusExport, 
                   ignoreCategories:SSettings.IgnoreCategoriesExport,
                   ignoreSeries:SSettings.IgnoreSeriesExport,
                   checkDateAvail:false);// SSettings.IgnoreCategoriesExport
                 

            
                Program.LogIt(Program.LogType.Info, "End GetProductsDirectDateAvailable", log);
               
                Program.LogIt(Program.LogType.Info, "Start FillSingleProduct", log);
                mains = new GroupProducts().FillSingleProduct(mains, ready4Export: false, SSettings.IgnoreCategoriesExport,SSettings.IgnoreSeriesExport);
                 Program.LogIt(Program.LogType.Info, "End FillSingleProduct", log);  

                Program.LogIt(Program.LogType.Info, "Start GroupByAll2All", log);
                mains = new GroupProducts().GroupByAll2All(mains);
                Program.LogIt(Program.LogType.Info, "End GroupByAll2All", log);

                 Program.LogIt(Program.LogType.Info, "Begin compare prods name", log);
                Dictionary<string, int> dicProdNames = new Dictionary<string, int>(); 
                for(int i=0;i<mains.Count;i++)
                {
                    string prodName= String.IsNullOrEmpty( mains[i].Info.ProductNameCustom)?Utils.CreateProductName4Export( mains[i]): mains[i].Info.ProductNameCustom;
                    
                    if( dicProdNames.ContainsKey( prodName ))
                    {
                        prodName += (" "+mains[i].Info.ComplexSku);
                        mains[i].Info.IsDuplicatedName = true;
                        Program.LogIt(Program.LogType.Info, "Duplicated name:"+prodName, log);

                    }else
                    {
                        dicProdNames.Add(prodName, i);
                    }

                    mains[i].Info.ProductName = prodName;
                }
                Program.LogIt(Program.LogType.Info, "End compare prods name", log);



               // dbproducts = dbproducts.Where(p => p.Sku.StartsWith("10006/16/46/65/08")).ToList();
               //bigCategories = bigCategories.FindAll(cc => cc.custom_url.url.Contains("LivingRoom/Sectionals/Stationary")).ToList();
               
                 
               // bigCategories = bigCategories.FindAll(cc => cc.custom_url.url == "/living-room/sectionals/stationary/");

                int PageN = 0;

                foreach (var cat in bigCategories)
                {
                    catsAmount++;
                    int page = PageN;
                    ProductReturnByCategoryResponse prodResult = null;
                    do
                    {
                        try
                        {
                            prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);
                             
                            page++;

  
                            var products = prodResult.data;
                            string sinfo = " of " + prodResult.meta.pagination.total_pages;
                            sinfo += " cat:" + catsAmount;
                            sinfo += " of " + bigCategories.Count + " ";
                            sinfo += cat.custom_url==null?"no custom url":cat.custom_url.url;
                            if(cat.custom_url==null) sinfo += "  " + cat.name;
                            Program.LogIt(Program.LogType.Info, "p:" + page + sinfo ,  log);
                            int threadsCnt = SSettings.ExportBigCommerceThreadCount;
                            Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = threadsCnt }, async ProdExist =>
                            {
                                try
                                {

                                    if (GlobalIgnore(ProdExist.sku))
                                    {
                                        Program.LogIt(Program.LogType.Info, ProdExist.sku + " skip " + cat.name, log);
                                        return;
                                    }

                                    var ProdDBExist = mains.FirstOrDefault(p => p.Info.ComplexSku == ProdExist.sku);

                                    if (ProdDBExist != null)
                                    {

                                         HashSet<Image> images4remove = new HashSet<Image>();

                                        foreach (var im in ProdExist.images)
                                        {
                                            images4remove.Add(im);
                                        }


                                        foreach (var im in ProdDBExist.Info.imageSet)
                                        {
                                            if (im.Length < 13) continue; //fixed for https://pict

                                            string imurl = Utils.UrlWellFormed(im);


                                            string sFileName = im.Substring(im.LastIndexOf('/'));
                                            string[] remove = { ".JPG", ".JPEG", ".jpg", ".jpeg", ".png", ".PNG" };
                                            foreach (string item in remove)
                                            {
                                                if (sFileName.EndsWith(item))
                                                {
                                                    sFileName = sFileName.Substring(0, sFileName.LastIndexOf(item));
                                                    break;
                                                }
                                            }

                                            if (!ProdExist.sku.StartsWith("CST"))
                                            {
                                                sFileName += "__";//ashley
                                            }

                                            var pim = ProdExist.images.FirstOrDefault(mm => mm.image_file.Contains(sFileName));
                                            if (pim != null)
                                            {

                                               images4remove.Remove(pim);
                                                continue;
                                            }
                                        }

                                        bool setupThumb = false;
                                        foreach (var im in images4remove)
                                        {
                                            try
                                            {
                                                if (!justReport)
                                                {
                                                    

                                                    bcapi.ProductImageDelete(im);
                                                    if(im.is_thumbnail)
                                                    {
                                                       var prodexistFull =  bcapi.ProductGetById(ProdExist.id);
                                                        if (prodexistFull.images != null)
                                                        {

                                                            var firstImage = prodexistFull.images.FirstOrDefault(ii=>ii.is_thumbnail==false);
                                                            if (firstImage != null)
                                                            {
                                                                firstImage.is_thumbnail = true;
                                                                bcapi.ProductImageUpdate(firstImage);
                                                                setupThumb = true;
                                                                Program.LogIt(Program.LogType.Info, ProdExist.sku + " image thumb set=" + firstImage.url_standard+"\r\nurl="+ProdExist.custom_url.url, "ImageThumbSet");
                                                            }
                                                        }
                                                    }
                                                    
                                                    Program.LogIt(Program.LogType.Info, ProdExist.sku + " imagedelete=" + im.url_standard+"\r\nurl="+ProdExist.custom_url.url+"\r\nthumb="+im.is_thumbnail, "ImageDelete");
                                                }
                                                else
                                                {
                                                     if(im.is_thumbnail)
                                                    {
                                                       var prodexistFull =  bcapi.ProductGetById(ProdExist.id);
                                                        if (prodexistFull.images != null)
                                                        {
                                                            var firstImage = prodexistFull.images.FirstOrDefault(ii=>ii.is_thumbnail==false);
                                                            if (firstImage != null)
                                                            {
                                                                   firstImage.is_thumbnail = true;
                                                                setupThumb = true;

                                                               // bcapi.ProductImageUpdate(firstImage);
                                                                Program.LogIt(Program.LogType.Info, ProdExist.sku + " image thumb set=" + firstImage.url_standard+"\r\nurl="+ProdExist.custom_url.url, "FakeImageThumbSet");
                                                            }
                                                        }
                                                    }

                                                    Program.LogIt(Program.LogType.Info, ProdExist.sku + " fakeimagedelete=" + im.url_standard+"\r\nurl="+ProdExist.custom_url.url+"\r\nthumb="+im.is_thumbnail, "FakeImageDelete");
                                                }
                                            }
                                            catch (Exception exx)
                                            {
                                                Program.LogIt(Program.LogType.Error, ProdExist.sku + " image=" + im.image_file + "\r\n" + exx.ToString(), "ImageDelete");
                                            }
                                        }


                                        if(!setupThumb)
                                        {
                                             try
                                            {
                                            if (ProdExist.images!=null && ProdExist.images.FirstOrDefault(ii => ii.is_thumbnail == true) == null)
                                            {
                                                var prodexistFull = bcapi.ProductGetById(ProdExist.id);
                                                if (prodexistFull.images != null && prodexistFull.images.FirstOrDefault(ii => ii.is_thumbnail == true)==null )
                                                {
                                                    var firstImage = prodexistFull.images.FirstOrDefault(ii => ii.is_thumbnail == false);
                                                    if (firstImage != null)
                                                    {
                                                        firstImage.is_thumbnail = true;
                                                            if (!justReport)
                                                            {
                                                                bcapi.ProductImageUpdate(firstImage);
                                                                Program.LogIt(Program.LogType.Info, ProdExist.sku + " image globalthumb set=" + firstImage.url_standard + "\r\nurl=" + ProdExist.custom_url.url, "ImageThumbSet");
                                                            }
                                                            else
                                                            {
                                                                 Program.LogIt(Program.LogType.Info, ProdExist.sku + " image globalthumb set=" + firstImage.url_standard + "\r\nurl=" + ProdExist.custom_url.url, "FakeImageThumbSet");
                                                            }
                                                        
                                                    }
                                                }
                                            }
                                              }
                                            catch (Exception exx)
                                            {
                                                Program.LogIt(Program.LogType.Error, ProdExist.sku +  "\r\n" + exx.ToString(), "ImageThumbSet");
                                            }
                                        }

                                    }
                                    else
                                    {
                                            Program.LogIt(Program.LogType.Error, ProdExist.sku +" not found in database",log);
                                    }

 
                                }
                                catch (Exception exx)
                                {
                                    Program.LogIt(Program.LogType.Error, ProdExist.sku + "  " + exx.ToString(), log);
                                }

                            });

                            if (prodResult.meta.pagination.total_pages == 0) break;
                        }catch(Exception ex1)
                        {
                              Program.LogIt(Program.LogType.Error,"page:"+ page + "  " + ex1.ToString(), log);
                            continue;
                        }

                    } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);

                }

                   Program.LogIt(Program.LogType.Info, "ExportAuditImages finished.", log);
            }
            catch(Exception ex)
            { 
                 Program.LogIt(Program.LogType.Error, ex.ToString(), log);
            }
        }


         public async Task ExportSetThumbImages()
          {
             string log = "ImageThumbSet";
            try
            { 
                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId,
                    SSettings.BigCommmerceAccessToken,
                    SSettings.ExportBigCommercePause,
                     new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, log);
                     })
                    );

                var locDb = new FurnitureDatabase.FDatabase();
           
                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                 //var bigCategories = bcapi.CategoryGetAll().data.Where(c=>c.custom_url.url=="/bedroom/kids-bedroom-sets/twin/").ToList();
               
                int catsAmount = 0;

                //var dbproducts=locDb.GetProductDataAllDirect();

                var db = new FurnitureDatabase.FDatabase();
               
            
                int PageN = 0;

                foreach (var cat in bigCategories)
                {
                    catsAmount++;
                    int page = PageN;
                    ProductReturnByCategoryResponse prodResult = null;
                    do
                    {
                        try
                        {
                            prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);
                             
                            page++;

  
                            var products = prodResult.data;
                            string sinfo = " of " + prodResult.meta.pagination.total_pages;
                            sinfo += " cat:" + catsAmount;
                            sinfo += " of " + bigCategories.Count + " ";
                            sinfo += cat.custom_url==null?"no custom url":cat.custom_url.url;
                            if(cat.custom_url==null) sinfo += "  " + cat.name;
                            Program.LogIt(Program.LogType.Info, "p:" + page + sinfo ,  log);
                            int threadsCnt = SSettings.ExportBigCommerceThreadCount;
                            Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = threadsCnt }, async ProdExist =>
                            {
                                try
                                {

                                    if (GlobalIgnore(ProdExist.sku))
                                    {
                                        Program.LogIt(Program.LogType.Info, ProdExist.sku + " skip " + cat.name, log);
                                        return;
                                    }

                                    Program.LogIt(Program.LogType.Info,ProdExist.sku + " thumbCheck", log);
                                              
                                    if (ProdExist.images != null && ProdExist.images.FirstOrDefault(pp => pp.is_thumbnail == true) == null)
                                    {

                                        var im = ProdExist.images.FirstOrDefault();
                                        if (im != null)
                                        {
                                            im.is_thumbnail = true;
                                            var prodexistFull = bcapi.ProductGetById(ProdExist.id);
                                            if (prodexistFull.images != null)
                                            {
                                                var firstImage = prodexistFull.images.FirstOrDefault(ii => ii.is_thumbnail == false);
                                                if (firstImage != null)
                                                {
                                                    firstImage.is_thumbnail = true;
                                                    bcapi.ProductImageUpdate(firstImage);

                                                    Program.LogIt(Program.LogType.Info, ProdExist.sku + " ImageThumbset=" + firstImage.url_standard + "\r\nurl=" + ProdExist.custom_url.url,log);
                                                } 
                                            }
                                        }

                                    }
 
                                }
                                catch (Exception exx)
                                {
                                    Program.LogIt(Program.LogType.Error, ProdExist.sku + "  " + exx.ToString(), log);
                                }

                            });

                            if (prodResult.meta.pagination.total_pages == 0) break;
                        }catch(Exception ex1)
                        {
                              Program.LogIt(Program.LogType.Error,"page:"+ page + "  " + ex1.ToString(), log);
                            continue;
                        }

                    } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);

                }

                   Program.LogIt(Program.LogType.Info, "ThumbSet finished.", log);
            }
            catch(Exception ex)
            { 
                 Program.LogIt(Program.LogType.Error, ex.ToString(), log);
            }
        }

         public async Task ExportSetProductSize()
          {
             string log = "ExportSetSize";
            try
            { 
                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId,
                    SSettings.BigCommmerceAccessToken,
                    SSettings.ExportBigCommercePause,
                     new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, log);
                     })
                    );

                var locDb = new FurnitureDatabase.FDatabase();
           
                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                 //var bigCategories = bcapi.CategoryGetAll().data.Where(c=>c.custom_url.url=="/bedroom/kids-bedroom-sets/twin/").ToList();
               
                int catsAmount = 0;

                //var dbproducts=locDb.GetProductDataAllDirect();


                var db = new FurnitureDatabase.FDatabase();

                 var mains = db.GetProductsDirectDateAvailable(IgnoreSkus: SSettings.IgnoreSkusExport, 
                   ignoreCategories:SSettings.IgnoreCategoriesExport,
                   ignoreSeries:SSettings.IgnoreSeriesExport,
                   checkDateAvail:false);// SSettings.IgnoreCategoriesExpor

            
                int PageN = 0;

                foreach (var cat in bigCategories)
                {
                    catsAmount++;
                    int page = PageN;
                    ProductReturnByCategoryResponse prodResult = null;
                    do
                    {
                        try
                        {
                            prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);
                             
                            page++;

  
                            var products = prodResult.data;
                            string sinfo = " of " + prodResult.meta.pagination.total_pages;
                            sinfo += " cat:" + catsAmount;
                            sinfo += " of " + bigCategories.Count + " ";
                            sinfo += cat.custom_url==null?"no custom url":cat.custom_url.url;
                            if(cat.custom_url==null) sinfo += "  " + cat.name;
                            Program.LogIt(Program.LogType.Info, "p:" + page + sinfo ,  log);
                            int threadsCnt = SSettings.ExportBigCommerceThreadCount;
                            Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = threadsCnt }, async ProdExist =>
                            {
                                try
                                {

                                    if (GlobalIgnore(ProdExist.sku))
                                    {
                                        Program.LogIt(Program.LogType.Info, ProdExist.sku + " skip " + cat.name, log);
                                        return;
                                    }

                                    Program.LogIt(Program.LogType.Info,ProdExist.sku + " SizeCheck", log);
                                              
                                   if( ProdExist.width == 0 || ProdExist.height==0|| ProdExist.depth==0 )
                                    {
                                        var proddic = mains.FirstOrDefault(c => c.Info.ComplexSku == ProdExist.sku);
                                        if(proddic!= null )
                                        {
                                            ProdExist.width = proddic.Info.standardCartonWidth;
                                            ProdExist.height = proddic.Info.standardCartonHeight;
                                            ProdExist.depth = proddic.Info.standardCartonDepth;
                                            if( ProdExist.width == 0 || ProdExist.height==0|| ProdExist.depth==0 )
                                            {
                                                 Program.LogIt(Program.LogType.Info,ProdExist.sku + " SizeCheck", log+"-nosize");
                                            }
                                        }else
                                        {
                                            Program.LogIt(Program.LogType.Info,ProdExist.sku + " SizeCheck NoProduct", log+"-nosize");
                                        }
                                        
                                    }

 
                                }
                                catch (Exception exx)
                                {
                                    Program.LogIt(Program.LogType.Error, ProdExist.sku + "  " + exx.ToString(), log);
                                }

                            });

                            if (prodResult.meta.pagination.total_pages == 0) break;
                        }catch(Exception ex1)
                        {
                              Program.LogIt(Program.LogType.Error,"page:"+ page + "  " + ex1.ToString(), log);
                            continue;
                        }

                    } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);

                }

                   Program.LogIt(Program.LogType.Info, "ProductSize check  finished.", log);
            }
            catch(Exception ex)
            { 
                 Program.LogIt(Program.LogType.Error, ex.ToString(), log);
            }
        }

        /// <summary>
        /// Берутся товары из бигкоммерс по категориям.
        ///Игнорируются ebay товары с 12 цифр sku.
        ///Проверяются:
        ///1) еcли нет в нашей базе данных, 
        ///то удаляются в бигкоммерсе.
        ///2)Если есть, но статус не Current или New, то удаляются в бигкоммерсе.
        ///3) Проверяются через ashley direct, если есть проблемы с получением, то удаляются в бигкоммерсе.
        ///  и из базы данных тоже.
        ///Также проверяются варианты.
        ///Так же есть возможность не удалять, а только в логи записать, какие проблемные продукты.
        /// </summary>
        /// <param name="justReport"></param>
        /// <returns></returns>
        public async Task ExportAuditProducts(bool justReport=true)
          {
            var start = DateTime.Now;
             string sfx = "ExportAuditProducts";
            try
            {
                var imports = new ImportProducts(notifyLog);
                AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(
                    SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                       SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                     SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, 
                     SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse);
                CoasterAPI.CoasterApiClient apiCost = new CoasterAPI.CoasterApiClient(SSettings.CoasterBaseUrl, SSettings.CoasterKeyCode);

            //    var result = api.GetProductBySkuApi("30501S7").Result;
            //    var res = api.GetProductDetailsDirectWithJson("30501S7");
            //}

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId,
                    SSettings.BigCommmerceAccessToken,
                    SSettings.ExportBigCommercePause,
                     new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, sfx);
                     })
                    );

                var locDb = new FurnitureDatabase.FDatabase();
           
                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                 //var bigCategories = bcapi.CategoryGetAll().data.Where(c=>c.custom_url.url=="/bedroom/kids-bedroom-sets/twin/").ToList();
                var bigBrands = bcapi.BrandGetAll().data.ToList();
                int catsAmount = 0;

                var dbproducts=locDb.GetProductDataAllDirect();

               // dbproducts = dbproducts.Where(p => p.Sku.StartsWith("10006/16/46/65/08")).ToList();
               //bigCategories = bigCategories.FindAll(cc => cc.custom_url.url.Contains("LivingRoom/Sectionals/Stationary")).ToList();
               
                var coasterList = await apiCost.GetProductsAll();
                foreach(var pc in coasterList)
                {
                    Program.LogItRaw(Program.LogType.Info, "\"CST-" + pc.ProductNumber + "\",\"" + pc.IsDiscontinued+"\"\r\n", "LoadedCoasterAudit.csv");
                    
                }


               // bigCategories = bigCategories.FindAll(cc => cc.custom_url.url == "/living-room/sectionals/stationary/");

                int PageN = 0;
                ConcurrentList<string> discontinuedSkus = new ConcurrentList<string>();

                foreach (var cat in bigCategories)
                {
                    catsAmount++;
                    int page = PageN;
                    ProductReturnByCategoryResponse prodResult = null;
                    do
                    {
                        try
                        {
                            prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);
                            
                          //  prodResult.data = prodResult.data.ToList().FindAll(pp => pp.sku.Contains("CST-")).ToArray();

                            page++;

                           // if (prodResult.data.Length == 0) continue;

                            var products = prodResult.data;
                            string sinfo = " of " + prodResult.meta.pagination.total_pages;
                            sinfo += " cat:" + catsAmount;
                            sinfo += " of " + bigCategories.Count + " ";
                            sinfo += cat.custom_url==null?"no custom url":cat.custom_url.url;
                            if(cat.custom_url==null) sinfo += "  " + cat.name;
                            Program.LogIt(Program.LogType.Info, "p:" + page + sinfo ,  sfx);
                            int threadsCnt = SSettings.ExportBigCommerceThreadCount;
                            Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = threadsCnt }, async prod =>
                            {
                                try
                                {

                                    if (GlobalIgnore(prod.sku))
                                    {
                                        Program.LogIt(Program.LogType.Info, prod.sku + " skip " + cat.name, sfx);
                                    }
                                    else
                                    {
                                        Product product = new Product();
                                        product.id = prod.id;

                                        FurnitureDatabase.Model.ProductImportedDTO dbProduct = null;

                                        dbProduct = dbproducts.FirstOrDefault(p => p.ComplexSku == prod.sku);

                                        if (dbProduct == null)
                                        {
                                            if (!justReport)
                                            {
                                                bcapi.ProductDelete(prod.id + "");
                                                Program.LogIt(Program.LogType.Info, prod.sku + " Not found Delete in " + cat.custom_url.url, sfx);
                                                discontinuedSkus.Add(prod.sku+":"+prod.id+":db");
                                            }else
                                            Program.LogIt(Program.LogType.Info, prod.sku + " Not found FakeDelete in " + cat.custom_url.url, sfx);

                                        }
                                        else if (dbProduct.Status != "C" /*&& dbProduct.Status != "N"*/)
                                        {
                                            if (!justReport)
                                            {
                                                bcapi.ProductDelete(prod.id + "");
                                                Program.LogIt(Program.LogType.Info,dbProduct.Sku+" csku:"+prod.sku + " Delete in BC:" + cat.custom_url.url + " status:" + dbProduct?.Status, sfx);
                                                discontinuedSkus.Add(prod.sku+":"+prod.id+":bc");
                                            }else
                                            Program.LogIt(Program.LogType.Info,dbProduct.Sku+" csku:"+prod.sku + " FakeDelete in BC:" + cat.custom_url.url + " status:" + dbProduct?.Status, sfx);
                                        }
                                        else
                                        {
                                            ProductDirectWithJson prodrequest = null;
                                            try
                                            {
                                                if (dbProduct.Sku.StartsWith("CST-"))
                                                {
                                                    string skucst = dbProduct.Sku.Substring(4);
                                                    //Program.LogIt(Program.LogType.Info, "CoasterAPI products loading start", logName);
                                                    var cProd = coasterList.FirstOrDefault(cp=>cp.ProductNumber==skucst);
                                                    prodrequest = new ProductDirectWithJson();
                                                    if(cProd!=null)
                                                    {
                                                        prodrequest.Product = new ProductDirect();
                                                        prodrequest.Product.statusCode=cProd.IsDiscontinued?"D":"C";
                                                        prodrequest.Product.sku = "CST-" + cProd.ProductNumber;
                                                    }else
                                                    {
                                                      //  if (prodrequest.Product == null)
                                                    }
                                                    
                                                }else
                                                {
                                                    prodrequest = api.GetProductDetailsDirectWithJson(dbProduct.Sku);

                                                }

                                            }catch(Exception )
                                            {
                                               Program.LogIt(Program.LogType.Error,dbProduct.Sku,"Prod-"+ sfx);
                                                return;
                                            }

                                            if (prodrequest.Product == null || prodrequest.Product.statusCode=="D" )
                                            {
                                                if (!justReport)
                                                {
                                                    FurnitureDatabase.FDatabase db1 = new FurnitureDatabase.FDatabase();

                                                    await db1.ProductDeleteFullDirectAndApi(dbProduct.Sku);
                                                    bcapi.ProductDelete(prod.id + "");
                                                     discontinuedSkus.Add(dbProduct.Sku+":"+prod.id+":api");
                                                    Program.LogIt(Program.LogType.Info, dbProduct?.Sku+" csku:"+prod.sku + " ashleynotfound1 Delete in " + cat.custom_url.url + " status:" + dbProduct?.Status, sfx);
                                                }else
                                                 Program.LogIt(Program.LogType.Info, dbProduct?.Sku+" csku:"+prod.sku + " ashleynotfound1 fakeDelete in " + cat.custom_url.url + " status:" + dbProduct?.Status, sfx);
                                            }
                                            else
                                            {
                                                    string sinfo1 = "Ignore " +dbProduct?.Sku;
                                                sinfo1 += " csku:" + prod.sku + "  ";
                                               sinfo1 +=catsAmount+ " of " + bigCategories.Count + " ";
                                              sinfo1 += cat.custom_url==null?"no custom url":cat.custom_url.url;
                                             if(cat.custom_url==null) sinfo1 += "  " + cat.name;
                                                Program.LogIt(Program.LogType.Info, sinfo1 , sfx);
                                            }
                                        }

                                        if (prod.variants.Length > 0)
                                        {
                                            foreach (var variant in prod.variants)
                                            {
                                                string sku = string.Empty;
                                                int index = variant.sku.IndexOf('[');
                                                if (index != -1)
                                                {
                                                    sku = variant.sku.Substring(0, index);
                                                }
                                                else
                                                {
                                                    continue;
                                                }

                                                dbProduct = dbproducts.FirstOrDefault(p => p.ComplexSku == sku);

                                                if (dbProduct == null)
                                                {
                                                    if (!justReport)
                                                    {
                                                        bcapi.VariantsDelete(variant);
                                                        Program.LogIt(Program.LogType.Info, variant.sku + " VariantNotFoundInDB Delete in " + cat.custom_url.url, sfx);
                                                        discontinuedSkus.Add(variant.sku+":v"+prod.id+":api");
                                                 
                                                    }else
                                                    Program.LogIt(Program.LogType.Info, variant.sku + " VariantNotFoundInDB FakeDelete in " + cat.custom_url.url, sfx);

                                                }
                                                else if (dbProduct.Status != "C"/* && dbProduct.Status != "N"*/)
                                                {
                                                    if (!justReport)
                                                    {
                                                        bcapi.VariantsDelete(variant);
                                                          Program.LogIt(Program.LogType.Info, variant.sku + " Variant Delete in " + cat.custom_url.url + " status:" + dbProduct?.Status, sfx);
                                                        discontinuedSkus.Add(variant.sku+":v"+prod.id+":api");
                                                    }else
                                                    Program.LogIt(Program.LogType.Info, variant.sku + " Variant FakeDelete in " + cat.custom_url.url + " status:" + dbProduct?.Status, sfx);
                                                }
                                                else
                                                {

                                                    ProductDirectWithJson prodrequest = null;
                                                    try
                                                    {

                                                        if (dbProduct.Sku.StartsWith("CST-"))
                                                        {
                                                            string skucst = dbProduct.Sku.Substring(4);
                                                            //Program.LogIt(Program.LogType.Info, "CoasterAPI products loading start", logName);
                                                            var cProd = coasterList.FirstOrDefault(cp => cp.ProductNumber ==  skucst);
                                                            prodrequest = new ProductDirectWithJson();
                                                            if (cProd != null)
                                                            {
                                                                prodrequest.Product = new ProductDirect();
                                                                prodrequest.Product.statusCode = cProd.IsDiscontinued?"D":"C";
                                                            }
                                                            else
                                                            {
                                                                //  if (prodrequest.Product == null)
                                                            }
                                                        }
                                                        else
                                                        {
                                                            prodrequest = api.GetProductDetailsDirectWithJson(dbProduct.Sku);
                                                        }
                                                    }
                                                    catch
                                                    {
                                                        prodrequest = new ProductDirectWithJson();
                                                    }

                                                   if (prodrequest.Product == null)
                                                    {
                                                        if (!justReport)
                                                        {
                                                            bcapi.VariantsDelete(variant);
                                                              Program.LogIt(Program.LogType.Info, "Variant "+dbProduct?.Sku + " csku:" + prod.sku + " ashleynotfound2 Delete in " + cat.custom_url.url + " status:" + dbProduct?.Status, sfx);
                                                              discontinuedSkus.Add(prod.sku+":v"+dbProduct?.Sku);
                                                        }else
                                                        Program.LogIt(Program.LogType.Info, "Variant "+dbProduct?.Sku + " csku:" + prod.sku + " ashleynotfound2 FakeDelete in " + cat.custom_url.url + " status:" + dbProduct?.Status, sfx);
                                                    }
                                                    else
                                                    {
                                                        Program.LogIt(Program.LogType.Info, "Variant Ignore " + variant.sku + "  " + cat.custom_url?.url, sfx);
                                                    }
                                                }

                                            }
                                        }



                                    }
                                }
                                catch (Exception exx)
                                {
                                    Program.LogIt(Program.LogType.Error, prod.sku + "  " + exx.ToString(), sfx);
                                }

                            });

                            if (prodResult.meta.pagination.total_pages == 0) break;
                        }catch(Exception ex1)
                        {
                              Program.LogIt(Program.LogType.Error,"page:"+ page + "  " + ex1.ToString(), sfx);
                            continue;
                        }

                    } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);

                }
                
                notifyLog.AddNotify(notifyLog.DiscontinuedProducts,"Time: "+(DateTime.Now-start).ToString("hh\\:mm\\:ss")+"\r\n"+String.Join("\r\n", discontinuedSkus));
                   Program.LogIt(Program.LogType.Info, "ExportAuditProducts finished.", sfx);
            }
            catch(Exception ex)
            { 
                 Program.LogIt(Program.LogType.Error, ex.ToString(), sfx);
            }

        }
        
        public async Task ExportDescriptionFixProducts()
          {
            try
            {
                string string4delete = "<b>Bargains and Buyouts on Eswin St in Greenhills, Cincinnati. Proudly serving the Tri-County, West Chester and Winton Woods areas in Cincinnati, OH areas since 2004.</b>";

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId,
                    SSettings.BigCommmerceAccessToken,
                    SSettings.ExportBigCommercePause,
                     new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, "");
                     })
                    );
                var locDb = new FurnitureDatabase.FDatabase();
                //

                
                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                var bigBrands = bcapi.BrandGetAll().data.ToList();
                int catsAmount = 0;
                foreach (var cat in bigCategories)
                {
                    catsAmount++;
                    int page = 0;
                    ProductReturnByCategoryResponse prodResult = null;
                    do
                    {

                        prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);
                        page++;
                        var products = prodResult.data;

                        Program.LogIt(Program.LogType.Info,"p:"+ page + " of " +  prodResult.meta.pagination.total_pages+" cat:"+catsAmount+" of "+bigCategories.Count, "");

                        Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = SSettings.ExportBigCommerceThreadCount }, prod =>
                        {
                        try
                        {

                            if (GlobalIgnore(prod.sku))
                            {
                                Program.LogIt(Program.LogType.Info, prod.sku + " skip " + cat.name, "DescriptionFix");
                            }
                            else
                            {

                               
                                    Product product = new Product();
                                    product.id = prod.id;

                                        if (prod.description.Contains(string4delete))
                                        {
                                            product.description = prod.description.Replace(string4delete, "");
                                            bcapi.ProductUpdate(product);
                                                Program.LogIt(Program.LogType.Info, prod.sku + " update in " + cat.name, "DescriptionFix");
                                        }else
                                        {
                                            Program.LogIt(Program.LogType.Info,"ignore "+ prod.sku  +"  " + cat.name, "DescriptionFixEmpty");
                                        }

                                   
                                }

                                
                            }
                            catch(Exception exx)
                            {
                                 Program.LogIt(Program.LogType.Error, prod.sku + "  " +exx.ToString(), "DescriptionFix");
                            }
                            

                        });
                        
                        if (prodResult.meta.pagination.total_pages == 0) break;

                    } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);

                }

                   Program.LogIt(Program.LogType.Info, "Finished fix description.", "DescriptionFix");
            }
            catch(Exception ex)
            { 
                 Program.LogIt(Program.LogType.Error, ex.ToString(), "DescriptionFix");
            }

        }
        public async Task ExportRenameProducts()
          {
            try
            {

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId,
                    SSettings.BigCommmerceAccessToken,
                    SSettings.ExportBigCommercePause,
                     new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, "rename");
                     })
                    );
                var locDb = new FurnitureDatabase.FDatabase();
                //

                var dbProds = locDb.GetGroupedProductsDirect("by3All", SSettings.IgnoreSkusExport, SSettings.IgnoreCategoriesExport);//.FindAll(mm=>mm.Info.seriesID== "19202" || mm.Info.seriesID== "24401");
                 dbProds = new GroupProducts().Convert(dbProds, ready4Export: false);

                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                var bigBrands = bcapi.BrandGetAll().data.ToList();
                int catsAmount = 0;
                foreach (var cat in bigCategories)
                {
                    catsAmount++;
                    int page = 0;
                    ProductReturnByCategoryResponse prodResult = null;
                    do
                    {

                        prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);
                        page++;
                        var products = prodResult.data;

                        Program.LogIt(Program.LogType.Info,"p:"+ page + " of " +  prodResult.meta.pagination.total_pages+" cat:"+catsAmount+" of "+bigCategories.Count, "rename");

                        Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = SSettings.ExportBigCommerceThreadCount }, prod =>
                        {
                        try
                        {

                            if (GlobalIgnore(prod.sku))
                            {
                                Program.LogIt(Program.LogType.Info, prod.sku + " skip " + cat.name, "rename");
                            }
                            else
                            {



                                var foundDBProd = dbProds.FirstOrDefault(c => c.Info.ComplexSku == prod.sku);
                                if (foundDBProd != null)
                                {

                                    Product product = new Product();
                                    product.id = prod.id;
                                    product.name = Utils.CreateProductName4Export(foundDBProd);
                                    product.custom_url = new Custom_Url() { url = "/"+Utils.CustomNameUrlFormed(product.name)+"/", is_customized = false };

                                        if (prod.name != product.name)
                                        {
                                            bcapi.ProductUpdate(product);
                                             Program.LogIt(Program.LogType.Info, prod.sku + " rename in " + cat.name, "rename");
                                        }else
                                        {
                                             Program.LogIt(Program.LogType.Info, prod.sku + " equal name " + cat.name, "rename");
                                        }

                                       
                                    }else
                                    {
                                         Program.LogIt(Program.LogType.Info, prod.sku + " skip not found  " + cat.name, "rename");
                                    }
                                }

                                
                            }
                            catch(Exception exx)
                            {
                                 Program.LogIt(Program.LogType.Error, prod.sku + "  " +exx.ToString(), "rename");
                            }
                            

                        });
                        
                        if (prodResult.meta.pagination.total_pages == 0) break;

                    } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);

                }

                   Program.LogIt(Program.LogType.Info, "Finished renaming.", "rename");
            }
            catch(Exception ex)
            { 
                 Program.LogIt(Program.LogType.Error, ex.ToString(), "rename");
            }

        }
     
        public void ExportUpdateOptionsSetDefault()
          {
            
            string log = "ExportUpdateOptionsSetDefault";
            DateTime start = DateTime.Now;
            try
            {

                 string [] exceptSkus = null;

                if (SSettings.ExceptDeleteProductSkusPath != string.Empty)
                {
                    Program.LogIt(Program.LogType.Info, "Loaded Except Skus:" + SSettings.ExceptDeleteProductSkusPath, log);

                    string skusText = System.IO.File.ReadAllText(SSettings.ExceptDeleteProductSkusPath);

                    exceptSkus = skusText.Split(new string[] { "\r\n" },StringSplitOptions.RemoveEmptyEntries);
                }


                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId,
                    SSettings.BigCommmerceAccessToken,
                    SSettings.ExportBigCommercePause,
                     new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, log);
                     })
                    );

                var bigCategories = bcapi.CategoryGetAll().data.ToList();
              
                int catsAmount = 0;
                foreach (var cat in bigCategories)
                {
                    catsAmount++;
                    int page = 0;
                    ProductReturnByCategoryResponse prodResult = null;
                    do
                    {

                        prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);
                        page++;
                        var products = prodResult.data;

                        Program.LogIt(Program.LogType.Info,"p:"+ page + " of " +  prodResult.meta.pagination.total_pages+" cat:"+catsAmount+" of "+bigCategories.Count, log);

                        List<string> list4Update = new List<string>();
                        List<OptionObjectUpdate> list4UpdateOps = new List<OptionObjectUpdate>();
                        List<string> list4Skip = new List<string>();
                        try
                        {
                        foreach (var prod in products)
                        {
                                if (exceptSkus != null && Array.IndexOf(exceptSkus, prod.sku) >= 0)
                                {
                                    list4Skip.Add(prod.sku);
                                }
                                else
                                {
                                     if (GlobalIgnore(prod.sku))
                                    {
                                          list4Skip.Add(prod.sku);
                                    }
                                    else
                                    {
                                        foreach( var option in prod.options)
                                        {
                                          var defaults=option.option_values.Where(c => c.is_default == true).ToList();
                                          if(defaults.Count>0)
                                          {
                                                break;
                                          }else
                                            {
                                                if (option.option_values != null)
                                                {
                                                    var firstOptionValue = option.option_values.FirstOrDefault();
                                                    list4UpdateOps.Add(new OptionObjectUpdate()
                                                    {
                                                        Prod = prod,
                                                        OptionId = option.id,
                                                        value_data = new OptionValue()
                                                        {
                                                            id = firstOptionValue.id,
                                                            is_default = true,
                                                            sort_order = firstOptionValue.sort_order
                                                        }
                                                    });
                                                }
                                            }
                                        }

                                        Program.LogIt(Program.LogType.Info, prod.sku + " review in " + cat.custom_url.url, log);
                                    }
                                }
                        }//);

                            //Program.LogIt(Program.LogType.Info, prod.sku + " skip " + cat.name, "deleted");
                            foreach (var prodOpt in list4UpdateOps)
                            {
                                try
                                {

                                    bcapi.OptionValuesUpdateProduct(prodOpt.Prod.id, prodOpt.OptionId, prodOpt.value_data);
                                    Program.LogIt(Program.LogType.Info, prodOpt.Prod.sku + " updated " + cat.custom_url.url, log);
                                }catch(Exception ex1)
                                {
                                  Program.LogIt(Program.LogType.Error,prodOpt.Prod.sku+" "+prodOpt.OptionId+" "+ex1.ToString(),log);
                                }
                            }
                             
                            Program.LogIt(Program.LogType.Info, " skip in " + cat.custom_url.url, log);
                         
                        }
                        catch (Exception exx)
                        {
                                Program.LogIt(Program.LogType.Error,exx.ToString(),log);
                        }
                         
                       
                        if (prodResult.meta.pagination.total_pages == 0) break;

                    } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);

                }

                   Program.LogIt(Program.LogType.Info, "Finished Changed Options."+Math.Round((DateTime.Now-start).TotalMinutes,2)+" minutes" , log);
            }
            catch(Exception ex)
            { 
                 Program.LogIt(Program.LogType.Error, ex.ToString(), log);
            }

        }

          public async Task ExportToDeleteCoasterProducts()
          {
            string log = "DeleteCoasterProducts";
            try
            {

                 string [] exceptSkus = null;

                if (SSettings.ExceptDeleteProductSkusPath != string.Empty)
                {
                    Program.LogIt(Program.LogType.Info, "Loaded Except Skus:" + SSettings.ExceptDeleteProductSkusPath, log);

                    string skusText = System.IO.File.ReadAllText(SSettings.ExceptDeleteProductSkusPath);

                    exceptSkus = skusText.Split(new string[] { "\r\n" },StringSplitOptions.RemoveEmptyEntries);
                }


                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId,
                    SSettings.BigCommmerceAccessToken,
                    SSettings.ExportBigCommercePause,
                     new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, log);
                     })
                    );

                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                int? ChannelId = null;

                if(!String.IsNullOrEmpty( SSettings.BigCommmerceChannel))
                {
                    try
                    {
                        ChannelResponse channelResponse = bcapi.ChannelGetAll();
                        if(channelResponse.data==null)
                        {
                              Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found", log);
                              return;
                        }

                        var channel = channelResponse.data.FirstOrDefault(c => c.name == SSettings.BigCommmerceChannel);

                        if(channel==null)
                        {
                              Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found", log);
                              return;
                        }

                        ChannelId = channel.id;

                    }catch(Exception )
                    {
                         Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found", log);
                        return;
                   
                    }

                }


                int catsAmount = 0;
                foreach (var cat in bigCategories)
                {
                    catsAmount++;
                    int page = 0;
                    ProductReturnByCategoryResponse prodResult = null;
                    do
                    {

                        prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);
                        page++;
                        var products = prodResult.data;

                        Program.LogIt(Program.LogType.Info,"p:"+ page + " of " +  prodResult.meta.pagination.total_pages+" cat:"+catsAmount+" of "+bigCategories.Count, log);

                        List<string> list4Delete = new List<string>();
                        List<string> list4DeleteSkus = new List<string>();
                        List<string> list4Skip = new List<string>();
                        try
                        {
                        foreach (var prod in products)
                        {
                                if (exceptSkus != null && Array.IndexOf(exceptSkus, prod.sku) >= 0)
                                {
                                    list4Skip.Add(prod.sku);
                                }
                                else
                                {
                                    if (GlobalIgnore(prod.sku))
                                    {
                                          list4Skip.Add(prod.sku);
                                    }
                                    else
                                    {
                                        if (prod.sku.StartsWith("CST-"))
                                        {
                                            list4Delete.Add("" + prod.id);
                                            list4DeleteSkus.Add(prod.sku);
                                            Program.LogIt(Program.LogType.Info, prod.sku + " deleted in " + cat.custom_url.url, log);
                                             bcapi.ProductDelete(prod.id+"");
                                        }else
                                        {
                                              list4Skip.Add(prod.sku);
                                        }
                                    }
                                }
                        }//);
                         
                          
                            Program.LogIt(Program.LogType.Info, String.Join(",", list4Skip) + " skip in " + cat.custom_url.url, log);
                        
                        
                        
                        }
                        catch (Exception exx)
                        {
                                Program.LogIt(Program.LogType.Error,exx.ToString(), log);
                        }



                       
                        if (prodResult.meta.pagination.total_pages == 0) break;

                    } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);

                }

                   Program.LogIt(Program.LogType.Info, "Finished deleting.", log);
            }
            catch(Exception ex)
            { 
                 Program.LogIt(Program.LogType.Error, ex.ToString(), log);
            }

        }


        public async Task ExportToDeleteProductsV2()
          {
            try
            {

                 string [] exceptSkus = null;

                if (SSettings.ExceptDeleteProductSkusPath != string.Empty)
                {
                    Program.LogIt(Program.LogType.Info, "Loaded Except Skus:" + SSettings.ExceptDeleteProductSkusPath, "deleted");

                    string skusText = System.IO.File.ReadAllText(SSettings.ExceptDeleteProductSkusPath);

                    exceptSkus = skusText.Split(new string[] { "\r\n" },StringSplitOptions.RemoveEmptyEntries);
                }


                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId,
                    SSettings.BigCommmerceAccessToken,
                    SSettings.ExportBigCommercePause,
                     new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, "deleted");
                     })
                    );

                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                int? ChannelId = null;

                if(!String.IsNullOrEmpty( SSettings.BigCommmerceChannel))
                {
                    try
                    {
                        ChannelResponse channelResponse = bcapi.ChannelGetAll();
                        if(channelResponse.data==null)
                        {
                              Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found", "deleted");
                              return;
                        }

                        var channel = channelResponse.data.FirstOrDefault(c => c.name == SSettings.BigCommmerceChannel);

                        if(channel==null)
                        {
                              Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found", "deleted");
                              return;
                        }

                        ChannelId = channel.id;

                    }catch(Exception )
                    {
                         Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found", "deleted");
                        return;
                   
                    }

                }


                int catsAmount = 0;
                foreach (var cat in bigCategories)
                {
                    catsAmount++;
                    ProductReturnByCategoryResponse prodResult = null;
                    int iteration = 0;
                    int page = 0;
                    do
                    {
                        // Если удаляем - запрашиваем страницу 0, т.к. продукты сдвигаются
                        // Если ничего не удалили (все пропустили) - переходим к следующей странице
                        prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);
                        iteration++;
                        var products = prodResult.data;

                        string v = $"iteration:{iteration} page:{page} products:";
                        Program.LogIt(Program.LogType.Info, v + products.Count() + " cat:" + catsAmount + " of " + bigCategories.Count, "deleted");

                        List<string> list4Delete = new List<string>();
                        List<string> list4DeleteSkus = new List<string>();
                        List<string> list4Skip = new List<string>();
                        bool deletedSomething = false;
                        try
                        {
                        foreach (var prod in products)
                        {
                                if (exceptSkus != null && Array.IndexOf(exceptSkus, prod.sku) >= 0)
                                {
                                    list4Skip.Add(prod.sku);
                                }
                                else
                                {
                                    if (GlobalIgnore(prod.sku))
                                    {
                                          list4Skip.Add(prod.sku);
                                    }
                                    else
                                    {
                                        list4Delete.Add("" + prod.id);
                                        list4DeleteSkus.Add(prod.sku);
                                        Program.LogIt(Program.LogType.Info, prod.sku + " deleted in " + cat.custom_url.url, "deleted");
                                    }
                                }
                        }//);

                            //Program.LogIt(Program.LogType.Info, prod.sku + " skip " + cat.name, "deleted");
                            string deleteIds = String.Join(",", list4Delete);
                            if (!string.IsNullOrEmpty(deleteIds))
                            {
                                bcapi.ProductDelete(deleteIds);
                                Program.LogIt(Program.LogType.Info,String.Join(",",list4DeleteSkus) + " deleted in " + cat.custom_url.url, "deleted");
                                deletedSomething = true;
                            }


                            if (list4Skip.Count > 0)
                            {
                                Program.LogIt(Program.LogType.Info, String.Join(",", list4Skip) + " skip in " + cat.custom_url.url, "deleted");
                            }



                        }
                        catch (Exception exx)
                        {
                                Program.LogIt(Program.LogType.Error,exx.ToString(), "deleted");
                        }

                        // Выходим из цикла, если продуктов больше нет
                        if (products == null || products.Count() == 0)
                        {
                            Program.LogIt(Program.LogType.Info, "No more products in category " + cat.custom_url.url, "deleted");
                            break;
                        }

                        // Если удалили хоть что-то - возвращаемся к странице 0 (продукты сдвинулись)
                        // Если ничего не удалили (все пропустили) - переходим к следующей странице
                        if (deletedSomething)
                        {
                            page = 0;
                        }
                        else
                        {
                            page++;
                            // Если достигли конца страниц - выходим
                            if (prodResult.meta.pagination.total_pages > 0 && page >= prodResult.meta.pagination.total_pages)
                            {
                                Program.LogIt(Program.LogType.Info, "All pages processed for category " + cat.custom_url.url, "deleted");
                                break;
                            }
                        }

                    } while (true);

                }

                   Program.LogIt(Program.LogType.Info, "Finished deleting.", "deleted");
            }
            catch(Exception ex)
            { 
                 Program.LogIt(Program.LogType.Error, ex.ToString(), "deleted");
            }

        }
        public void ExportProductUpdateChannel()
          {
            
             string logFile = "ChannelAssignments";
            try
            {

                string [] exceptSkus = null;

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId,
                    SSettings.BigCommmerceAccessToken,
                    SSettings.ExportBigCommercePause,
                     new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, logFile);
                     })
                    );


                int? ChannelId = null;

                if(!String.IsNullOrEmpty( SSettings.BigCommmerceChannel))
                {
                    try
                    {
                        ChannelResponse channelResponse = bcapi.ChannelGetAll();
                        if(channelResponse.data==null)
                        {
                              Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found", logFile);
                              return;
                        }

                        var channel = channelResponse.data.FirstOrDefault(c => c.name == SSettings.BigCommmerceChannel);

                        if(channel==null)
                        {
                              Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found", logFile);
                              return;
                        }

                        ChannelId = channel.id;

                    }catch(Exception )
                    {
                         Program.LogIt(Program.LogType.Error, "Channel "+SSettings.BigCommmerceChannel+" not found", logFile);
                        return;
                   
                    }

                }



                var bigCategories = bcapi.CategoryGetAll().data.OrderBy(c=>c.name).ToList();
                
                int catsAmount = 0;

                foreach (var cat in bigCategories)
                {
                    catsAmount++;
                    int page = 0;
                    ProductReturnByCategoryResponse prodResult = null;
                    do
                    {

                        prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);
                        page++;
                        var products = prodResult.data;

                        Program.LogIt(Program.LogType.Info,"p:"+ page + " of " +  prodResult.meta.pagination.total_pages+" cat:"+catsAmount+" of "+bigCategories.Count+"  "+cat.custom_url,logFile);

                        Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = SSettings.ExportBigCommerceThreadCount }, prod =>
                        {
                            try
                            {
                               
                                if (exceptSkus != null && Array.IndexOf(exceptSkus, prod.sku) >= 0  )
                                {
                                    Program.LogIt(Program.LogType.Info, prod.sku + " skip " + cat.custom_url.url, logFile);
                                }
                                else
                                {
                                     if (GlobalIgnore(prod.sku))
                                    {
                                        Program.LogIt(Program.LogType.Info, prod.sku + " skip " + cat.custom_url, logFile);
                                    }
                                    else
                                    {
                                       Program.LogIt(Program.LogType.Info,"Check sku=" +prod.sku,logFile);


                                        if (ChannelId != null)
                                        {
                                            try
                                            {
                                                bcapi.ChannelAssignments(new List<ChannelAssignments>() { new ChannelAssignments() { product_id = prod.id, channel_id = ChannelId.Value } });

                                            }
                                            catch (Exception ex)
                                            {
                                                Program.LogIt(Program.LogType.Error, prod.sku + "   " + ex.ToString(), "");
                                            }
                                        }
                                    }

                                }
                            }
                            catch(Exception exx)
                            {
                                 Program.LogIt(Program.LogType.Error, prod.sku + "  " +exx.ToString(), logFile);
                            }
                            

                        });
                        
                        if (prodResult.meta.pagination.total_pages == 0) break;

                    } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);

                }

                   Program.LogIt(Program.LogType.Info, "Finished ChannelAssignments deleting.", logFile);
            }
            catch(Exception ex)
            { 
                 Program.LogIt(Program.LogType.Error, ex.ToString(), logFile);
            }

        }

        public void ExportToDeleteCustomFields(string fieldName)
          {
            fieldName = fieldName.ToLower();
             string logFile = "CustomFieldDelete";
            try
            {

                string [] exceptSkus = null;

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId,
                    SSettings.BigCommmerceAccessToken,
                    SSettings.ExportBigCommercePause,
                     new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, logFile);
                     })
                    );

                var bigCategories = bcapi.CategoryGetAll().data.OrderBy(c=>c.name).ToList();
                
                int catsAmount = 0;

                foreach (var cat in bigCategories)
                {
                    catsAmount++;
                    int page = 0;
                    ProductReturnByCategoryResponse prodResult = null;
                    do
                    {

                        prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);
                        page++;
                        var products = prodResult.data;

                        Program.LogIt(Program.LogType.Info,"p:"+ page + " of " +  prodResult.meta.pagination.total_pages+" cat:"+catsAmount+" of "+bigCategories.Count+"  "+cat.name,logFile);

                        Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = SSettings.ExportBigCommerceThreadCount }, prod =>
                        {
                            try
                            {
                               
                                if (exceptSkus != null && Array.IndexOf(exceptSkus, prod.sku) >= 0  )
                                {
                                    Program.LogIt(Program.LogType.Info, prod.sku + " skip " + cat.custom_url.url, logFile);
                                }
                                else
                                {
                                      if (GlobalIgnore(prod.sku))
                                    {
                                        Program.LogIt(Program.LogType.Info, prod.sku + " skip " + cat.name, logFile);
                                    }
                                    else
                                    {
                                       Program.LogIt(Program.LogType.Info,"Check sku=" +prod.sku,logFile);

                                      //  var customFields = bcapi.CustomFieldGetByProduct(prod.id);

                                        if(prod.custom_fields!=null)
                                       {
                                            foreach(var o in prod.custom_fields)
                                            {
                                                if (o.name.ToLower() == fieldName)
                                                {
                                                    bcapi.CustomFieldDeleteByProduct(prod.id, o);
                                                    Program.LogIt(Program.LogType.Info,"customFields="+ o.name + " sku=" +prod.sku,logFile);
                                                }

                                                
                                            }
                                       }
                                         
                                    }

                                }
                            }
                            catch(Exception exx)
                            {
                                 Program.LogIt(Program.LogType.Error, prod.sku + "  " +exx.ToString(), logFile);
                            }
                            

                        });
                        
                        if (prodResult.meta.pagination.total_pages == 0) break;

                    } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);

                }

                   Program.LogIt(Program.LogType.Info, "Finished customfields deleting.", logFile);
            }
            catch(Exception ex)
            { 
                 Program.LogIt(Program.LogType.Error, ex.ToString(), logFile);
            }

        }

        public void DeleteWrongVariants()
          {
             string logFile = "DeleteWrongVariants";
            try
            {

                string [] exceptSkus = null;

                if (SSettings.ExceptDeleteProductSkusPath != string.Empty)
                {
                    Program.LogIt(Program.LogType.Info, "Loaded Except Skus:" + SSettings.ExceptDeleteProductSkusPath,logFile);

                    string skusText = System.IO.File.ReadAllText(SSettings.ExceptDeleteProductSkusPath);

                    exceptSkus = skusText.Split(new string[] { "\r\n" },StringSplitOptions.RemoveEmptyEntries);
                }


                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId,
                    SSettings.BigCommmerceAccessToken,
                    SSettings.ExportBigCommercePause,
                     new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, logFile);
                     })
                    );

                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                var bigBrands = bcapi.BrandGetAll().data.ToList();
                int catsAmount = 0;

                foreach (var cat in bigCategories)
                {
                    catsAmount++;
                    int page = 0;
                    ProductReturnByCategoryResponse prodResult = null;
                    do
                    {
                        //if(cat.custom_url.url != "/living-room/")
                        //{
                        //    continue;
                        //}

                        // 21104/17/64/08
                        prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);
                        page++;
                        var products = prodResult.data;

                       // products = products.Where(cc =>cc.sku=="21104/17/64/08").ToArray();


                        Program.LogIt(Program.LogType.Info,"p:"+ page + " of " +  prodResult.meta.pagination.total_pages+" cat:"+catsAmount+" of "+bigCategories.Count+" "+cat.custom_url.url,logFile);
                        int threadscount = SSettings.ExportBigCommerceThreadCount;
                        Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = threadscount}, prod =>
                        {
                            try
                            {
                                if (exceptSkus != null && Array.IndexOf(exceptSkus, prod.sku) >= 0  )
                                {
                                    Program.LogIt(Program.LogType.Info, prod.sku + " skip " + cat.custom_url.url, logFile);
                                }
                                else
                                {
                                     if (GlobalIgnore(prod.sku))
                                    {
                                        Program.LogIt(Program.LogType.Info, prod.sku + " skip " + cat.name, logFile);
                                    }
                                    else
                                    {
                                       Program.LogIt(Program.LogType.Info,"Check sku=" +prod.sku,logFile);
                                       // prod.id = 84849;
                                       var variants = bcapi.VariantsGetAll(prod.id);
                                       var optionsRes = bcapi.OptionsGetByProduct(prod.id);
                                        bool deleteAll = false;
                                       if(variants!=null && optionsRes!=null )
                                        {
                                            if(variants.data!=null && optionsRes.data!=null )
                                            {
                                                if (variants.data.Length == 1 && optionsRes.data.Length == 0) return;
                                                //need exist 1-variant, variant.options.length>0  and variant.options.length=variant.Option_Values.length
                                                if (optionsRes.data.Length > 0)
                                                {
                                                    if (optionsRes.data[0].option_values.Length==0)
                                                    {
                                                        
                                                            deleteAll = true;
                                                    }
                                                   
                                                    Program.LogIt(Program.LogType.Info,prod.sku+" has variant",logFile);
                                                } 
                                            }
                                            else
                                            {
                                                deleteAll = true;
                                            }
                                        }
                                        else
                                        {
                                            deleteAll = true;
                                        }

                                        if (deleteAll)
                                        {
                                             //   var variants = bcapi.VariantsGetAll(prod.id);
                                            if (variants != null && variants.data != null)
                                            {
                                                foreach (var v in variants.data)
                                                {
                                                    if (v.sku != prod.sku)
                                                    {
                                                        bcapi.VariantsDelete(v);
                                                        Program.LogIt(Program.LogType.Info, "VariantDelete=" + v.sku + " sku=" + prod.sku, logFile);
                                                    }
                                                }
                                            }

                                            if (optionsRes != null && optionsRes.data != null)
                                            {
                                                foreach (var o in optionsRes.data)
                                                {
                                                    bcapi.OptionsDeleteById(prod.id, o);
                                                    Program.LogIt(Program.LogType.Info, "OptionDelete=" + o.name + " sku=" + prod.sku, logFile);
                                                }
                                            }


                                        }
                                        else
                                        {

                                        }
                                    }

                                }
                            }
                            catch(Exception exx)
                            {
                                 Program.LogIt(Program.LogType.Error, prod.sku + "  " +exx.ToString(), logFile);
                            }
                            

                        });
                        
                        if (prodResult.meta.pagination.total_pages == 0) break;

                    } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);

                }

                   Program.LogIt(Program.LogType.Info, "Finished variants deleting.", logFile);
            }
            catch(Exception ex)
            { 
                 Program.LogIt(Program.LogType.Error, ex.ToString(), logFile);
            }

        }
        public void ExportToDeleteVariantsV2()
          {
             string logFile = "VARdelete";
            try
            {

                string [] exceptSkus = null;

                if (SSettings.ExceptDeleteProductSkusPath != string.Empty)
                {
                    Program.LogIt(Program.LogType.Info, "Loaded Except Skus:" + SSettings.ExceptDeleteProductSkusPath,logFile);

                    string skusText = System.IO.File.ReadAllText(SSettings.ExceptDeleteProductSkusPath);

                    exceptSkus = skusText.Split(new string[] { "\r\n" },StringSplitOptions.RemoveEmptyEntries);
                }


                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId,
                    SSettings.BigCommmerceAccessToken,
                    SSettings.ExportBigCommercePause,
                     new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, logFile);
                     })
                    );

                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                var bigBrands = bcapi.BrandGetAll().data.ToList();
                int catsAmount = 0;

                foreach (var cat in bigCategories)
                {
                    catsAmount++;
                    int page = 0;
                    ProductReturnByCategoryResponse prodResult = null;
                    do
                    {

                        prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);
                        page++;
                        var products = prodResult.data;

                        Program.LogIt(Program.LogType.Info,"p:"+ page + " of " +  prodResult.meta.pagination.total_pages+" cat:"+catsAmount+" of "+bigCategories.Count+" "+cat.custom_url.url,logFile);

                        Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = SSettings.ExportBigCommerceThreadCount }, prod =>
                        {
                            try
                            {
                               
                                if (exceptSkus != null && Array.IndexOf(exceptSkus, prod.sku) >= 0  )
                                {
                                    Program.LogIt(Program.LogType.Info, prod.sku + " skip " + cat.custom_url.url, logFile);
                                }
                                else
                                {
                                     if (GlobalIgnore(prod.sku))
                                    {
                                        Program.LogIt(Program.LogType.Info, prod.sku + " skip " + cat.name, logFile);
                                    }
                                    else
                                    {
                                       Program.LogIt(Program.LogType.Info,"Check sku=" +prod.sku,logFile);

                                       var optionsRes = bcapi.OptionsGetByProduct(prod.id);
                                       if(optionsRes!=null && optionsRes.data!=null)
                                       {
                                            foreach(var o in optionsRes.data)
                                            {
                                                bcapi.OptionsDeleteById(prod.id, o);
                                                Program.LogIt(Program.LogType.Info,"OptionDelete="+ o.name + " sku=" +prod.sku,logFile);
                                            }
                                       }

                                        var variants = bcapi.VariantsGetAll(prod.id);
                                        if (variants != null && variants.data!=null)
                                        {
                                            foreach(var v in variants.data)
                                            {
                                                if (v.sku != prod.sku)
                                                {
                                                    bcapi.VariantsDelete(v);
                                                    Program.LogIt(Program.LogType.Info, "VariantDelete=" + v.sku + " sku=" + prod.sku, logFile);
                                                }
                                            }

                                        }
                                         
                                    }

                                }
                            }
                            catch(Exception exx)
                            {
                                 Program.LogIt(Program.LogType.Error, prod.sku + "  " +exx.ToString(), logFile);
                            }
                            

                        });
                        
                        if (prodResult.meta.pagination.total_pages == 0) break;

                    } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);

                }

                   Program.LogIt(Program.LogType.Info, "Finished variants deleting.", logFile);
            }
            catch(Exception ex)
            { 
                 Program.LogIt(Program.LogType.Error, ex.ToString(), logFile);
            }

        }
        
         private string ReplaceCoasterUrl(string sku,string url)
        {
            if(sku.StartsWith("CST-"))
            {
               //string url = "https://pictures.coastercenter.com/items/108211/108211_02xHD.jpg";
                
                url = Regex.Replace(url+"", @"HD\.jpg$", "900.jpg")+"";

                if(!url.EndsWith("900.jpg"))
                {
                    return string.Empty;
                }
            }

            return url;
        }

         private void CreateOrUpdateColorOptionsV3(BcApi bcapi,MainProductDirect mainProduct, ProductReturn ProductReturn,string[] arrayValue)
        {
            string log = "BigCom",priority="",first="",second="";
            string OptionsName = mainProduct.OptionSelected;
            if(OptionsName.IndexOf("Left")!=-1)
            {
                OptionsName = "Options";
            }

            if (arrayValue != null)
            {
                priority = arrayValue[0].Substring(0, 1);
                first = arrayValue[0];
                second = arrayValue[1];
            }
             
            //, out VariantArrayResponse variants, out List<ProductVariant> vars
            List<ProductDirect> groupWithEqualName = mainProduct.Entities;

            List<OptionValue> newOptionsValues = new List<OptionValue>();

            groupWithEqualName.Insert(0,mainProduct.Info);

            bool is2prod = groupWithEqualName.Count <= 2;
          
            #region fillOptionsValues
                
            bool isDefault = true; 
            Dictionary<string, string> ProductLabel = new Dictionary<string, string>();
            foreach (var gVar in groupWithEqualName)
            {
                string image_url = Utils.UrlWellFormed(gVar.itemColorSwatch);

                image_url = ReplaceCoasterUrl(gVar.sku, image_url);

                //if (image_url!=null && !  bcapi.CheckImageRequest(image_url))
                //{
                //    var db = new FurnitureDatabase.FDatabase();
                  

                //    Program.LogIt(Program.LogType.Error, gVar.sku+ " not found:" + image_url, "BigCom");

                //    continue;
                //}
                string side = "";

                if (arrayValue != null)
                {
                    side = (gVar.Side == priority) ? (first) : (second);
                    if (!is2prod)
                    {
                        side = "";
                    }
                    if (side != "") side += " ";
                }


                var title = String.IsNullOrEmpty(gVar.ProductNameCustom)?Utils.CreateProductName4ExportDirect(gVar):(gVar.ProductNameCustom);

                var ov = new OptionValue()
                {
                    //label =side+title, // gVar.color,
                    label =title, // gVar.color,
                    is_default = isDefault,
                    option_display_name = OptionsName
                };

                if (OptionsName == "Colors"  )
                {
                    if (!String.IsNullOrEmpty( gVar.itemColorSwatch))
                    {
                        if (!gVar.image.Contains("image-not-found.png"))
                        {
                            ov.value_data = new { image_url = image_url };
                        }
                        else
                        {
                            //nothing
                        }
                    }
                    else
                    {
                        string color = Utils.HexColor(gVar.color);

                        if (color == "Unknown")
                        {
                            Program.LogIt(Program.LogType.Error, "CreateOrUpdateColorOptions:358 " + gVar.color+" sku:"+gVar.ComplexSku, "HexColor");
                            color = "#ffffff";
                        }

                        if (color != null)
                        {
                            ov.value_data = new { colors = new string[] { color } };
                        }
                        else
                        {
                            Program.LogIt(Program.LogType.Error, "CreateOrUpdateColorOptions:358 " + gVar.color+" sku:"+gVar.ComplexSku, "HexColor");
                            ov.value_data = new { colors = new string[] { "#ffffff" } };
                        }
                    }
                }else
                   //if(OptionsName=="Options")
                {
                     if (!gVar.image.Contains("image-not-found.png"))
                     {
                     ov.value_data = new { image_url =Utils.UrlWellFormed( gVar.image) };
                     }
                }


                //var cnts = newOptionsValues.Count(cc => cc.label.Contains(ov.label));
                var cnts = newOptionsValues.Count(cc => Regex.IsMatch(cc.label, @"(^"+ov.label+"$)|(^"+ov.label+@" \d+)") );
                if (cnts > 0)
                {
                    ov.label = ov.label + " " + cnts;
                }

                if (gVar.ComplexSku == mainProduct.Info.ComplexSku)
                {
                       ProductLabel.Add(gVar.ComplexSku, ov.label);
                }
                else
                {
                    ProductLabel.Add(gVar.ComplexSku + "[" + ProductReturn.id, ov.label);
                }
                
                ov.sort_order = newOptionsValues.Count;

                newOptionsValues.Add(ov);


                isDefault = false;
            }
            #endregion

            #region updateOptionsValues

            Options newOptions = new Options()
            {
                display_name = OptionsName,
                name = "Options" + Guid.NewGuid().ToString(),
                product_id = ProductReturn.id,
                type = "swatch",
                option_values = newOptionsValues.ToArray()
            };

            if(OptionsName=="Options" || arrayValue!=null)
            {
                newOptions.type = "rectangles";
            }

            var ArrayOptionsOriginal = bcapi.OptionsGetByProduct(ProductReturn.id);


            var OptionOriginal = ArrayOptionsOriginal.data.FirstOrDefault(nn => nn.display_name == OptionsName);

            if (OptionOriginal == null)
            {
                OptionOriginal = bcapi.OptionsCreateByProduct(ProductReturn.id, newOptions).data;
            }
            else
            {
                bool changedOpt = false;
                newOptions.id = OptionOriginal.id;

                if (newOptions.type != OptionOriginal.type)
                {
                    newOptions.type = OptionOriginal.type;
                    changedOpt = true;
                }
                if (newOptions.display_name != OptionOriginal.display_name)
                {
                    newOptions.display_name = OptionOriginal.display_name;
                    changedOpt = true;
                }

                if(changedOpt)
                {
                    newOptions.option_values = null;
                    OptionOriginal = bcapi.OptionsUpdateById(mainProduct.Info.Sync2BC.Value,newOptions).data.FirstOrDefault();
                }

                var OptionValuesOriginal = bcapi.OptionValuesGetByProduct(ProductReturn.id,OptionOriginal.id.Value);
                List<OptionValue> ov4delete = new List<OptionValue>(OptionValuesOriginal.data);
                int sort_order = 0;
                foreach(var ovNew in newOptionsValues)
                {
                    sort_order++;
                    var found = OptionValuesOriginal.data.FirstOrDefault(o => o.label == ovNew.label);
                    if(found!=null)
                    {
                        //ovNew.id = found.id;
                        //if (found.value_data != ovNew.value_data)
                        //{
                        //    try
                        //    {
                        //        bcapi.OptionValuesUpdateProduct(ProductReturn.id, OptionOriginal.id.Value, ovNew);
                        //    }catch(Exception ex)
                        //    {
                        //        string exx = ex.ToString();
                        //    }
                        //}

                        ov4delete.Remove(found);
                    }else
                    {
                        ovNew.sort_order = sort_order;
                        ovNew.id = bcapi.OptionValuesCreateByProduct(ProductReturn.id, OptionOriginal.id.Value, ovNew).data.id;
                    }
                }

                if(ov4delete.Count>0)
                {
                    foreach (var v in ov4delete)
                    {
                        bcapi.OptionValuesDeleteProduct(ProductReturn.id, OptionOriginal.id.Value, v.id);
                    }
                }
            }
    #endregion

             ArrayOptionsOriginal = bcapi.OptionsGetByProduct(ProductReturn.id);
             OptionOriginal = ArrayOptionsOriginal.data.FirstOrDefault(nn => nn.display_name == OptionsName);
             
            var NewVariants = new List<ProductVariant>();
            foreach (var gVar in groupWithEqualName)
            {
                //if (ProductReturn.sku == gVar.ComplexSku)
                //{
                //    continue;
                //}

                if (!ProductLabel.ContainsKey(gVar.ComplexSku + "[" + ProductReturn.id))
                {
                    continue;
                }

                var oOptionValue = OptionOriginal.option_values.FirstOrDefault(vv => vv.label == ProductLabel[gVar.ComplexSku + "[" + ProductReturn.id]);

                oOptionValue.option_id = OptionOriginal.id.Value;
                

                ProductVariant v = new ProductVariant()
                {
                    
                    product_id = ProductReturn.id,
                    sku = gVar.ComplexSku + "[" + ProductReturn.id,
                    image_url = Utils.UrlWellFormed(gVar.image)
                    ,
                    option_values = new OptionValue[] { oOptionValue }
                };

                if (gVar.isExpressShip)
                {
                    if (gVar.AllPrice != null)
                    {
                        v.fixed_cost_shipping_price = gVar.AllPrice.expressFreight;
                    }
                }

                foreach (var pri in gVar.priceInfo)
                {
                    float freightPrice = 0;
                    if(gVar.AllPrice!=null)
                    {
                        if (gVar.AllPrice.freight.HasValue)
                        {
                            freightPrice = gVar.AllPrice.freight.Value;
                        }
                    }

                    v.price = Utils.RoundDownToNintyNine((pri.itemPrice * GetPriceMultiplier(gVar.sku)+freightPrice ) );
                   
                    if (SSettings.ExportSalePriceMultiplier != 0)
                    {
                        v.sale_price = (float)Utils.RoundDownToNintyNine((pri.itemPrice * GetPriceMultiplier(gVar.sku, isSale: true) + freightPrice));
                    }

                    v.cost_price = pri.itemPrice;



                }
                NewVariants.Add(v); 
            }

        
            var locDb = new FurnitureDatabase.FDatabase();

            VariantArrayResponse variants = bcapi.VariantsGetAll(ProductReturn.id);

           var mainVar = variants.data.FirstOrDefault(v => v.sku == mainProduct.Info.ComplexSku);
           if(mainVar!=null)
           {

               var option  = OptionOriginal.option_values.FirstOrDefault(c => c.label == ProductLabel[mainVar.sku]);
                mainVar.option_values = new OptionValue[1] { option };
           }

            #region Update Variants

                    List<ProductVariant> list4Delete = null;
                    if (variants.data != null)
                    {
                        list4Delete = new List<ProductVariant>(variants.data);
                    }
                    else
                    {
                        list4Delete = new List<ProductVariant>();
                    }


                    List<ProductVariant> justUpdated = new List<ProductVariant>();

                    foreach (var v in NewVariants)
                    {
                        var found = variants.data.FirstOrDefault(vv => vv.sku == v.sku);

                        if (found == null)
                        {
                            if (v.image_url.Contains("image-not-found.png"))
                            {
                                v.image_url = null;
                            }

                           var varCreated = bcapi.VariantsCreate(v);
                          
                            VariantMetafieldsUpdate(bcapi,mainProduct.Info , varCreated);

                            Program.LogIt(Program.LogType.Info, "ExportToBigCommerce Variant Create=" + v.sku, log + "variants");
                        }
                        else
                        {
                            bool changedVariant = false;
                            if (found.price != v.price)
                            {
                                found.price = v.price;
                                changedVariant = true;
                            }
                            if (found.sku != v.sku)
                            {
                                found.sku = v.sku;
                                changedVariant = true;
                            }
                            if (found.upc != v.upc+"")
                            {
                                found.upc = v.upc;
                                changedVariant = true;
                            }
                             if (found.fixed_cost_shipping_price != v.fixed_cost_shipping_price)
                            {
                                found.fixed_cost_shipping_price = v.fixed_cost_shipping_price;
                                changedVariant = true;
                            }



                            if (found.option_values.Length != v.option_values.Length)
                            {
                                found.option_values = v.option_values;
                                changedVariant = true;
                            }
                            else
                            {
                                foreach (var vv in found.option_values)
                                {
                                    var foundVV = v.option_values.FirstOrDefault(c => c.id == vv.id);
                                    if (foundVV == null)
                                    {
                                        changedVariant = true;
                                    }
                                    else
                                    {
                                        if (foundVV.label != vv.label)
                                        {
                                            changedVariant = true;
                                        }
                                    }

                                }
                            }


                            VariantMetafieldsUpdate(bcapi, mainProduct.Info, found);

                            //image update need

                            if (changedVariant)
                            {
                                bcapi.VariantsUpdate(found);
                               
                                Program.LogIt(Program.LogType.Info, "ExportToBigCommerce Variant Update=" + found.sku, log + "variants");

                            }
                            else
                            {
                                Program.LogIt(Program.LogType.Info, "ExportToBigCommerce Variant Ignore =" + found.sku, log + "variants");
                            }



                        }
                        var item = list4Delete.FirstOrDefault(vv => vv.sku == v.sku);
                        if (item != null)
                        {
                            list4Delete.Remove(item);
                        }

                    }

                    foreach (var item in list4Delete)
                    {
                        string sku = item.sku;
                        int index = item.sku.IndexOf('[');
                        if(index!=-1)
                        {
                            sku = sku.Substring(0, item.sku.IndexOf('['));
                        }

                        if (mainProduct.Info.ComplexSku != sku)
                        {
                            try
                            {
                                string str_error = bcapi.VariantsDelete(item);

                                if (!string.IsNullOrEmpty(str_error))
                                {
                                    Program.LogIt(Program.LogType.Error, "ExportToBigCommerce Variant Delete=" + str_error, log + "variants");
                                }

                            }
                            catch (Exception exx)
                            {
                                Program.LogIt(Program.LogType.Error, "ExportToBigCommerce Variant Delete=" + exx.ToString(), log + "variants");
                            }
                        }
                    }

                    #endregion


        }

     
       
        private ProductReturn  ProductRemapV2Customer(BcApi bcapi, List<Category> bigCategories, MainProductDirect pMain, List<Brand> bigBrands)
        {

            if (pMain.Info.Sync2BC == null) return null;

            var ProductTitle =  String.IsNullOrEmpty(pMain.Info.ProductNameCustom)?Utils.CreateProductName4Export(pMain):pMain.Info.ProductNameCustom;


            Product prod = new Product();
             
            ProductReturn ProdExist = null;
            try
            { 
                
              // ProdExist = bcapi.ProductGetSku( (pMain.Info.ComplexSku));
                ProdExist = bcapi.ProductGetSku( UrlHelper.Encode(pMain.Info.ComplexSku));

               ProdExist = bcapi.ProductGetById(pMain.Info.Sync2BC.Value);
                if (ProdExist != null)
                {
                    prod.id = ProdExist.id;
                    prod.name = ProdExist.name;
                    prod.weight = ProdExist.weight;
                    prod.fixed_cost_shipping_price = ProdExist.fixed_cost_shipping_price;
                    prod.description = ProdExist.description;
                    prod.upc = ProdExist.upc;
                    prod.price = ProdExist.price;
                    prod.categories = ProdExist.categories;
                    prod.variants = ProdExist.variants;
                    prod.brand_id = ProdExist.brand_id;
                    prod.sku = ProdExist.sku;
                }

            }
            catch
            {

            }
            var changedProduct = new List<string>();

            if (ProdExist != null)
            {
                prod.id = ProdExist.id;

                  #region UpdateBrand


            if (pMain.Info.isExpressShip == true)  //
            {
                var brandObj = bigBrands.FirstOrDefault(pp => pp.name == "Direct Express by Ashley");
                if (brandObj != null)
                {
                    if (prod.brand_id != brandObj.id)
                    {
                        prod.brand_id = brandObj.id;
                        changedProduct.Add("BrandExpress");
                    }
                }
                else
                {
                    if (prod.brand_id != 0)
                    {
                        prod.brand_id = 0;
                        changedProduct.Add("Brand "+prod.brand_id);
                    }
                }
            }
            else
            {
                var brandObj = bigBrands.FirstOrDefault(pp => pp.name == pMain.Info.BrandName);
                if (brandObj != null)
                {
                    if (prod.brand_id != brandObj.id)
                    {
                        prod.brand_id = brandObj.id;
                       changedProduct.Add("Brand "+brandObj.id);
                    }
                }
                else
                {
                    if (prod.brand_id != 0)
                    {
                        prod.brand_id = 0;
                         changedProduct.Add("Brand "+prod.brand_id);
                    }
                }
            }
            #endregion


                if( prod.name != ProductTitle)
                {
                    prod.name = ProductTitle;
                    changedProduct.Add("Name "+prod.name);
                }

                if(prod.description != pMain.Description)
                {
                    prod.description = pMain.Description;
                    changedProduct.Add("Desc");
                } 

                if ( (prod.upc+"") != (pMain.Info.upc+""))
                {
                    prod.upc = pMain.Info.upc;
                   changedProduct.Add("upc");
                }

                foreach (var pri in pMain.Info.priceInfo)
                {
                    double priceFreight = 0;
                    if (pMain.Info.AllPrice != null) priceFreight = pMain.Info.AllPrice.freight.Value;
                    string sPrice = "" + Utils.RoundDownToNintyNine(pri.itemPrice * GetPriceMultiplier(pMain.Info.sku) +priceFreight);
                    if (prod.price != sPrice)
                    {
                        changedProduct.Add("price "+prod.price+"="+sPrice);
                        prod.price = sPrice;
                      
                    }
                }

                int? perentid1 = 0;

                var catsIds = new List<int>();

                var cts = pMain.Info.CategoryWondersign.Split(';');

                foreach (var ct in cts)
                {
                    var category1 = GetLeveledName(new List<Category>(bigCategories), ct, ref perentid1);

                    if (ct.Contains(SSettings.ExpressCategory))
                    {
                        if (pMain.Info.isExpressShip)
                        {
                            catsIds.Add(category1.id);
                        }

                    }
                    else
                    {
                        catsIds.Add(category1.id);
                    }

                }

                if (prod.categories== null || catsIds.Count != (prod.categories==null?int.MaxValue:prod.categories.Length))
                {
                    prod.categories = catsIds.ToArray();
                    changedProduct.Add("cats "+String.Join(",",prod.categories ));
                }
                else
                {

                    foreach (var prodCat in catsIds)
                    {
                        if (!prod.categories.Contains(prodCat))
                        {
                            prod.categories = catsIds.ToArray();
                             changedProduct.Add("cats "+String.Join(",",prod.categories ));
                        }
                    }
                }


                
                prod.type = "physical";


                if (prod.variants != null)
                {
                    foreach (var v in prod.variants)
                    {

                        bool changedVariant = false;
                        var entity = pMain.Entities.FirstOrDefault(e => (e.ComplexSku+"["+prod.id) == v.sku);
                        if (entity == null)
                        {
                            if (pMain.Info.ComplexSku == v.sku)
                            {
                                entity = pMain.Info;
                            }
                        }
                        if (entity != null)
                        {
                            foreach (var pri in entity.priceInfo)
                            {
                                double priceFreight = 0;
                                if (pMain.Info.AllPrice != null) priceFreight = pMain.Info.AllPrice.freight.Value;

                                double newprice = Utils.RoundDownToNintyNine(pri.itemPrice * GetPriceMultiplier(pMain.Info.sku) + priceFreight);
                                if (v.price != newprice)
                                {
                                    changedProduct.Add("changedVariantPrice " + v.price + "=" + newprice);
                                    v.price = newprice;
                                    changedVariant = true;

                                }
                                if (entity.AllPrice != null)
                                {
                                    if (v.fixed_cost_shipping_price != entity.AllPrice.expressFreight)
                                    {

                                        v.fixed_cost_shipping_price = entity.AllPrice.expressFreight;
                                        changedVariant = true;
                                    }
                                }
                                else
                                {
                                    v.fixed_cost_shipping_price = 0;
                                      changedVariant = true;
                                }
                            }
                        }
                        if (changedVariant)
                        {
                            bcapi.VariantsUpdate(v);
                           Program.LogIt(Program.LogType.Info,prod.sku+" v.sku="+v.sku+ " Variant updated: " + v.price,"Remap");
                        }

                    }
                }
                if (changedProduct.Count>0)
                {
                     Program.LogIt(Program.LogType.Info,prod.sku+ " Changed fields: " + String.Join(",",changedProduct),"Remap");

                    var prodReturn = bcapi.ProductUpdate(prod);
                    return prodReturn;
                }




            }

            return null;
        }
        private ProductReturn AddProductOrUpdateV3Customer(BcApi bcapi, List<Category> bigCategories, MainProductDirect pMain, List<Brand> bigBrands,int? ChannelId=null)
        {
            string sMetaDescr = SSettings.MetaDescription;
            string pageTitle = SSettings.PageTitle;
            string sDescBottom = SSettings.BottomDescription;
            List<string> listKeywords = SSettings.MetaKeywords;
            
            string ProdName =String.IsNullOrEmpty(pMain.Info.ProductNameCustom)?Utils.CreateProductName4Export(pMain):pMain.Info.ProductNameCustom;
            
            listKeywords.InsertRange(0,ProdName.Split(new char[] { ',', ' ' },StringSplitOptions.RemoveEmptyEntries) );

            Product prod = new Product();
            prod.sort_order = 1;
   
            bool ProductChanged = false;
            ProductReturn ProdExist = null;
            if (pMain.Info.Sync2BC != null)
            {
                try
                {
                    ProdExist = bcapi.ProductGetById(pMain.Info.Sync2BC.Value);
                }
                catch { }
            }
            if (ProdExist == null)
            {
                try
                {
                    ProdExist = bcapi.ProductGetSku(UrlHelper.Encode(pMain.Info.ComplexSku));
                }
                catch(Exception ex)
                {
                    string s = ex.ToString();
                }
            }
            if (ProdExist == null)
            {
                try
                {
                    ProdExist = bcapi.ProductGetByName(UrlHelper.Encode(ProdName));
                }
                catch
                {
                }
            }

            if (ProdExist != null)
            {
               
                prod.sku = ProdExist.sku;
                prod.name = ProdExist.name;

                prod.custom_url = ProdExist.custom_url;

                prod.description = ProdExist.description;
                prod.upc = ProdExist.upc;
                prod.price = ProdExist.price;
                prod.cost_price = ProdExist.cost_price;
                prod.fixed_cost_shipping_price = ProdExist.fixed_cost_shipping_price;
                prod.retail_price = ProdExist.retail_price;
                prod.sale_price = ProdExist.sale_price;
                prod.map_price = ProdExist.map_price;
                prod.weight = ProdExist.weight;
                prod.categories = ProdExist.categories;
                prod.variants = ProdExist.variants;
                prod.brand_id = ProdExist.brand_id;
                prod.meta_keywords = ProdExist.meta_keywords;
                prod.sort_order = ProdExist.sort_order;
                 prod.is_visible = ProdExist.is_visible;
                prod.meta_description =  ProdExist.name + sMetaDescr;
                string stitle = ProdName+pageTitle;
                if(stitle.Length>200)
                {
                    prod.page_title = stitle.Substring(0,200);
                }else
                {
                    prod.page_title = stitle;
                }
                

                //for (int i = 0; i < ProdExist.images.Length; i++)
                //    {
                //        ProdExist.images[i].sort_order = pMain.Info.imageSet.Length + 1;
                //        bcapi.ProductImageUpdate(ProdExist.images[i]);
                //    }

            }

            #region UpdateBrand

            if (pMain.Info.isExpressShip == true)  //
            {
                if (pMain.Info.AllPrice != null)
                {
                    if (prod.fixed_cost_shipping_price != pMain.Info.AllPrice.expressFreight)
                    {
                        prod.fixed_cost_shipping_price = pMain.Info.AllPrice.expressFreight;//SSettings.FixedPriceShipping;

                        Program.LogIt(Program.LogType.Info, prod.sku + "   " + prod.fixed_cost_shipping_price, "fixed_cost_shipping_price");
                        ProductChanged = true;
                    }
                }else
                {
                    prod.fixed_cost_shipping_price = SSettings.FixedPriceShipping;
                     Program.LogIt(Program.LogType.Info, prod.sku + "   " + prod.fixed_cost_shipping_price, "Error_fixed_cost_shipping_price");
                        ProductChanged = true;
                }


                var brandObj = bigBrands.FirstOrDefault(pp => pp.name == "Direct Express by Ashley");
                if (brandObj != null)
                {
                    if (prod.brand_id != brandObj.id)
                    {
                        prod.brand_id = brandObj.id;
                        ProductChanged = true;
                    }
                }
                else
                {
                    if (prod.brand_id != 0)
                    {
                        prod.brand_id = 0;
                        ProductChanged = true;
                    }
                }
            }
            else
            {
                var brandObj = bigBrands.FirstOrDefault(pp => pp.name == pMain.Info.BrandName);
                if (brandObj != null)
                {
                    if (prod.brand_id != brandObj.id)
                    {
                        prod.brand_id = brandObj.id;
                        ProductChanged = true;
                    }
                }
                else
                {
                    if (prod.brand_id != 0)
                    {
                        prod.brand_id = 0;
                        ProductChanged = true;
                    }
                }
            }
            #endregion

            

            if(prod.meta_keywords.ItemsEqual(listKeywords.ToArray())  !=true)
            {
                     prod.meta_keywords = listKeywords.ToArray();
                 ProductChanged = true;
            }
           

            string stitle1 = (ProdName + pageTitle);
            if(stitle1.Length>200)
            {
                stitle1 = stitle1.Substring(0, 200);
            }

            if (prod.page_title != stitle1)
            {
                prod.page_title =stitle1;
                ProductChanged = true;
            }

            var newMetaDesc = ProdName + sMetaDescr;
            if (prod.meta_description != newMetaDesc)
            {
                prod.meta_description = newMetaDesc;
                ProductChanged = true;
            }
            
            if (prod.sort_order == 0)
            {
                prod.sort_order = 1;
                ProductChanged = true;
            }

            if (prod.name != ProdName)
            {
                prod.name = ProdName;
                ProductChanged = true;
            }

            string customurl = "/"+pMain.Info.CustomBCUrl+"/";
            if(prod.custom_url==null )
            {
               prod.custom_url = new Custom_Url();
            }

            if (prod.custom_url.url != customurl)
            {
                prod.custom_url.url = customurl;
                prod.custom_url.is_customized = true;
                ProductChanged = true;
            }



            if (prod.sku != pMain.Info.ComplexSku)
            {
                prod.sku = pMain.Info.ComplexSku;
                ProductChanged = true;
            }

            double weight = Convert.ToDouble(pMain.Info.standardShippingWeight);
            if (prod.weight != weight)
            {
                prod.weight = weight;
                ProductChanged = true;
            }


            if ( String.IsNullOrEmpty( prod.description))
            {
                prod.description = pMain.Description+sDescBottom;
                ProductChanged = true;
            }else
            { 
                pMain.Description =  pMain.Description+sDescBottom;

              if ( prod.description  !=  pMain.Description )
              {
                 prod.description = pMain.Description;
                 ProductChanged = true;
              }
                
            }

            

            
            if(prod.upc != (pMain.Info.upc+""))
            {
                prod.upc = pMain.Info.upc;
                ProductChanged = true;
            }
            if (ProdExist != null)
            {
                var imageFPO = ProdExist.images.FirstOrDefault(mm => mm.image_file.Contains("-FPO"));
                if (imageFPO != null)
                {
                    if (pMain.Info.imageSet.Length > 1)
                    {
                        bcapi.ProductImageDelete(imageFPO);
                    }
                }
            }

            List<ProductImage> pimages = new List<ProductImage>();
            // int isThumbnail = 0;
            if (ProdExist == null)
            {
                ProductChanged = true;

                string imageUrl = pMain.Info.image;
                if (imageUrl.Contains("-BACK-") || imageUrl.Contains("-INFO-SW"))
                {
                    if (pMain.Info.imageSet != null)
                    {
                        var cropImage = pMain.Info.imageSet.FirstOrDefault(i => i.Contains("CROP"));
                        if (cropImage != null)
                        {
                            imageUrl = cropImage;
                        }
                        else
                        {
                            imageUrl = pMain.Info.imageSet.FirstOrDefault(c => !imageUrl.Contains("-INFO-SW"));
                        }
                    }
                }

                if (string.IsNullOrEmpty(imageUrl))
                {
                    imageUrl = pMain.Info.image;
                }

                pimages.Add(new ProductImage()
                {
                    is_thumbnail = true,
                    image_url = Utils.UrlWellFormed(imageUrl)
                });
            }
            else
            {
                if (ProdExist.images.FirstOrDefault(c => (c.image_file.Contains("-BACK-") || c.image_file.Contains("-INFO-SW")) && c.is_thumbnail) != null)
                {
                    string imageUrl = string.Empty;
                    var cropImage = ProdExist.images.FirstOrDefault(i => i.image_file.Contains("CROP"));
                    if (cropImage != null)
                    {
                        cropImage.is_thumbnail = true;
                        bcapi.ProductImageUpdate(cropImage);
                    }
                    else
                    {
                        var im = ProdExist.images.FirstOrDefault(c => !imageUrl.Contains("-INFO-SW"));
                        if (im != null)
                        {
                            im.is_thumbnail = true;
                            bcapi.ProductImageUpdate(im);
                        }
                    }
                }
            }

            foreach (var im in pMain.Info.imageSet)
            {
                
                  string imurl = Utils.UrlWellFormed(im);
                if (ProdExist == null)
                {
                  
                    ProductChanged = true;
                    if (pimages.FirstOrDefault(c => c.image_url == imurl) == null)
                    {

                        pimages.Add(new ProductImage()
                        {
                            is_thumbnail = false,
                            image_url = imurl
                        });

                    }
                }
                else
                {
                    
                    string sFileName = im.Substring(im.LastIndexOf('/'));
                    string[] remove = { ".JPG", ".JPEG", ".jpg", ".jpeg", ".png", ".PNG" };
                    foreach (string item in remove)
                    {
                        if (sFileName.EndsWith(item))
                        {
                            sFileName = sFileName.Substring(0, sFileName.LastIndexOf(item));
                        }
                    }
                    sFileName += "__";

                    var image = ProdExist.images.FirstOrDefault(mm => mm.image_file.Contains(sFileName));
                    if ( image != null)
                    {
                       
                        continue;
                    }
                    else
                    {
                        pimages.Add(new ProductImage()
                        {
                            //is_thumbnail = isThumbnail == 2 || pMain.Info.imageSet.Length == 1,
                            is_thumbnail=false,
                            image_url = imurl
                        });
                        
                    }
                }
            }

            prod.images = pimages.ToArray();
            if(pimages.Count>0)
            {
                 ProductChanged = true;
            }

       

            foreach (var pri in pMain.Info.priceInfo)
            {
                float freightPrice = 0;
                if(pMain.Info.AllPrice!=null)
                {
                    if (pMain.Info.AllPrice.freight.HasValue)
                    {
                        freightPrice = pMain.Info.AllPrice.freight.Value;
                    }
                }

              string price =""+ Utils.RoundDownToNintyNine(pri.itemPrice * GetPriceMultiplier(pMain.Info.sku)+freightPrice);
               
              if(prod.price != price)
              {
                prod.price =""+ price;
                ProductChanged = true;
              }
              
              if (SSettings.ExportSalePriceMultiplier != 0)
              {
                    float? priceSale = (float?)Utils.RoundDownToNintyNine(pri.itemPrice * GetPriceMultiplier(pMain.Info.sku, isSale: true) + freightPrice);

                    if (prod.sale_price != priceSale)
                    {
                        prod.sale_price = priceSale;
                        ProductChanged = true;
                    }
              }

              float? priceCost = pri.itemPrice;
              if(prod.cost_price != priceCost)
              {
                prod.cost_price = priceCost;
                ProductChanged = true;
              }

            }
             
          
            int? perentid1 = 0;

            var catsIds = new List<int>();

            var cts = pMain.Info.CategoryWondersign.Split(';');
            foreach (var ct in cts)
            {
                var category1 = GetLeveledName(new List<Category>(bigCategories), ct, ref perentid1);
                
                if( ct.Contains(SSettings.ExpressCategory)  )
                {
                    if (pMain.Info.isExpressShip)
                    {
                        catsIds.Add(category1.id);
                    }

                }
                else
                {
                    catsIds.Add(category1.id);
                }

                
            }
            // new int[] { category1.id };
            if(prod.categories.ItemsEqual(catsIds.ToArray())  !=true)
            {
                prod.categories = catsIds.ToArray();
                 ProductChanged = true;
            }
            //

            prod.type = "physical";

           
            


            List<video> listAvailable = new List<video>();
            ProductReturn productReturn = null;
            if (ProdExist != null)
            {
                prod.id = ProdExist.id;
                if (ProductChanged)
                {

                    productReturn = bcapi.ProductUpdate(prod);

                    var primVariant = ProdExist.variants.FirstOrDefault(c => c.sku == prod.sku);
                    if (primVariant != null)
                    {
                        primVariant.price = Double.Parse(prod.price);
                        primVariant.upc = prod.upc;
                        primVariant.weight = prod.weight;
                        primVariant.fixed_cost_shipping_price = prod.fixed_cost_shipping_price;
                        bcapi.VariantsUpdate(primVariant);

                        VariantMetafieldsUpdate(bcapi, pMain.Info, primVariant);
                    }

                    var customFields = bcapi.CustomFieldGetByProduct(productReturn.id);


                     var colorField = customFields.FirstOrDefault(f => f.name == "Color");
                    if (colorField == null)
                    {
                        if (pMain.Info.color != null)
                        {
                            bcapi.CustomFieldCreateByProduct(productReturn.id, new CustomField() { name = "Color", value = pMain.Info.color });
                        }
                    }

                      var styleField = customFields.FirstOrDefault(f => f.name == "Style");
                     if (styleField == null)
                     {
                        if (pMain.Info.style != null)
                        {
                            bcapi.CustomFieldCreateByProduct(productReturn.id, new CustomField() { name = "Style", value = pMain.Info.style });
                        }
                     }

                }
               
                
                listAvailable.Add(new video() { video_id = pMain.Info.itemAssemblyVideoKey1 });
                listAvailable.Add(new video() { video_id = pMain.Info.itemAssemblyVideoKey2 });
                listAvailable.Add(new video() { video_id = pMain.Info.itemAssemblyVideoKey3 });

                foreach (var v in listAvailable)
                {
                    if (v.video_id != null && ProdExist.videos.FirstOrDefault(c => c.video_id == v.video_id) == null)
                    {
                        bcapi.VideoCreate(new video() { video_id = v.video_id, product_id = ProdExist.id });
                    }
                }

                if(productReturn==null)
                {
                    return ProdExist;
                }
                return productReturn;
            }

            productReturn  = bcapi.ProductCreate(prod).data;

            if (ChannelId != null)
            {
                try
                {
                    bcapi.ChannelAssignments(new List<ChannelAssignments>() { new ChannelAssignments() { product_id = productReturn.id, channel_id = ChannelId.Value } });

                }catch(Exception ex)
                {
                    Program.LogIt(Program.LogType.Error,prod.sku+ "   " + ex.ToString(),"ChannelAssignments");
                }
            }


            if (pMain.Info.color != null)
            {
                bcapi.CustomFieldCreateByProduct(productReturn.id, new CustomField() { name = "Color", value = pMain.Info.color });
            }
            if (pMain.Info.style != null)
            {
                bcapi.CustomFieldCreateByProduct(productReturn.id, new CustomField() { name = "Style", value = pMain.Info.style });
            }

           

            listAvailable.Add(new video() { video_id = pMain.Info.itemAssemblyVideoKey1 });
            listAvailable.Add(new video() { video_id = pMain.Info.itemAssemblyVideoKey2 });
            listAvailable.Add(new video() { video_id = pMain.Info.itemAssemblyVideoKey3 });

                foreach (var v in listAvailable)
                {
                    if (v.video_id != null )
                    {
                    bcapi.VideoCreate(new video() { video_id = v.video_id, product_id = productReturn.id });
                    }
                }

            pMain.Info.Sync2BC = productReturn.id;
           return productReturn;
        }

         private ProductReturn AddProductOrUpdateV3(BcApi bcapi, List<Category> bigCategories, MainProductDirect pMain, List<Brand> bigBrands,int? ChannelId=null,bool  imagesAndVariants=true)
        {
            string sMetaDescr = SSettings.MetaDescription;
            string pageTitle = SSettings.PageTitle;
            string sDescBottom = SSettings.BottomDescription;
            List<string> listKeywords = SSettings.MetaKeywords;

            string ProdName = pMain.Info.ProductName;// String.IsNullOrEmpty(pMain.Info.ProductNameCustom)?Utils.CreateProductName4Export(pMain):pMain.Info.ProductNameCustom;
            
            listKeywords.InsertRange(0,ProdName.Split(new char[] { ',', ' ' },StringSplitOptions.RemoveEmptyEntries) );

            Product prod = new Product();
            prod.sort_order = 1;
   
            bool ProductChanged = false;
            ProductReturn ProdExist = null;
            if (pMain.Info.Sync2BC != null)
            {
                try
                {
                    ProdExist = bcapi.ProductGetById(pMain.Info.Sync2BC.Value);
                }
                catch { }
            }
            if (ProdExist == null)
            {
                try
                {
                    ProdExist = bcapi.ProductGetSku(UrlHelper.Encode(pMain.Info.ComplexSku));
                }
                catch(Exception ex)
                {
                    string s = ex.ToString();
                }
            }
            if (ProdExist == null)
            {
                try
                {
                    ProdExist = bcapi.ProductGetByName(UrlHelper.Encode(ProdName));
                }
                catch
                {
                }
            }

            if (ProdExist != null)
            {
               
                prod.sku = ProdExist.sku;
                prod.name = ProdExist.name;

                prod.custom_url = ProdExist.custom_url;

                prod.description = ProdExist.description;
                prod.upc = ProdExist.upc;
                prod.price = ProdExist.price;
                prod.cost_price = ProdExist.cost_price;
                prod.fixed_cost_shipping_price = ProdExist.fixed_cost_shipping_price;
                prod.retail_price = ProdExist.retail_price;
                prod.sale_price = ProdExist.sale_price;
                prod.map_price = ProdExist.map_price;
                prod.weight = ProdExist.weight;
             
                prod.height = ProdExist.height;
                prod.width = ProdExist.width;
                prod.depth = ProdExist.depth;

                prod.categories = ProdExist.categories;
                prod.variants = ProdExist.variants;
                prod.brand_id = ProdExist.brand_id;
                prod.meta_keywords = ProdExist.meta_keywords;
                prod.sort_order = ProdExist.sort_order;
                prod.is_visible = ProdExist.is_visible;
                prod.meta_description =  ProdExist.name + sMetaDescr;
                string stitle = ProdName+pageTitle;
                if(stitle.Length>200)
                {
                    prod.page_title = stitle.Substring(0,200);
                }else
                {
                    prod.page_title = stitle;
                }
                

                //for (int i = 0; i < ProdExist.images.Length; i++)
                //    {
                //        ProdExist.images[i].sort_order = pMain.Info.imageSet.Length + 1;
                //        bcapi.ProductImageUpdate(ProdExist.images[i]);
                //    }

            }

            #region UpdateBrand

            if (pMain.Info.isExpressShip == true)  //
            {
                if (pMain.Info.AllPrice != null)
                {
                    if (prod.fixed_cost_shipping_price != pMain.Info.AllPrice.expressFreight)
                    {
                        prod.fixed_cost_shipping_price = pMain.Info.AllPrice.expressFreight;//SSettings.FixedPriceShipping;

                        Program.LogIt(Program.LogType.Info, prod.sku + "   " + prod.fixed_cost_shipping_price, "fixed_cost_shipping_price");
                        ProductChanged = true;
                    }
                }else
                {
                    prod.fixed_cost_shipping_price = SSettings.FixedPriceShipping;
                     Program.LogIt(Program.LogType.Info, prod.sku + "   " + prod.fixed_cost_shipping_price, "Error_fixed_cost_shipping_price");
                        ProductChanged = true;
                }


                var brandObj = bigBrands.FirstOrDefault(pp => pp.name == "Direct Express by Ashley");
                if (brandObj != null)
                {
                    if (prod.brand_id != brandObj.id)
                    {
                        prod.brand_id = brandObj.id;
                        ProductChanged = true;
                    }
                }
                else
                {
                    if (prod.brand_id != 0)
                    {
                        prod.brand_id = 0;
                        ProductChanged = true;
                    }
                }
            }
            else
            {
                var brandObj = bigBrands.FirstOrDefault(pp => pp.name == pMain.Info.BrandName);
                if (brandObj != null)
                {
                    if (prod.brand_id != brandObj.id)
                    {
                        prod.brand_id = brandObj.id;
                        ProductChanged = true;
                    }
                }
                else
                {
                    if (prod.brand_id != 0)
                    {
                        prod.brand_id = 0;
                        ProductChanged = true;
                    }
                }
            }
            #endregion

            

            if(prod.meta_keywords.ItemsEqual(listKeywords.ToArray())  !=true)
            {
                     prod.meta_keywords = listKeywords.ToArray();
                 ProductChanged = true;
            }
           

            string stitle1 = (ProdName + pageTitle);
            if(stitle1.Length>200)
            {
                stitle1 = stitle1.Substring(0, 200);
            }

            if (prod.page_title != stitle1)
            {
                prod.page_title =stitle1;
                ProductChanged = true;
            }

            var newMetaDesc = ProdName + sMetaDescr;
            if (prod.meta_description != newMetaDesc)
            {
                prod.meta_description = newMetaDesc;
                ProductChanged = true;
            }
            
            if (prod.sort_order == 0)
            {
                prod.sort_order = 1;
                ProductChanged = true;
            }

            if (prod.name != ProdName)
            {
                prod.name = ProdName;
                ProductChanged = true;
            }

            string customurl = "/"+pMain.Info.CustomBCUrl+"/";
            if(prod.custom_url==null )
            {
               prod.custom_url = new Custom_Url();
            }

            if (prod.custom_url.url != customurl)
            {
                prod.custom_url.url = customurl;
                prod.custom_url.is_customized = true;
                ProductChanged = true;
            }



            if (prod.sku != pMain.Info.ComplexSku)
            {
                prod.sku = pMain.Info.ComplexSku;
                ProductChanged = true;
            }

            double weight = Convert.ToDouble(pMain.Info.standardShippingWeight);
            if (prod.weight != weight)
            {
                prod.weight = weight;
                ProductChanged = true;
            }

              double width = Convert.ToDouble(pMain.Info.standardCartonWidth);
            if (prod.width != width)
            {
                prod.width = width;
                ProductChanged = true;
            }

            double height = Convert.ToDouble(pMain.Info.standardCartonHeight);
            if (prod.height != height)
            {
                prod.height = height;
                ProductChanged = true;
            }
             double depth = Convert.ToDouble(pMain.Info.standardCartonDepth);
            if (prod.depth != depth)
            {
                prod.depth = depth;
                ProductChanged = true;
            }

            if ( String.IsNullOrEmpty( prod.description))
            {
                prod.description = pMain.Description+sDescBottom;
                ProductChanged = true;
            }else
            { 
                pMain.Description =  pMain.Description+sDescBottom;

              if ( prod.description  !=  pMain.Description )
              {
                 prod.description = pMain.Description;
                 ProductChanged = true;
              }
                
            }

            

            
            if(prod.upc != (pMain.Info.upc+""))
            {
                prod.upc = pMain.Info.upc;
                ProductChanged = true;
            }
            if(imagesAndVariants)
            { 
            ConcurrentList<ProductImage> pimages = new ConcurrentList<ProductImage>();
            // int isThumbnail = 0;
            if (ProdExist == null)
            {
                ProductChanged = true;

                string imageUrl = pMain.Info.image;
                if(pMain.Info.sku.StartsWith("CST-"))
                {
                  imageUrl= ReplaceCoasterUrl(pMain.Info.sku, Utils.UrlWellFormed(imageUrl));
                }

                if (imageUrl.Contains("-BACK-") || imageUrl.Contains("-INFO-SW") || imageUrl.Contains("-FPO__"))
                {
                    if (pMain.Info.imageSet != null)
                    {
                        var cropImage = pMain.Info.imageSet.FirstOrDefault(i => i.Contains("CROP"));
                        if (cropImage != null)
                        {
                            imageUrl = cropImage;
                        }
                        else
                        {
                            imageUrl = pMain.Info.imageSet.FirstOrDefault(c => !imageUrl.Contains("-INFO-SW"));
                        }
                    }
                }

                if (string.IsNullOrEmpty(imageUrl))
                {
                    imageUrl = pMain.Info.image;
                }

                pimages.Add(new ProductImage()
                {
                    is_thumbnail = true,
                    image_url = Utils.UrlWellFormed(imageUrl)
                });
            }
            else
            {
                if (ProdExist.sku.StartsWith("CST"))
                {

                    //nothing to do
                }
                else
                {
                    if (ProdExist.images.FirstOrDefault(c => (c.image_file.Contains("-FPO__") ||
                    c.image_file.Contains("-BACK-") ||
                    c.image_file.Contains("-INFO-SW")) && c.is_thumbnail) != null)
                    {
                        string imageUrl = string.Empty;
                        var cropImage = ProdExist.images.FirstOrDefault(i => i.image_file.Contains("CROP"));
                        if (cropImage != null)
                        {
                            cropImage.is_thumbnail = true;
                            bcapi.ProductImageUpdate(cropImage);
                        }
                        else
                        {
                            var im = ProdExist.images.FirstOrDefault(c => !imageUrl.Contains("-INFO-SW") && !imageUrl.Contains("-FPO__"));
                            if (im != null)
                            {
                                im.is_thumbnail = true;
                                bcapi.ProductImageUpdate(im);
                            }
                            else
                            {
                                var imSW = ProdExist.images.OrderByDescending(cc => cc.image_file.Length).FirstOrDefault();
                                if (imSW != null)
                                {
                                    im.is_thumbnail = true;
                                    bcapi.ProductImageUpdate(imSW);
                                }

                            }
                        }
                    }
                }



            }

            //HashSet<ProductImageFile> images4remove = new HashSet<ProductImageFile>();
            ConcurrentDictionary<string,ProductImageFile> images4remove = new ConcurrentDictionary<string,ProductImageFile>();
            if(ProdExist != null)
            {
                foreach (var pim in ProdExist.images)
                {
                    images4remove.TryAdd(pim.url_standard,pim);
                }
            }

            var cntThreads = SSettings.ExportBigCommerceThreadCount/2;
             
            cntThreads = cntThreads == 0 ? 1 : cntThreads;
            // foreach (var im in pMain.Info.imageSet)
            Parallel.ForEach(pMain.Info.imageSet, new ParallelOptions() { MaxDegreeOfParallelism = cntThreads  }, im =>
           {
               if (im.Length < 13) return;// continue; //fixed for https://pict

                string imurl =  ReplaceCoasterUrl(pMain.Info.sku, Utils.UrlWellFormed(im));
               var imm = imurl;
               if (ProdExist == null)
               {
                   Program.LogIt(Program.LogType.Info, "Try load " + prod.sku + "  url=" + imurl, "ImageRequests");

                   imurl = ReplaceCoasterUrl(pMain.Info.sku, imurl);

                   if (bcapi.CheckImageRequest(imurl))
                   {
                       Program.LogIt(Program.LogType.Info, prod.sku + " url=" + imurl + " image found.", "ImageRequests");
                       ProductChanged = true;
                       if (pimages.FirstOrDefault(c => c.image_url == imurl) == null)
                       {

                           pimages.Add(new ProductImage()
                           {
                               is_thumbnail = false,
                               image_url = imurl
                           });

                       }
                   }
                   else
                   {
                       Program.LogIt(Program.LogType.Error, prod.sku + " image=" + imurl, "ImageNotFound");
                   }
               }
               else
               {
                   string sFileName = imm.Substring(im.LastIndexOf('/'));
                   string[] remove = { ".JPG", ".JPEG", ".jpg", ".jpeg", ".png", ".PNG" };
                   foreach (string item in remove)
                   {
                       if (sFileName.EndsWith(item))
                       {
                           sFileName = sFileName.Substring(0, sFileName.LastIndexOf(item));
                           break;
                       }
                   }
                   if (!ProdExist.sku.StartsWith("CST"))
                   {
                       sFileName += "__";//ashley
                    }

                   var pim = ProdExist.images.FirstOrDefault(mm => mm.image_file.Contains(sFileName));
                   if (pim != null)
                   {
                       images4remove.TryRemove(pim.url_standard, out pim);
                       return;//continue;
                    }
                   else
                   {
                       pimages.Add(new ProductImage()
                       {
                            //is_thumbnail = isThumbnail == 2 || pMain.Info.imageSet.Length == 1,
                            is_thumbnail = false,
                           image_url = imurl
                       });

                   }
               }
           });//}

                foreach (var imkey in images4remove.Keys)
                {
                    var im = images4remove[imkey];
                    try
                    {
                        if(im.is_thumbnail)
                        {
                            foreach(var imexist in ProdExist.images)
                            {
                                if(images4remove.Values.FirstOrDefault(imm=>imm.image_file==imexist.image_file)==null)
                                {
                                    imexist.is_thumbnail = true;
                                    bcapi.ProductImageUpdate(imexist);
                                }

                            }
                        }

                        bcapi.ProductImageDelete(im);
                        Program.LogIt(Program.LogType.Info, prod.sku + " image=" + im.image_file, "ImageDelete");
                    }
                    catch (Exception exx)
                    {
                        Program.LogIt(Program.LogType.Error, prod.sku + " image=" + im.image_file + "\r\n" + exx.ToString(), "ImageDelete");
                    }
                }


                prod.images = pimages.ToArray();
            if(pimages.Count>0)
            {
                 ProductChanged = true;
            }
            }

            foreach (var pri in pMain.Info.priceInfo)
            {
                float freightValue = 0;
                if (pMain.Info.AllPrice != null)
                {
                    if (pMain.Info.AllPrice.freight.HasValue)
                    {
                        freightValue = pMain.Info.AllPrice.freight.Value;
                    }
                }

              string price =""+ Utils.RoundDownToNintyNine(pri.itemPrice*GetPriceMultiplier(prod.sku)+freightValue);
               
              if(prod.price != price)
              {
                prod.price =""+ price;
                ProductChanged = true;
              }
            }
             
          
            int? perentid1 = 0;

            var catsIds = new List<int>();

            var cts = pMain.Info.CategoryWondersign.Split(';');
            foreach (var ct in cts)
            {
                var category1 = GetLeveledName(new List<Category>(bigCategories), ct, ref perentid1);
                
                if(category1==null)
                {
                    continue;
                   
                }

                if( ct.Contains(SSettings.ExpressCategory)  )
                {
                    if (pMain.Info.isExpressShip)
                    {
                        catsIds.Add(category1.id);
                    }

                }
                else
                {
                    catsIds.Add(category1.id);
                }

                
            }

            if (catsIds.Count == 0)
            {
              throw  new Exception(pMain.Info.sku + " can't find category");
            }

            // new int[] { category1.id };
            if(prod.categories.ItemsEqual(catsIds.ToArray())  !=true)
            {
                prod.categories = catsIds.ToArray();
                 ProductChanged = true;
            }
            //

            prod.type = "physical";

           
            


            List<video> listAvailable = new List<video>();
            ProductReturn productReturn = null;
            if (ProdExist != null)
            {
                prod.id = ProdExist.id;
                if (ProductChanged)
                {

                    productReturn = bcapi.ProductUpdate(prod);

                    var primVariant = ProdExist.variants.FirstOrDefault(c => c.sku == prod.sku);
                    if (primVariant != null)
                    {
                        primVariant.price = Double.Parse(prod.price);
                        primVariant.upc = prod.upc;
                        primVariant.weight = prod.weight;
                        primVariant.fixed_cost_shipping_price = prod.fixed_cost_shipping_price;
                        primVariant.width = (float)prod.width;
                        primVariant.height =(float) prod.height;
                        primVariant.depth =(float) prod.depth;

                        bcapi.VariantsUpdate(primVariant);

                        VariantMetafieldsUpdate(bcapi, pMain.Info, primVariant);
                    }

                    var customFields = bcapi.CustomFieldGetByProduct(productReturn.id);


                     var colorField = customFields.FirstOrDefault(f => f.name == "Color");
                    if (colorField == null)
                    {
                        if (pMain.Info.color != null)
                        {
                            bcapi.CustomFieldCreateByProduct(productReturn.id, new CustomField() { name = "Color", value = pMain.Info.color });
                        }
                    }

                      var styleField = customFields.FirstOrDefault(f => f.name == "Style");
                     if (styleField == null)
                     {
                        if (pMain.Info.style != null)
                        {
                            bcapi.CustomFieldCreateByProduct(productReturn.id, new CustomField() { name = "Style", value = pMain.Info.style });
                        }
                     }

                }

                if (imagesAndVariants)
                {
                    listAvailable.Add(new video() { video_id = pMain.Info.itemAssemblyVideoKey1 });
                    listAvailable.Add(new video() { video_id = pMain.Info.itemAssemblyVideoKey2 });
                    listAvailable.Add(new video() { video_id = pMain.Info.itemAssemblyVideoKey3 });

                    foreach (var v in listAvailable)
                    {
                        if (v.video_id != null && ProdExist.videos.FirstOrDefault(c => c.video_id == v.video_id) == null)
                        {
                            try
                            {
                                bcapi.VideoCreate(new video() { video_id = v.video_id, product_id = ProdExist.id });

                            }catch(Exception ex)
                            {
                               Program.LogIt(Program.LogType.Error,prod.sku+ "   " + ex.ToString(),"video");
                            }
                        }
                    }
                }

                if(productReturn==null)
                {
                    return ProdExist;
                }
                return productReturn;
            }

            productReturn  = bcapi.ProductCreate(prod).data;
            productReturn.IsNew = true;
           

            if (ChannelId != null)
            {
                try
                {
                    bcapi.ChannelAssignments(new List<ChannelAssignments>() { new ChannelAssignments() { product_id = productReturn.id, channel_id = ChannelId.Value } });
                      Program.LogIt(Program.LogType.Info,prod.sku+ "  id=" + productReturn.id+" channelid="+ChannelId,"ChannelAssignments");
                }catch(Exception ex)
                {
                    Program.LogIt(Program.LogType.Error,prod.sku+ "   " + ex.ToString(),"ChannelAssignments");
                }
            }


            if (pMain.Info.color != null)
            {
                bcapi.CustomFieldCreateByProduct(productReturn.id, new CustomField() { name = "Color", value = pMain.Info.color });
            }
            if (pMain.Info.style != null)
            {
                bcapi.CustomFieldCreateByProduct(productReturn.id, new CustomField() { name = "Style", value = pMain.Info.style });
            }

           

            listAvailable.Add(new video() { video_id = pMain.Info.itemAssemblyVideoKey1 });
            listAvailable.Add(new video() { video_id = pMain.Info.itemAssemblyVideoKey2 });
            listAvailable.Add(new video() { video_id = pMain.Info.itemAssemblyVideoKey3 });

                foreach (var v in listAvailable)
                {
                    if (v.video_id != null )
                {
                    try
                    {
                        bcapi.VideoCreate(new video() { video_id = v.video_id, product_id = productReturn.id });
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, prod.sku + "   " + ex.ToString(), "video");
                    }
                }
            }

            pMain.Info.Sync2BC = productReturn.id;
           return productReturn;
        }

        private static void VariantMetafieldsUpdate(BcApi bcapi, ProductDirect pMain, ProductVariant primVariant)
        {
            return;

            //var avail = pMain.productAvailabilityInfo.FirstOrDefault();
            //if (avail != null && avail.firstDate != null)
            //{
            //    VariantMetafieldResponse metafields = bcapi.VariantsMetafieldsGet(primVariant);
            //    if (metafields.meta.pagination.count == 0)
            //    {
            //        bcapi.VariantsMetafieldCreate(primVariant, new VariantMetafield()
            //        {
            //            _namespace = "Info",
            //            description = "Available",
            //            value = avail.firstDate.Value.ToShortDateString(),
            //            key = "Available",
            //            permission_set = "read_and_sf_access"
            //        });
            //    }
            //    else
            //    {
            //        var metaInfo = metafields.data.FirstOrDefault(c => c.key == "Available");
            //        if (metaInfo != null)
            //        {
            //            if (metaInfo.value != avail.firstDate.Value.ToShortDateString())
            //            {
            //                metaInfo.value = avail.firstDate.Value.ToShortDateString();
            //                bcapi.VariantsMetafieldUpdate(primVariant, metaInfo);
            //            }
            //        }
            //    }
            //}
        }



        #endregion


    }
}
