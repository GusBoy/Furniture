using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using BigCommerceAPI;
using BigCommerceAPI.Data;
using FurnitureCommon;

namespace FurnitureService
{
    public class ExportProducts
    {

        
        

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

        public List<Brand> SyncBrandsBigCommerce()
        {
            try
            {
                Program.LogIt(Program.LogType.Info, "SyncBrandsBigCommerce Start", "Brands");

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                List<FurnitureDatabase.Model.BrandDTO> brands = db.GetBrandsListDirect();

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause);
                var bigBrands = bcapi.BrandGetAll().data.ToList();

                Parallel.ForEach(brands, new ParallelOptions() { MaxDegreeOfParallelism = 1 }, brand =>
                {
                    if (String.IsNullOrEmpty(brand.BrandName)) return;

                    string brandCmp =  "/" +Utils.CleanString(brand.BrandName)+"/";
                    var ifExist = bigBrands.FirstOrDefault(x => x.custom_url.url == brandCmp);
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

                            Program.LogIt(Program.LogType.Info, "Brand added (" + brand.BrandName + ")", "BigCom");
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, "SyncBrandsBigCommerce "+brandNew.name+" "+ ex.ToString(),"Brands");
                        }
                    }
                    else
                    {
                        Program.LogIt(Program.LogType.Info, "Brand skip " + brand.BrandName);
                    }
                });                

                Program.LogIt(Program.LogType.Info, "SyncBrandsBigCommerce Finished", "Brands");

                return bigBrands;
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "SyncBrandsBigCommerce " + ex.ToString(), "Brands");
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

                Program.LogIt(Program.LogType.Info, "SyncCategoryBigCommerce Start","BigCom");

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                var hierCats =  db.GetHierarchyCategoriesDirectVer2(SSettings.IgnoreCategoriesExport);


                var categories = new List<FurnitureDatabase.Model.CategoryDTO>();
            
                foreach (var hc in hierCats)
                {
                    categories.Add(new FurnitureDatabase.Model.CategoryDTO() { CategoryName = hc.CategoryName, CategoryLeveledName = hc.CategoryLeveledName, ParentId = hc.ParentId, CategoryId = hc.CategoryId });

                    categories = db.GetHierarchyCategoriesDirectVer2Plan(categories,hc);
                }

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause);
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
                            custom_url = new Custom_Url() { url = "/" + Utils.CleanString(cat.CategoryLeveledName.Replace("-","/")) + "/", is_customized = false }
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
                                }
                            }
                            string urlExist = ifExist.custom_url.url;

                            if (!urlExist.Trim('/').Contains("/"))
                            {
                                string url = Utils.CleanString(cat.CategoryLeveledName.Replace("-", "/"));
                                if (url.Contains("/"))
                                {
                                    ifExist.custom_url.url = "/" + url + "/";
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

                Program.LogIt(Program.LogType.Info, "SyncCategoryBigCommerce Finished", "BigCom");

                return bigCategories;
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "SyncCategoryBigCommerce " + ex.ToString(), "BigCom");
            }

            return null;
        }

        public async Task ClearOutOfStockProducts()
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress))
            {
                var db = new FurnitureDatabase.FDatabase();

                var sku2deleteList = await db.GetProductsImportedSKUOutOfStock();
                var bcapi = new BigCommerceAPI.BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause);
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
                            Program.LogIt(Program.LogType.Info, i + " of " + sku2deleteList.Count + " sku=" + sku + " deleted.", "BigCom");
                        } else
                        {
                            Program.LogIt(Program.LogType.Info, i + " of " + sku2deleteList.Count + " sku=" + sku + " doesn't exist.", "BigCom");
                        }
                    } catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, "ClearOutOfStockProducts sku=" + sku + "\r\n" + ex.ToString(), "BigCom");
                    }
                });

            }
        }

        #region V2
        public void DeleteDiscontinuedProducts()
        {
            string log = "Discontinued";
            try
            {
                Program.LogIt(Program.LogType.Info, "DeleteDiscontinuedProducts Start", log);

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                List<string> mains =  db.GetDiscontinuedProductSkuAll();

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause);
           
                    
                Parallel.ForEach(mains, new ParallelOptions() { MaxDegreeOfParallelism = 1 }, mainSku =>
                {
                       try
                        {

                        var prodDiscontinued = bcapi.ProductGetSku(mainSku);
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
                                                bcapi.OptionValuesDeleteProduct(prodWithVariant.id, op.option_id, op.id);
                                                Program.LogIt(Program.LogType.Info, "delete opvalueid="+op.id, log);
                                           }

                                           bcapi.VariantsDelete(v);
                                            Program.LogIt(Program.LogType.Info, "delete variant="+v.sku, log);
                                        }
                                    }
                                }
                            }

                            bcapi.ProductDelete(""+prodDiscontinued.id);
                             Program.LogIt(Program.LogType.Info, "delete discontinued product ="+prodDiscontinued.sku, log);
                            
                        }

                        _=db.ProductDeleteFullDirectAndApi(mainSku);
                             Program.LogIt(Program.LogType.Info, "delete db discontinued product ="+mainSku, log);
                         
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, "DeleteDiscontinuedProducts " + ex.ToString());
                        }
                });

                Program.LogIt(Program.LogType.Info, "DeleteDiscontinuedProducts Finished", log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "DeleteDiscontinuedProducts " + ex.ToString(), log);
            }
          
        }


        public async Task ExportRemapV2()
        {


           //  new ImportProducts().AutoMapCustomCategory("Furniture - Living Room - Loveseats");

              DeleteDiscontinuedProducts();

             SyncBrandsBigCommerce();



            var bigCats = SyncCategoryBigCommerce();

            if (bigCats == null)
            {
                Program.LogIt(Program.LogType.Error, "ExportToBigCommerce Can't find categories", "BigCom");
                return;
            }
            try
            {
                var db = new FurnitureDatabase.FDatabase();

                var mains = db.GetGroupedProductsDirect("by3All", SSettings.IgnoreSkusExport, SSettings.IgnoreCategoriesExport);//.FindAll(mm=>mm.Info.seriesID== "19202" || mm.Info.seriesID== "24401");

                // mains = new GroupProducts().Convert(mains, ready4Export: true) ;
                mains = new GroupProducts().Convert(mains, ready4Export: false);

                //var arr = new string[]{
                // "D596-124"
                //};

                // mains = mains.FindAll(c => arr.Contains(c.Info.ComplexSku) || c.Entities.Exists(cc => arr.Contains(cc.ComplexSku)));

                //mains = mains.FindAll(cc => cc.Info.SyncError != null);

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause);

                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                var bigBrands = bcapi.BrandGetAll().data.ToList();

                var state = db.GetState();
 
                int cnt = -1;
                var mainsCount = mains.Count;
                if (state.LastBigCommerceUploadSku != null)
                {
                    foreach (var main in mains)
                    {
                        cnt++;
                        if (main.Info.sku == state.LastBigCommerceUploadSku)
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

                        Program.LogIt(Program.LogType.Info, "Try Save " + main.Info.sku,"Remap");

                        var ProductReturn1 = ProductRemapV2(bcapi, bigCategories, main, bigBrands);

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

                        Program.LogIt(Program.LogType.Error, "sku:" + main.Info.sku + "  " +main.Info.ComplexSku +" "+ ex.ToString(), "Remap");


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
                            Program.LogIt(Program.LogType.Info, "pause=" + SSettings.ExportBigCommercePause / 1000 + " sec", "Remap");
                            System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                            goto TooManyRequests;
                        }

                        //workingSku
                    }

                });//foreach 




                await db.StateLastBigCommerceUploadUpdate2NULL();
                Program.LogIt(Program.LogType.Info, "Remap Finished.", "Remap");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), "Remap");
                return;
            }

        }


        public async Task ExportToBigCommerceV3()
          {
             string log = "BigCom";
            try
            {
                new ImportProducts().AutoMapCustomCategory();

                DeleteDiscontinuedProducts();

                SyncBrandsBigCommerce();

                var bigCats = SyncCategoryBigCommerce();

                if (bigCats == null)
                {
                    Program.LogIt(Program.LogType.Error, "ExportToBigCommerce Can't find categories", log);
                    return;
                }

                var db = new FurnitureDatabase.FDatabase();

                var mains = db.GetProductsDirectDateAvailable( SSettings.IgnoreSkusExport);// SSettings.IgnoreCategoriesExport
                 
                mains = new GroupProducts().FillSingleProduct(mains, ready4Export: false, SSettings.IgnoreCategoriesExport);
                   
                mains = new GroupProducts().GroupByAll2All(mains);
                
                // mains = mains.FindAll(c =>c.Info.ComplexSku=="A3000144");

                //mains = mains.FindAll(cc => cc.Info.SyncError != null);

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause,
                      new Action( () =>{
                       Program.LogIt(Program.LogType.Info, "Pause Req:" +SSettings.ExportBigCommercePause+" Threads:"+SSettings.ExportBigCommerceThreadCount, log);
                     })
                    );

                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                var bigBrands = bcapi.BrandGetAll().data.ToList();

                var state = db.GetState();

                var rDetectLeftRight = new Regex("(-(?<side>[LR])\\d-[SI])|(-\\d(?<side>[LR])-[SI])");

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

                var FirstLevel = true;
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

                             var ProductReturn1 = AddProductOrUpdateV3(bcapi, bigCategories, main, bigBrands);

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

                    if ( main.Info.LastUpdateFull < main.Info.Sync2BCdate)
                    {
                        return;
                    }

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
                        db.StateLastBigCommerceUploadUpdateError(main.Info.sku, ex.Message.Substring(0,599)).Wait();
                    }else
                    {
                        db.StateLastBigCommerceUploadUpdateError(main.Info.sku, ex.Message).Wait();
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



            await db.StateLastBigCommerceUploadUpdate2NULL();
            Program.LogIt(Program.LogType.Info, "ExportToBigCommerce Finished.", log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), log);
                return;
            }

        }

        public async Task ExportToBigCommerceV2()
        {


            new ImportProducts().AutoMapCustomCategory();

            DeleteDiscontinuedProducts();

            SyncBrandsBigCommerce();



            var bigCats = SyncCategoryBigCommerce();

            if (bigCats == null)
            {
                Program.LogIt(Program.LogType.Error, "ExportToBigCommerce Can't find categories", "BigCom");
                return;
            }
            try
            {
                var db = new FurnitureDatabase.FDatabase();

                var mains = db.GetGroupedProductsDirect("by3All", SSettings.IgnoreSkusExport, SSettings.IgnoreCategoriesExport);//.FindAll(mm=>mm.Info.seriesID== "19202" || mm.Info.seriesID== "24401");
                 
                //mains = new GroupProducts().Convert(mains, ready4Export: true) ;
                 mains = new GroupProducts().Convert(mains, ready4Export: false);

                //  mains = mains.FindAll(pp => pp.Info.imageSet.Length == 1);



               //mains = mains.FindAll(c => c.Info.ComplexSku == "D596-124");

                 //  mains = mains.FindAll(cc => cc.Info.SyncError != null);

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken,SSettings.ExportBigCommercePause);

                var bigCategories = bcapi.CategoryGetAll().data.ToList();
                var bigBrands = bcapi.BrandGetAll().data.ToList();

                var state = db.GetState();

                var rDetectLeftRight = new Regex("(-(?<side>[LR])\\d-[SI])|(-\\d(?<side>[LR])-[SI])");

                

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
                        if (main.Info.sku == state.LastBigCommerceUploadSku)
                        {
                            state.LastBigCommerceUploadSku = null;
                            break;
                        }
                    }
                }

                if (mains.Count > cnt && cnt !=-1)
                {
                    mains.RemoveRange(0, cnt);
                }
          
            Parallel.ForEach(mains, new ParallelOptions() { MaxDegreeOfParallelism =SSettings.ExportBigCommerceThreadCount }, main =>
            {  
                cnt++;

                TooManyRequests:

                try
                { 
                    Program.LogIt(Program.LogType.Info, "\t\t\t\t" + cnt + " of " + mainsCount);

                    var locDb = new FurnitureDatabase.FDatabase();

                    Product prod = new Product();

                    Program.LogIt(Program.LogType.Info, "Try Save " + main.Info.sku);

                    var ProductReturn1 = AddProductOrUpdateV2(bcapi, bigCategories, main,bigBrands);

                    Program.LogIt(Program.LogType.Info, "Saved " + main.Info.sku+" Left:"
                        +bcapi.LastJsonRequest?.xRateLimitRequestsLeft+" Quota:"
                        +bcapi.LastJsonRequest?.xRateLimitRequestsQuota + " TimeResetMs:" 
                        +bcapi.LastJsonRequest?.xRateLimitTimeResetMs + " TimeWindowMs:" 
                        +bcapi.LastJsonRequest?.xRateLimitTimeWindowMs );

                    VariantArrayResponse variants = new VariantArrayResponse();
                    List<ProductVariant> vars = new List<ProductVariant>();
                  

                    if (main.Entities != null && main.Entities.Count > 0)
                    {
                         
                        if( main.OptionSelected =="Colors" )
                        {
                                CreateOrUpdateColorOptionsV2(bcapi, main.Entities, ProductReturn1, out variants, out vars);
                        }

                        if (main.OptionSelected == "Options")
                        {
                            CreateOrUpdateOptionsV2(bcapi, main.Entities, ProductReturn1, out variants, out vars);
                        }

                        if (main.OptionSelected.Contains("Left/Right"))
                        {
                            CreateOrUpdateSideOptionsV2(new string[] { "Left Arm", "Right Arm" }, bcapi, main.Entities, ProductReturn1, out variants, out vars);
                        }

                        if (main.OptionSelected.Contains("Right/Left"))
                        {
                            CreateOrUpdateSideOptionsV2(new string[] { "Right Arm", "Left Arm" }, bcapi, main.Entities, ProductReturn1, out variants, out vars);
                        }

                        //Left/Right-Colors



                    }

                    #region Update Variants
                    List<ProductVariant> list4Delete = null;
                    if (variants.data != null)
                    {
                        list4Delete = new List<ProductVariant>(variants.data);
                    }else
                    {
                        list4Delete = new List<ProductVariant>();
                    }

                    foreach (var v in vars)
                    {
                        var found = variants.data.FirstOrDefault(vv => vv.sku == v.sku);

                        if (found == null)
                        {
                            if (v.image_url.Contains("image-not-found.png"))
                            {
                                v.image_url = null;
                            }

                            
                                bcapi.VariantsCreate(v);
                                _ = locDb.StateLastBigCommerceUploadUpdate(v.sku, ProductReturn1.id,true).Result;
                                Program.LogIt(Program.LogType.Info, "ExportToBigCommerce Variant Create=" + v.sku, "BigCom");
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
                            if (found.upc != v.upc)
                            {
                                found.upc = v.upc;
                                changedVariant = true;
                            }


                            if (found.option_values.Length != v.option_values.Length)
                            {
                                found.option_values = v.option_values;
                                changedVariant = true;
                            }else
                            {
                                foreach(var vv in found.option_values)
                                {
                                    var foundVV = v.option_values.FirstOrDefault(c => c.id == vv.id);
                                    if( foundVV==null)
                                    {
                                       changedVariant = true;
                                    }else
                                    {
                                       if(foundVV.label != vv.label)
                                       {
                                         changedVariant = true;
                                       }
                                    }

                                }
                            }


                            //image update need

                            if (changedVariant)
                            {
                                bcapi.VariantsUpdate(found);
                                _ = locDb.StateLastBigCommerceUploadUpdate(found.sku, ProductReturn1.id).Result;
                                Program.LogIt(Program.LogType.Info, "ExportToBigCommerce Variant Update=" + found.sku, "BigCom");

                            }else
                            {
                                Program.LogIt(Program.LogType.Info, "ExportToBigCommerce Variant Ignore =" + found.sku, "BigCom");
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
                        if (ProductReturn1.sku != item.sku)
                        {
                            try
                            {
                                string str_error = bcapi.VariantsDelete(item);

                                if (!string.IsNullOrEmpty(str_error))
                                {
                                    Program.LogIt(Program.LogType.Error, "ExportToBigCommerce Variant Delete=" + str_error, "BigCom");
                                }

                            }catch(Exception exx)
                            {
                                  Program.LogIt(Program.LogType.Error, "ExportToBigCommerce Variant Delete=" + exx.ToString(), "BigCom");
                            }
                        }
                    }

                    #endregion

                    _ = locDb.StateLastBigCommerceUploadUpdate(main.Info.sku, ProductReturn1.id).Result;
                }
                catch (Exception ex)
                {
                  
                    Program.LogIt(Program.LogType.Error,"sku:"+main.Info.sku+"  " + ex.ToString(), "BigCom");

                   
                    if (ex.Message.Length>600)
                    {
                        db.StateLastBigCommerceUploadUpdateError(main.Info.sku, ex.Message.Substring(0,599)).Wait();
                    }else
                    {
                        db.StateLastBigCommerceUploadUpdateError(main.Info.sku, ex.Message).Wait();
                    }

                    if (ex.ToString().Contains("Too Many Requests."))
                    {
                        Program.LogIt(Program.LogType.Info, "pause="+ SSettings.ExportBigCommercePause/1000+" sec", "BigCom");
                        System.Threading.Thread.Sleep(SSettings.ExportBigCommercePause);
                        goto TooManyRequests;
                    }

                    //workingSku
                }

            });//foreach 


             

            await db.StateLastBigCommerceUploadUpdate2NULL();
            Program.LogIt(Program.LogType.Info, "ExportToBigCommerce Finished.", "BigCom");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), "BigCom");
                return;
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

                        prodResult = bcapi.ProductGetAllByCategory(page, 100, cat.id);
                        page++;
                        var products = prodResult.data;

                        Program.LogIt(Program.LogType.Info,"p:"+ page + " of " +  prodResult.meta.pagination.total_pages+" cat:"+catsAmount+" of "+bigCategories.Count, "rename");

                        Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = SSettings.ExportBigCommerceThreadCount }, prod =>
                        {
                        try
                        {

                            if (Regex.Match(prod.sku, @"\d{12}").Success == true)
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
              
                int catsAmount = 0;
                foreach (var cat in bigCategories)
                {
                    catsAmount++;
                    int page = 0;
                    ProductReturnByCategoryResponse prodResult = null;
                    do
                    {

                        prodResult = bcapi.ProductGetAllByCategory(page, 10, cat.id);
                        page++;
                        var products = prodResult.data;

                        Program.LogIt(Program.LogType.Info,"p:"+ page + " of " +  prodResult.meta.pagination.total_pages+" cat:"+catsAmount+" of "+bigCategories.Count, "deleted");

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
                                    if (Regex.Match(prod.sku, @"\d{12}").Success == true)
                                    {
                                          list4Skip.Add(prod.sku);
                                    }
                                    else
                                    {
                                        list4Delete.Add("" + prod.id);
                                        list4DeleteSkus.Add(prod.sku);
                                        Program.LogIt(Program.LogType.Info, prod.sku + " deleted in " + cat.custom_url, "deleted");
                                    }
                                }
                        }//);

                            //Program.LogIt(Program.LogType.Info, prod.sku + " skip " + cat.name, "deleted");
                            string deleteIds = String.Join(",", list4Delete);
                            if (!string.IsNullOrEmpty(deleteIds))
                            {
                                bcapi.ProductDelete(deleteIds);
                                Program.LogIt(Program.LogType.Info,String.Join(",",list4DeleteSkus) + " deleted in " + cat.custom_url, "deleted");
                            }

                          
                            Program.LogIt(Program.LogType.Info, String.Join(",", list4Skip) + " skip in " + cat.custom_url, "deleted");
                        
                        
                        
                        }
                        catch (Exception exx)
                        {
                                Program.LogIt(Program.LogType.Error,exx.ToString(), "deleted");
                        }



                       
                        if (prodResult.meta.pagination.total_pages == 0) break;

                    } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);

                }

                   Program.LogIt(Program.LogType.Info, "Finished deleting.", "deleted");
            }
            catch(Exception ex)
            { 
                 Program.LogIt(Program.LogType.Error, ex.ToString(), "deleted");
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

                        prodResult = bcapi.ProductGetAllByCategory(page, 100, cat.id);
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
                                    if (Regex.Match(prod.sku, @"\d{12}").Success == true)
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

                        prodResult = bcapi.ProductGetAllByCategory(page, 100, cat.id);
                        page++;
                        var products = prodResult.data;

                        Program.LogIt(Program.LogType.Info,"p:"+ page + " of " +  prodResult.meta.pagination.total_pages+" cat:"+catsAmount+" of "+bigCategories.Count,logFile);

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
                                    if (Regex.Match(prod.sku, @"\d{12}").Success == true)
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
                
            bool isDefault = true; Dictionary<string, string> ProductLabel = new Dictionary<string, string>();
            foreach (var gVar in groupWithEqualName)
            {
                string image_url = Utils.UrlWellFormed(gVar.itemColorSwatch);

                if (image_url!=null && !bcapi.CheckImageRequest(image_url))
                {
                    var db = new FurnitureDatabase.FDatabase();
                  

                    Program.LogIt(Program.LogType.Error, gVar.sku+ " not found:" + image_url, "BigCom");

                    continue;
                }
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


                var title = String.IsNullOrEmpty(gVar.ProductNameCustom)?Utils.CreateProductName4ExportShort(gVar):(gVar.ProductNameCustom);

                var ov = new OptionValue()
                {
                    label =side+title, // gVar.color,
                    is_default = isDefault,
                    option_display_name = OptionsName
                };

                if (OptionsName == "Colors"  )
                {
                    if (gVar.itemColorSwatch != null)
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
                        if (color != null)
                        {
                            ov.value_data = new { colors = new string[] { color } };
                        }
                        else
                        {
                            Program.LogIt(Program.LogType.Error, "CreateOrUpdateColorOptions:358 " + gVar.color, "HexColor");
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


                var cnts = newOptionsValues.Count(cc => cc.label.Contains(ov.label));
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
                List<OptionValueReturn> ov4delete = new List<OptionValueReturn>(OptionValuesOriginal.data);
                
                foreach(var ovNew in newOptionsValues)
                {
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
                        ovNew.id = bcapi.OptionValuesCreateByProduct(ProductReturn.id, OptionOriginal.id.Value, ovNew).id;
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

                foreach (var pri in gVar.priceInfo)
                {
                    v.price = RoundDownToNintyNine((pri.itemPrice * SSettings.ExportPriceMultiplier));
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

                            bcapi.VariantsCreate(v);
                          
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

         private void CreateOrUpdateSideOptionsV3(string[] arrayValue, BcApi bcapi, List<ProductDirect> groupWithEqualName, ProductReturn ProductReturn, out VariantArrayResponse variants, out List<ProductVariant> vars)
        {
            variants = bcapi.VariantsGetAll(ProductReturn.id);

            string priority = arrayValue[0].Substring(0,1);
            string first = arrayValue[0];
            string second = arrayValue[1];

            #region OptionValues
            List<OptionValue> optionsValues = new List<OptionValue>();

              bool isDefault = true;
              // int i = 0;

              bool is2prod = groupWithEqualName.Count <= 2;

                foreach (var gVar in groupWithEqualName)
                {

                string image_url = Utils.UrlWellFormed(gVar.image);
                if (!bcapi.CheckImageRequest(image_url))
                {
                    var db = new FurnitureDatabase.FDatabase();
                    db.StateLastBigCommerceUploadUpdateError(gVar.sku, "not found:" + image_url).Wait();

                    Program.LogIt(Program.LogType.Error, gVar.sku + " not found:" + image_url, "BigCom");

                    continue;
                }

                string slabel = (gVar.Side == priority) ? (first) : (second);

                    if (!is2prod)
                    {
                      slabel += " " + gVar.color;
                    }

                    optionsValues.Add(new OptionValue()
                    {
                        label = slabel, 
                        is_default = isDefault,
                        option_display_name = "Arm Side",
                        value_data = new { image_url = image_url }

                    }
                    );
                    isDefault = false;
                }
          
            Options opt = new Options()
            {
                display_name = "Arm Side",
                name = "SelectSide" + Guid.NewGuid().ToString(),
                product_id = ProductReturn.id,
                type = "swatch",
                option_values = optionsValues.ToArray()
            };

            var OptionsResult = bcapi.OptionsGetByProduct(ProductReturn.id);

            var OptionReturn = OptionsResult.data.FirstOrDefault(nn => nn.display_name == "Arm Side");

            if (OptionReturn == null)
            {
                OptionReturn = bcapi.OptionsCreateByProduct(ProductReturn.id, opt).data;
            }
            #endregion


            vars = new List<ProductVariant>();
            int ii = -1;
            foreach (var gVar in groupWithEqualName)
            {
                ii++;
                if (ProductReturn.sku == gVar.sku)
                {
                    continue;
                }

                string side = (gVar.Side == priority ) ? (first) : (second);
                if (!is2prod)
                {
                    side += " " + gVar.color;
                }

                ProductVariant v = new ProductVariant()
                {
                    product_id = ProductReturn.id,
                    sku = gVar.sku+"["+ProductReturn.id,
                    image_url = Utils.UrlWellFormed(gVar.image)
                    ,
                    option_values = new OptionValue[1] {
                                        new OptionValue()
                                        {
                                            id=OptionReturn.option_values.FirstOrDefault(vv=>vv.label==side).id,
                                            option_id=OptionReturn.id.Value,
                                            label=side,//label=arrayValue[ii],
                                            option_display_name="Arm Side"
                                        } }

                };
                foreach (var pri in gVar.priceInfo)
                {
                    v.price = RoundDownToNintyNine((pri.itemPrice * SSettings.ExportPriceMultiplier));
                }
                vars.Add(v);
            }
        }

         private void CreateOrUpdateOptionsV3(BcApi bcapi, List<ProductDirect> groupWithEqualName, ProductReturn ProductReturn, out VariantArrayResponse variants, out List<ProductVariant> vars)
        {
            variants = bcapi.VariantsGetAll(ProductReturn.id);

            #region OptionValues
            List<OptionValue> optionsValues = new List<OptionValue>();

            bool isDefault = true;
            int i = 0;
            foreach (var gVar in groupWithEqualName)
            {
                string image_url = Utils.UrlWellFormed(gVar.image);

                if (!bcapi.CheckImageRequest(image_url))
                {
                    var db = new FurnitureDatabase.FDatabase();
                    db.StateLastBigCommerceUploadUpdateError(gVar.sku, "not found:" + image_url).Wait();

                    Program.LogIt(Program.LogType.Error, gVar.sku + " not found:" + image_url, "BigCom");

                    continue;
                }

                i++;

                var ov = new OptionValue()
                {

                    label = "Option " + i,
                    is_default = isDefault,
                    option_display_name = "Option"


                };
                if (!gVar.image.Contains("image-not-found.png"))
                {
                    ov.value_data = new { image_url = image_url };
                }

                optionsValues.Add(ov);


                isDefault = false;
            }

            Options opt = new Options()
            {
                display_name = "Option",
                name = "SelectSize" + Guid.NewGuid().ToString(),
                product_id = ProductReturn.id,
                //  type = "swatch",
                type = "rectangles",
                option_values = optionsValues.ToArray()
            };

            var OptionsResult = bcapi.OptionsGetByProduct(ProductReturn.id);

            var OptionReturn = OptionsResult.data.FirstOrDefault(nn => nn.display_name == "Option");

            if (OptionReturn == null)
            {
                OptionReturn = bcapi.OptionsCreateByProduct(ProductReturn.id, opt).data;
            }
            #endregion


            vars = new List<ProductVariant>(); int ii = 0;
            foreach (var gVar in groupWithEqualName)
            {
                ii++;
                if (ProductReturn.sku == gVar.ComplexSku)
                {
                    continue;
                }
                //(
                var optValue = OptionReturn.option_values.FirstOrDefault(vv => vv.label == "Option " + ii);
                if (optValue != null)
                {
                    bool find = false;
                    foreach(var v in variants.data)
                    {
                        if(v.option_values.FirstOrDefault(l=>l.label== "Option " + ii)!=null)
                        {
                            find = true;
                            break;
                        }
                    }
                    if(!find)
                    { 
                        ProductVariant v = new ProductVariant()
                        {
                            product_id = ProductReturn.id,
                            sku = gVar.ComplexSku+"["+ProductReturn.id,
                            image_url = Utils.UrlWellFormed(gVar.image)
                            ,
                            option_values = new OptionValue[1] {
                                        new OptionValue()
                                        {
                                            id=optValue.id,
                                            option_id=OptionReturn.id.Value,
                                            label="Option "+ii,
                                            option_display_name="Option"
                                        } }

                        };
                        foreach (var pri in gVar.priceInfo)
                        {
                            v.price = RoundDownToNintyNine((pri.itemPrice * SSettings.ExportPriceMultiplier));
                        }
                        vars.Add(v);
                    }
                } 
            }
        }


          
        private void CreateOrUpdateColorOptionsV2(BcApi bcapi, List<ProductDirect> groupWithEqualName, ProductReturn ProductReturn, out VariantArrayResponse variants, out List<ProductVariant> vars)
        {
            variants = bcapi.VariantsGetAll(ProductReturn.id);

            #region OptionValues
            List<OptionValue> optionsValues = new List<OptionValue>();

            bool isDefault = true; Dictionary<string, string> ProductLabel = new Dictionary<string, string>();
            foreach (var gVar in groupWithEqualName)
            {
               string image_url = Utils.UrlWellFormed(gVar.itemColorSwatch);

                if (image_url!=null && !bcapi.CheckImageRequest(image_url))
                {
                    var db = new FurnitureDatabase.FDatabase();
                    db.StateLastBigCommerceUploadUpdateError(gVar.sku,"not found:"+ image_url).Wait();

                    Program.LogIt(Program.LogType.Error, gVar.sku+ " not found:" + image_url, "BigCom");

                    continue;
                }

                var ov = new OptionValue()
                {
                    label = gVar.color,
                    is_default = isDefault,
                    option_display_name = "Color" 
                };

                if (gVar.itemColorSwatch != null)
                {
                    ov.value_data = new { image_url = image_url };
                }
                else
                {
                    string color = Utils.HexColor(gVar.color);
                    if (color != null)
                    {
                        ov.value_data = new { colors = new string[] { color } };
                    }
                    else
                    {
                        Program.LogIt(Program.LogType.Error, "CreateOrUpdateColorOptions:358 " + gVar.color, "HexColor");
                        ov.value_data = new { colors = new string[] { "#ffffff" } };
                    }
                }


                var cnts = optionsValues.Count(cc => cc.label.Contains(ov.label));
                if (cnts > 0)
                {
                    ov.label = ov.label + " " + cnts;
                }
                ProductLabel.Add(gVar.ComplexSku, ov.label);
                optionsValues.Add(ov);


                isDefault = false;
            }

            Options opt = new Options()
            {
                display_name = "Color",
                name = "SelectColor" + Guid.NewGuid().ToString(),
                product_id = ProductReturn.id,
                type = "swatch",
                option_values = optionsValues.ToArray(),
                
            };

            var OptionsResult = bcapi.OptionsGetByProduct(ProductReturn.id);

            var OptionReturn = OptionsResult.data.FirstOrDefault(nn => nn.display_name == "Color");

            if (OptionReturn == null)
            {
                //bcapi.OptionsDeleteById(ProductReturn.id, OptionReturn);
                OptionReturn = bcapi.OptionsCreateByProduct(ProductReturn.id, opt).data;
            }
            //}else
            //{
            //    OptionReturn = bcapi.OptionsUpdateByProduct(ProductReturn.id, opt).data;
            

            //}
            #endregion


            vars = new List<ProductVariant>();
            foreach (var gVar in groupWithEqualName)
            {
                if (ProductReturn.sku == gVar.ComplexSku)
                {
                    continue;
                }

                if(! ProductLabel.ContainsKey(gVar.ComplexSku))
                {
                    continue;
                }

                var oOption = OptionReturn.option_values.FirstOrDefault(vv => vv.label == ProductLabel[gVar.ComplexSku]);


                ProductVariant v = new ProductVariant()
                {
                    product_id = ProductReturn.id,
                    sku = gVar.ComplexSku,
                    image_url = Utils.UrlWellFormed(gVar.image)
                    ,
                    option_values = new OptionValue[1] {
                                        new OptionValue()
                                        {
                                            id=(oOption!=null)?(oOption.id):(0),
                                            option_id=OptionReturn.id.Value,
                                            label=gVar.color,
                                            option_display_name="Color"
                                        } }

                };
                foreach (var pri in gVar.priceInfo)
                {
                    v.price = RoundDownToNintyNine((pri.itemPrice * SSettings.ExportPriceMultiplier));
                }
                vars.Add(v);
            }
        }

        private void CreateOrUpdateSideOptionsV2(string[] arrayValue, BcApi bcapi, List<ProductDirect> groupWithEqualName, ProductReturn ProductReturn, out VariantArrayResponse variants, out List<ProductVariant> vars)
        {
            variants = bcapi.VariantsGetAll(ProductReturn.id);

            string priority = arrayValue[0].Substring(0,1);
            string first = arrayValue[0];
            string second = arrayValue[1];

            #region OptionValues
            List<OptionValue> optionsValues = new List<OptionValue>();

              bool isDefault = true;
              // int i = 0;

              bool is2prod = groupWithEqualName.Count <= 2;

                foreach (var gVar in groupWithEqualName)
                {

                string image_url = Utils.UrlWellFormed(gVar.image);
                if (!bcapi.CheckImageRequest(image_url))
                {
                    var db = new FurnitureDatabase.FDatabase();
                    db.StateLastBigCommerceUploadUpdateError(gVar.sku, "not found:" + image_url).Wait();

                    Program.LogIt(Program.LogType.Error, gVar.sku + " not found:" + image_url, "BigCom");

                    continue;
                }

                string slabel = (gVar.Side == priority) ? (first) : (second);

                    if (!is2prod)
                    {
                      slabel += " " + gVar.color;
                    }

                    optionsValues.Add(new OptionValue()
                    {
                        label = slabel, 
                        is_default = isDefault,
                        option_display_name = "Arm Side",
                        value_data = new { image_url = image_url }

                    }
                    );
                    isDefault = false;
                }
          
            Options opt = new Options()
            {
                display_name = "Arm Side",
                name = "SelectSide" + Guid.NewGuid().ToString(),
                product_id = ProductReturn.id,
                type = "swatch",
                option_values = optionsValues.ToArray()
            };

            var OptionsResult = bcapi.OptionsGetByProduct(ProductReturn.id);

            var OptionReturn = OptionsResult.data.FirstOrDefault(nn => nn.display_name == "Arm Side");

            if (OptionReturn == null)
            {
                OptionReturn = bcapi.OptionsCreateByProduct(ProductReturn.id, opt).data;
            }
            #endregion


            vars = new List<ProductVariant>();
            int ii = -1;
            foreach (var gVar in groupWithEqualName)
            {
                ii++;
                if (ProductReturn.sku == gVar.sku)
                {
                    continue;
                }

                string side = (gVar.Side == priority ) ? (first) : (second);
                if (!is2prod)
                {
                    side += " " + gVar.color;
                }

                ProductVariant v = new ProductVariant()
                {
                    product_id = ProductReturn.id,
                    sku = gVar.sku,
                    image_url = Utils.UrlWellFormed(gVar.image)
                    ,
                    option_values = new OptionValue[1] {
                                        new OptionValue()
                                        {
                                            id=OptionReturn.option_values.FirstOrDefault(vv=>vv.label==side).id,
                                            option_id=OptionReturn.id.Value,
                                            label=side,//label=arrayValue[ii],
                                            option_display_name="Arm Side"
                                        } }

                };
                foreach (var pri in gVar.priceInfo)
                {
                    v.price = RoundDownToNintyNine((pri.itemPrice * SSettings.ExportPriceMultiplier));
                }
                vars.Add(v);
            }
        }

        private void CreateOrUpdateOptionsV2(BcApi bcapi, List<ProductDirect> groupWithEqualName, ProductReturn ProductReturn, out VariantArrayResponse variants, out List<ProductVariant> vars)
        {
            variants = bcapi.VariantsGetAll(ProductReturn.id);

            #region OptionValues
            List<OptionValue> optionsValues = new List<OptionValue>();

            bool isDefault = true;
            int i = 0;
            foreach (var gVar in groupWithEqualName)
            {
                string image_url = Utils.UrlWellFormed(gVar.image);

                if (!bcapi.CheckImageRequest(image_url))
                {
                    var db = new FurnitureDatabase.FDatabase();
                    db.StateLastBigCommerceUploadUpdateError(gVar.sku, "not found:" + image_url).Wait();

                    Program.LogIt(Program.LogType.Error, gVar.sku + " not found:" + image_url, "BigCom");

                    continue;
                }

                i++;

                var ov = new OptionValue()
                {

                    label = "Option " + i,
                    is_default = isDefault,
                    option_display_name = "Option"


                };
                if (!gVar.image.Contains("image-not-found.png"))
                {
                    ov.value_data = new { image_url = image_url };
                }

                optionsValues.Add(ov);


                isDefault = false;
            }

            Options opt = new Options()
            {
                display_name = "Option",
                name = "SelectSize" + Guid.NewGuid().ToString(),
                product_id = ProductReturn.id,
                //  type = "swatch",
                type = "rectangles",
                option_values = optionsValues.ToArray()
            };

            var OptionsResult = bcapi.OptionsGetByProduct(ProductReturn.id);

            var OptionReturn = OptionsResult.data.FirstOrDefault(nn => nn.display_name == "Option");

            if (OptionReturn == null)
            {
                OptionReturn = bcapi.OptionsCreateByProduct(ProductReturn.id, opt).data;
            }
            #endregion


            vars = new List<ProductVariant>(); int ii = 0;
            foreach (var gVar in groupWithEqualName)
            {
                ii++;
                if (ProductReturn.sku == gVar.ComplexSku)
                {
                    continue;
                }
                //(
                var optValue = OptionReturn.option_values.FirstOrDefault(vv => vv.label == "Option " + ii);
                if (optValue != null)
                {
                    bool find = false;
                    foreach(var v in variants.data)
                    {
                        if(v.option_values.FirstOrDefault(l=>l.label== "Option " + ii)!=null)
                        {
                            find = true;
                            break;
                        }
                    }
                    if(!find)
                    { 
                        ProductVariant v = new ProductVariant()
                        {
                            product_id = ProductReturn.id,
                            sku = gVar.ComplexSku,
                            image_url = Utils.UrlWellFormed(gVar.image)
                            ,
                            option_values = new OptionValue[1] {
                                        new OptionValue()
                                        {
                                            id=optValue.id,
                                            option_id=OptionReturn.id.Value,
                                            label="Option "+ii,
                                            option_display_name="Option"
                                        } }

                        };
                        foreach (var pri in gVar.priceInfo)
                        {
                            v.price = RoundDownToNintyNine((pri.itemPrice * SSettings.ExportPriceMultiplier));
                        }
                        vars.Add(v);
                    }
                } 
            }
        }

        public  double RoundDownToNintyNine(double number)
        {
            if (number < 1)
            {
                return 0.99;
            }

            if (number < 100)
            {
                double intPart = Math.Truncate(number);
                double floatPart = number - intPart;
                if (floatPart < 0.5)
                {
                    return (intPart - 1) + 0.99;
                }
                else
                {
                    return intPart + 0.99;
                }
            }
            else
            {
                double tenPart = Math.Truncate(number / 10) * 10;
                double dozenPart = number - tenPart;
                if (dozenPart < 5)
                {
                    return (tenPart - 10) + 9.99;
                }
                else
                {
                    return tenPart + 9.99;
                }
            }
        }
        private ProductReturn  ProductRemapV2(BcApi bcapi, List<Category> bigCategories, MainProductDirect pMain, List<Brand> bigBrands)
        {

            if (pMain.Info.Sync2BC == null) return null;

            var ProductTitle = Utils.CreateProductName4Export(pMain);

            Product prod = new Product();
             
            ProductReturn ProdExist = null;
            try
            { 
                
               ProdExist = bcapi.ProductGetSku( (pMain.Info.ComplexSku));
                ProdExist = bcapi.ProductGetSku( UrlHelper.Encode(pMain.Info.ComplexSku));

               ProdExist = bcapi.ProductGetById(pMain.Info.Sync2BC.Value);
                if (ProdExist != null)
                {
                    prod.id = ProdExist.id;
                    prod.name = ProdExist.name;
                    prod.weight = ProdExist.weight;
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
                         changedProduct.Add("Brand "+brandObj.id);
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
                    string sPrice = "" + RoundDownToNintyNine(pri.itemPrice * SSettings.ExportPriceMultiplier);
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

                    if (ct.Contains("Direct to your Door"))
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

                if (catsIds.Count != prod.categories.Length)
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
                
                

                foreach(var v in prod.variants)
                {

                    bool changedVariant = false;
                    var entity = pMain.Entities.FirstOrDefault(e => e.ComplexSku == v.sku);
                    if(entity==null)
                    {
                        if(pMain.Info.ComplexSku==v.sku)
                        {
                            entity = pMain.Info;
                        }
                    }
                    if (entity != null)
                    {
                        foreach (var pri in entity.priceInfo)
                        {
                            double newprice = RoundDownToNintyNine(pri.itemPrice * SSettings.ExportPriceMultiplier);
                            if( v.price != newprice)
                            {
                                changedProduct.Add("changedVariantPrice "+v.price+"="+newprice);
                                v.price = newprice;
                                changedVariant = true;
                               
                            }
                        }
                    }
                    if (changedVariant)
                    {
                        bcapi.VariantsUpdate(v);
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

         private ProductReturn AddProductOrUpdateV3(BcApi bcapi, List<Category> bigCategories, MainProductDirect pMain, List<Brand> bigBrands)
        {
            string sMetaDescr = SSettings.MetaDescription;
            string pageTitle = SSettings.PageTitle;
            string sDescBottom = SSettings.BottomDescription;
            List<string> listKeywords = SSettings.MetaKeywords;
            string ProdName =String.IsNullOrEmpty(pMain.Info.ProductNameCustom)?Utils.CreateProductName4Export(pMain):pMain.Info.ProductNameCustom;
            listKeywords.InsertRange(0,ProdName.Split(new char[] { ',', ' ' },StringSplitOptions.RemoveEmptyEntries) );

            Product prod = new Product();

   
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
                prod.fixed_cost_shipping_price = SSettings.FixedPriceShipping;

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

            if (prod.name != ProdName)
            {
                prod.name = ProdName;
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
              if (Utils.SubString(prod.description, "<!--vars") != Utils.SubString(pMain.Description,"<!--vars" ))
              {
                        prod.description = pMain.Description + sDescBottom;
                        ProductChanged = true;
              }
                
            }

            

            
            if(prod.upc != (pMain.Info.upc+""))
            {
                prod.upc = pMain.Info.upc;
                ProductChanged = true;
            }

            List<ProductImage> pimages = new List<ProductImage>();
            // int isThumbnail = 0;
            if (ProdExist == null)
            {
                ProductChanged = true;

                string imageUrl = pMain.Info.image;
                if (imageUrl.Contains("-BACK-"))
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
                            imageUrl = pMain.Info.imageSet.FirstOrDefault();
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
            }else
            {
                if( ProdExist.images.FirstOrDefault(c=>c.image_file.Contains("-BACK-") && c.is_thumbnail)!=null  )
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
                        var im = ProdExist.images.First();
                        im.is_thumbnail = true;
                          bcapi.ProductImageUpdate(im);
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

                    if (ProdExist.images.FirstOrDefault(mm => mm.image_file.Contains(sFileName)) != null)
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
              string price =""+ RoundDownToNintyNine(pri.itemPrice * SSettings.ExportPriceMultiplier);
               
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
                
                if( ct.Contains("Direct to your Door")  )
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
                        primVariant.price = Double.Parse( prod.price);
                        primVariant.upc = prod.upc;
                        primVariant.weight =   prod.weight;
                        bcapi.VariantsUpdate(primVariant);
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



        private ProductReturn AddProductOrUpdateV2(BcApi bcapi, List<Category> bigCategories, MainProductDirect pMain, List<Brand> bigBrands)
        {
            string sMetaDescr = SSettings.MetaDescription;
            string pageTitle = SSettings.PageTitle;
            string sDesc = SSettings.BottomDescription;
            List<string> listKeywords = SSettings.MetaKeywords;


            var ProductTitle = Utils.CreateProductName4Export(pMain);

             
            listKeywords.InsertRange(0,ProductTitle.Split(',') );

            Product prod = new Product();
           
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
                    ProdExist = bcapi.ProductGetByName(UrlHelper.Encode(ProductTitle));
                }
                catch
                {
                }
            }

            if (ProdExist != null)
            {
               
                prod.sku = ProdExist.sku;
                prod.name = ProdExist.name;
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
                
                
                prod.meta_description =  ProdExist.name + sMetaDescr;
                string stitle = (ProductTitle + pageTitle);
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
                prod.fixed_cost_shipping_price = SSettings.FixedPriceShipping;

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
           
            string stitle1 = (ProductTitle + pageTitle);
            if(stitle1.Length>200)
            {
                stitle1 = stitle1.Substring(0, 200);
            }

            if (prod.page_title != stitle1)
            {
                prod.page_title =stitle1;
                ProductChanged = true;
            }

            if (prod.meta_description != (ProductTitle+sMetaDescr))
            {
                prod.meta_description = ProductTitle+sMetaDescr;
                ProductChanged = true;
            }

            if (prod.name != ProductTitle)
            {
                prod.name = ProductTitle;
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

            if(prod.description != (pMain.Description+sDesc))
            {
                prod.description = pMain.Description+sDesc;
                ProductChanged = true;
            }
            
            if(prod.upc != (pMain.Info.upc+""))
            {
                prod.upc = pMain.Info.upc;
                ProductChanged = true;
            }


            //prod.primary_image = new ProductImage() { image_url = p.image };
            List<ProductImage> pimages = new List<ProductImage>();

            int isThumbnail = 0;
            foreach (var im in pMain.Info.imageSet)
            {
                isThumbnail++;

                if (ProdExist == null)
                {
                    ProductChanged = true;
                    pimages.Add(new ProductImage()
                    {
                        is_thumbnail = isThumbnail==2 || pMain.Info.imageSet.Length==1,
                        image_url = Utils.UrlWellFormed(im)
                    });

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

                    if (ProdExist.images.FirstOrDefault(mm => mm.image_file.Contains(sFileName)) != null)
                    {
                        continue;
                    }
                    else
                    {
                        pimages.Add(new ProductImage()
                        {
                            is_thumbnail = isThumbnail == 2 || pMain.Info.imageSet.Length == 1,
                            image_url = Utils.UrlWellFormed(im)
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
              string price =""+ RoundDownToNintyNine(pri.itemPrice * SSettings.ExportPriceMultiplier);
               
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
                
                if( ct.Contains("Direct to your Door")  )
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
                        primVariant.price = Double.Parse( prod.price);
                        primVariant.upc = prod.upc;
                        primVariant.weight =   prod.weight;
                        bcapi.VariantsUpdate(primVariant);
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


           return productReturn;
        }


        #endregion

       
    }
}
