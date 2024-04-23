using BigCommerceAPI;
using BigCommerceAPI.Data;
using FurnitureCommon;
using FurnitureService;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Serialization;


/// <summary>
/// tst
/// </summary>


namespace FurnitureFilter
{
    public class FilterBuilder
    {
        private bool dontUploadToWebDav = false;
        private object lockAddList = new object();
        public void Start(string domain = "", string log = "filter")
        {
            try
            {
                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                var bigcommerceSettings = db.GetAllFilterAppSetting(); //SSettings.BigcommerceSettings;

                if (domain != "")
                {
                    bigcommerceSettings = bigcommerceSettings.FindAll(s => s.Domain == domain);
                }


                foreach (var bigcommerceSetting in bigcommerceSettings)
                {
                    try
                    {
                        Program.LogIt(Program.LogType.Info, "Start Site:" + bigcommerceSetting.Domain, log + "_" + bigcommerceSetting.Name);

                        var sitePath = SSettings.BigcommerceProductJsonPath + bigcommerceSetting.Domain;
                        Directory.CreateDirectory(sitePath);


                        var webDavPathCat = bigcommerceSetting.WebDavPath + "/content/Filter";

                        var filterList = GetFilterList(bigcommerceSetting.FilterList);

                        var bcapi = new BcApi(
                                bigcommerceSetting.ClientId,
                                bigcommerceSetting.StoreId,
                                bigcommerceSetting.AccessToken,
                                SSettings.ExportBigCommercePause,
                                new Action(() =>
                                {
                                    Program.LogIt(Program.LogType.Info, "Pause Req:" + SSettings.ExportBigCommercePause + " Threads:" + SSettings.ExportBigCommerceThreadCount, log + "_" + bigcommerceSetting.Name);
                                }));


                        GenerateJsonFromBitcomerceApi(bigcommerceSetting.Domain, sitePath, webDavPathCat + "/Category", bigcommerceSetting, filterList, bcapi);
                        getAllProducts(sitePath, webDavPathCat + "/AllProducts/", bigcommerceSetting, filterList);
                        GenerateBrandJson(bcapi, sitePath + "\\ProductsViewAll.json", sitePath, webDavPathCat + "/Category", bigcommerceSetting);
                        Program.LogIt(Program.LogType.Info, "Uploaded All products:" + bigcommerceSetting.Domain, log + "_" + bigcommerceSetting.Name);
                        Program.LogIt(Program.LogType.Info, "End Site:" + bigcommerceSetting.Domain, log + "_" + bigcommerceSetting.Name);
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, "func Start " + ex.ToString(), log + "_" + bigcommerceSetting.Name);
                    }
                }
            }
            catch (Exception exx)
            {
                Program.LogIt(Program.LogType.Error, "func Start " + exx.ToString(), log);
            }
        }


        public List<string> GetFilterList(string filterListString)
        {
            if (filterListString == null) return new List<string>();

            var filterArrayList = filterListString.Split(';');

            if (filterArrayList.Length != 0)
            {
                return new List<string>(filterArrayList);
            }

            return new List<string>();
        }

        public void GenerateJsonFromBitcomerceApi(string siteName, string path, string webDavPath, BigcommerceSetting bigcommerceSettiing, List<string> filterList, BcApi bcapi)
        {
            List<string> customfields = new List<string>();

            string log = "filter";
            try
            {
                string pathFile = path + "\\produtsWithCategories.json";

                var products = GetAllProductWithCategoriesFromBitcomerceApi(bigcommerceSettiing);

                /*    JsonSerializerSettings settings = new JsonSerializerSettings();
                     settings.NullValueHandling = NullValueHandling.Ignore;*/

                 var json = JsonConvert.SerializeObject(products);

                 File.WriteAllText(pathFile, json);

                var categoryWithProductAndCustomFields = new List<CategoryWithProductAndCustomFields>();

                using (StreamReader r = new StreamReader(pathFile))
                {
                    string json2 = r.ReadToEnd();
                    categoryWithProductAndCustomFields = JsonConvert.DeserializeObject<List<CategoryWithProductAndCustomFields>>(json2);
                }

                var bigBrands = bcapi.BrandGetAll().data.ToList();

                var bb = bigBrands.FirstOrDefault(f => f.name == "Amerock");

                var bigCategories = bcapi.CategoryGetAll().data.ToList();

                /*   var cc = bigCategories.FirstOrDefault(f => f.name == "Deals");

                   bigCategories = bigCategories.Where(b => b.is_visible).ToList();*/

                var cc = bigCategories.FirstOrDefault(f => f.name == "Deals");

                foreach (var categoriesParent in categoryWithProductAndCustomFields)
                {
                    try
                    {
                        foreach (var categoriesChield in categoryWithProductAndCustomFields)
                        {

                            if (categoriesChield.CategoryUrl == "/furniture" && siteName == "furnitureexpresshawaii") continue;

                            foreach (var field in categoriesChield.CustomFilds)
                            {
                                var fild = categoriesParent.CustomFilds.FirstOrDefault(c => c.CustomFieldName == field.CustomFieldName);
                                if (fild == null)
                                {
                                    categoriesParent.CustomFilds.Add(new ListCastomFildsBigComerceApi { CustomFieldName = field.CustomFieldName });
                                }
                            }

                            // if (categoriesChield.CategoryUrl != null && categoriesChield.CategoryUrl.IndexOf(categoriesParent.CategoryUrl.Replace("-2", "").Replace("2", "")) >= 0)
                            if (categoriesChield.CategoryUrl != null && categoriesParent.CategoryUrl != null && categoriesChield.CategoryUrl.StartsWith(categoriesParent.CategoryUrl.Replace("-2", "").Replace("2", "")) == true)
                            {
                                if (bigcommerceSettiing.DontLoadProductsFromSubCats != "True")
                                {
                                    foreach (var product in categoriesChield.Products)
                                    {
                                        var productPatent = categoriesParent.Products.FirstOrDefault(p => p.id == product.id);
                                        if (productPatent == null)
                                        {
                                            product.catNameUrl = categoriesParent.CategoryUrl;
                                            product.catName = categoriesChield.CategoryName;
                                            categoriesParent.Products.Add(product);
                                        }
                                    }
                                }
                            }
                        }

                        Program.LogIt(Program.LogType.Info, "Cat Parent:" + categoriesParent.CategoryUrl + " Prods cnt:" + categoriesParent.Products.Count, log + "_" + bigcommerceSettiing.Name);


                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, "func GenerateJsonFromBitcomerceApi " + ex.ToString(), log + "_" + bigcommerceSettiing.Name);
                    }
                }

                foreach (var categoryWithProductAndCustomField in categoryWithProductAndCustomFields)
                {

                    if (categoryWithProductAndCustomField.CategoryUrl == "/furniture" && siteName == "furnitureexpresshawaii") continue;
                    if (categoryWithProductAndCustomField.CategoryUrl == "/home-office/desk-chairs/")
                    {

                    }


                    try
                    {
                        categoryWithProductAndCustomField.CustomFilds.Insert(0, new ListCastomFildsBigComerceApi
                        {
                            CustomFieldName = "Category"
                        });

                        categoryWithProductAndCustomField.CustomFilds.Insert(1, new ListCastomFildsBigComerceApi
                        {
                            CustomFieldName = "Size"
                        });

                        categoryWithProductAndCustomField.CustomFilds.Insert(2, new ListCastomFildsBigComerceApi
                        {
                            CustomFieldName = "Brand"
                        });


                        if (categoryWithProductAndCustomField.Products != null)
                        {
                            for (int i = 0; i < categoryWithProductAndCustomField.Products.Count; i++)
                            {

                                var product = categoryWithProductAndCustomField.Products[i];

                                if (product.images.Length == 0) continue;
                                var viewProduct = fillProduct(product, bigBrands, categoryWithProductAndCustomField.CategoryName, bigcommerceSettiing, filterList, bigCategories);

                                if (viewProduct.Name == null)
                                {
                                    continue;
                                }

                                foreach (var customFild in viewProduct.CustomField)
                                {
                                    var fild = categoryWithProductAndCustomField.CustomFilds.FirstOrDefault(c => c.CustomFieldName == customFild.Name);

                                    string name = customFild.Value;

                                    if (fild != null)
                                    {
                                        var filter = fild.CastomFields.FirstOrDefault(c => c.Name == name);



                                        if (filter == null)
                                        {
                                            var castomFildBigComerceApi = new CastomFildBigComerceApi()
                                            {
                                                Name = name
                                            };

                                            castomFildBigComerceApi.ProductIds.Add(i);

                                            fild.CastomFields.Add(castomFildBigComerceApi);
                                        }
                                        else if (!filter.ProductIds.Contains(i))
                                        {
                                            filter.ProductIds.Add(i);
                                            //filter.ProductInventoryListAll.Add(viewProduct);
                                        }
                                    }
                                }

                                viewProduct.CategoryUrl = categoryWithProductAndCustomField.CategoryUrl;
                                var pruductNew = categoryWithProductAndCustomField.ProductsView.FirstOrDefault(c => c.ID == viewProduct.ID);

                                if (pruductNew == null)
                                {
                                    categoryWithProductAndCustomField.ProductsView.Add(viewProduct);
                                }
                                else
                                {

                                }

                            }
                            categoryWithProductAndCustomField.Products.Clear();

                            foreach (var customFild in categoryWithProductAndCustomField.CustomFilds)
                            {
                                customFild.CastomFields =
                                    (from num in customFild.CastomFields
                                     orderby num.Name ascending
                                     select num).ToList();
                            }
                        }

                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, "func GenerateJsonFromBitcomerceApi " + ex.ToString(), log + "_" + bigcommerceSettiing.Name);
                    }
                }

                int cntCat = 1;

                foreach (var categoryWithProductAndCustom in categoryWithProductAndCustomFields)
                {
                    try
                    {

                        if (categoryWithProductAndCustom.ProductsView.Count == 0)
                        {
                            continue;
                        }

                        var customFilds = new List<ListCastomFildsBigComerceApi>();

                        foreach (var customFild in categoryWithProductAndCustom.CustomFilds)
                        {
                            customFilds.Add(customFild);
                        }

                        categoryWithProductAndCustom.CustomFilds.Clear();
                        foreach (var customFild in customFilds)
                        {
                            categoryWithProductAndCustom.CustomFilds.Add(customFild);

                            var customfield1 = customfields.FirstOrDefault(c => c == customFild.CustomFieldName);

                            if (customfield1 == null)
                            {
                                customfields.Add(customFild.CustomFieldName);
                            }
                        }


                        /*   var jsonConvert = JsonConvert.SerializeObject(products, settings);

                           var jsonCategory = jsonConvert.Serialize(categoryWithProductAndCustom);*/

                        categoryWithProductAndCustom.Updated = DateTime.Now.ToString();

                        var jsonCategory = JsonConvert.SerializeObject(categoryWithProductAndCustom/*, settings*/);
                        var categoryPuth = path + "\\Categories\\";


                        Directory.CreateDirectory(categoryPuth);
                        var sourceFilePath = categoryPuth + categoryWithProductAndCustom.CategoryUrl.Replace("/", "_") + ".json";
                        File.WriteAllText(sourceFilePath, jsonCategory);


                        UploadFileToWebDavAsync2(webDavPath + "/" + categoryWithProductAndCustom.CategoryUrl.Replace("/", "_").ToLower() + ".json/",
                            sourceFilePath,
                            bigcommerceSettiing.WebDavUser,
                            bigcommerceSettiing.WebDavToken, cntCat, categoryWithProductAndCustomFields.Count);
                        //  Program.LogIt(Program.LogType.Error, "Upload disabled ", log + "_" + bigcommerceSettiing.Name);


                        cntCat++;
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, "func GenerateJsonFromBitcomerceApi " + ex.ToString(), log + "_" + bigcommerceSettiing.Name);
                    }

                }

                var jsonCat = System.Text.Json.JsonSerializer.Serialize(categoryWithProductAndCustomFields);
                File.WriteAllText(path + "\\produtsApiAll.json", jsonCat);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "func GenerateJsonFromBitcomerceApi " + ex.ToString(), bigcommerceSettiing.Name);
            }
        }



        public void UploadAllProducts(string globalPath, List<CategoryWithProductAndCustomFields> categories, string siteName)
        {
            var json = System.Text.Json.JsonSerializer.Serialize(categories);

            string path = globalPath + "\\filter\\produtsApiCategories" + siteName + "All.json";
            File.WriteAllText(path, json);
        }

        public string GetParentCategory(string url)
        {
            var categoryList = url.Split('/');

            if (categoryList.Length > 2)
            {
                return categoryList[categoryList.Length - 2];
            }

            return "";
        }

        public string GetCategoryName(List<Category> categories, string shotCategoryName)
        {
            string categoryName = shotCategoryName;

            foreach (var category in categories)
            {
                if (category.name.Replace(" ", "").ToLower() == shotCategoryName.Replace("-", ""))
                {
                    return category.name;
                }
            }

            return categoryName;
        }

        public int GetCategoryLevel(string categoryUrl)
        {
            int categoryLevel = 0;

            var categories = categoryUrl.Split('/');

            if (categories.Length > 1)
            {
                return categories.Length - 2;
            }

            return categoryLevel;
        }


        public List<CategoryWithProductAndCustomFields> GetAllProductWithCategoriesFromBitcomerceApi(BigcommerceSetting bigcommerceSettiing)
        {
            var categoryWithProductAndCustomFields = new List<CategoryWithProductAndCustomFields>();
            string log = "filter";
            var bcapi = new BcApi(
           bigcommerceSettiing.ClientId,
           bigcommerceSettiing.StoreId,
           bigcommerceSettiing.AccessToken,
           SSettings.ExportBigCommercePause,
                   new Action(() => {
                       Program.LogIt(Program.LogType.Info, "Pause Req:" + SSettings.ExportBigCommercePause + " Threads:" + SSettings.ExportBigCommerceThreadCount, log + "_" + bigcommerceSettiing.Name);
                   })); ;

          

            var bigCategories = bcapi.CategoryGetAll().data.ToList();
            int cntCategories = 0;

            try
            {
                // bigCategories = bigCategories.OrderBy(cc => cc.custom_url.url).ToList();
            }
            catch (Exception ex)
            {

            }
            // bigCategories = bigCategories.FindAll(cc => cc.custom_url.url.StartsWith("/bedroom")).ToList();
            foreach (var cat in bigCategories)
            // int threadsCount = SSettings.ExportBigCommerceThreadCount;
            //Parallel.ForEach(bigCategories, new ParallelOptions() { MaxDegreeOfParallelism = threadsCount }, cat =>
            {

                if (cat.name.IndexOf("Deals") > 0)
                {


                }

                try
                {
                    var categoryWithProductAndCustomField = new CategoryWithProductAndCustomFields();
                    categoryWithProductAndCustomField.CategoryName = cat.name;
                    //categoryWithProductAndCustomField.CategoryUrl = cat.custom_url.url.Replace("-2", "").Replace("-1", "");
                    try
                    {
                        if (cat.custom_url != null)
                        {
                            categoryWithProductAndCustomField.CategoryUrl = cat.custom_url.url.ToLower();
                        }
                    }
                    catch (Exception ex)
                    {

                    }
                    var products = new List<ProductReturnByCategory>();

                    int page = 0;
                    ProductReturnByCategoryResponse prodResult = null;
                    do
                    {

                        var errorCount = 0;
                        try
                        {
                            // link1:
                            prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);

                            var productsByPageing = prodResult.data;

                            foreach (var item in productsByPageing)
                            {
                                if (item.is_visible == false)
                                {
                                    continue;
                                }
                                item.catName = cat.name;
                                item.catNameUrl = cat.custom_url.url;

                                var product = products.FirstOrDefault(c => c.id == item.id);


                                if (product == null)
                                {
                                    products.Add(item);
                                }
                                else
                                {

                                }


                                foreach (var customFild in item.custom_fields)
                                {
                                    var fild = categoryWithProductAndCustomField.CustomFilds.FirstOrDefault(c => c.CustomFieldName == customFild.name);

                                    if (fild == null)
                                    {
                                        categoryWithProductAndCustomField.CustomFilds.Add(new ListCastomFildsBigComerceApi()
                                        {
                                            CustomFieldName = customFild.name,
                                        });
                                    }
                                }
                            }

                            page++;
                        }
                        catch (Exception ex)
                        {

                            errorCount++;
                            Program.LogIt(Program.LogType.Error, "func GetAllProductWithCategoriesFromBitcomerceApi " + ex.ToString(), log + "_" + bigcommerceSettiing.Name);
                            if (errorCount < 3)
                            {
                                //  goto link1;
                            }
                        }

                        if (prodResult.meta.pagination.total_pages == 0) break;

                    } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);

                    categoryWithProductAndCustomField.Products = products.Where(b => b.is_visible).ToList();

                    lock (this.lockAddList)
                    {
                        categoryWithProductAndCustomFields.Add(categoryWithProductAndCustomField);
                    }

                    cntCategories++;
                    Program.LogIt(Program.LogType.Info, "Got Category :" + categoryWithProductAndCustomField.CategoryUrl + ", Product count  - " + categoryWithProductAndCustomField.Products.Count + "   " + cntCategories + " of " + bigCategories.Count, log + "_" + bigcommerceSettiing.Name);

                }
                catch (Exception ex)
                {
                    Program.LogIt(Program.LogType.Error, "func GetAllProductWithCategoriesFromBitcomerceApi category - " + cat.name + ex.ToString(), log + "_" + bigcommerceSettiing.Name);
                }
            } //  );//foreach

            Program.LogIt(Program.LogType.Info, "Site " + bigcommerceSettiing.Name + ", CategoryCount: " + categoryWithProductAndCustomFields.Count, log + "_" + bigcommerceSettiing.Name);

            return categoryWithProductAndCustomFields;
        }

        public List<ProductReturnByCategory> GetAllProductsFromBitcomerceApi()
        {
            var products = new List<ProductReturnByCategory>();

            var bcapi = new BcApi(
                SSettings.BigCommmerceClientId,
                SSettings.BigCommmerceStoreId,
                SSettings.BigCommmerceAccessToken,
                SSettings.ExportBigCommercePause,
                   new Action(() => {
                       Program.LogIt(Program.LogType.Info, "Pause Req:" + SSettings.ExportBigCommercePause + " Threads:" + SSettings.ExportBigCommerceThreadCount, "GetAllProductsFromBitcomerceApi");
                   }));

            var bigCategories = bcapi.CategoryGetAll().data.ToList();

            foreach (var cat in bigCategories)
            {
                int page = 0;
                ProductReturnByCategoryResponse prodResult = null;
                do
                {
                    prodResult = bcapi.ProductGetAllByCategory(page, BcApi.LimitCategoryProduct, cat.id);
                    page++;

                    var productsByPageing = prodResult.data;

                    foreach (var item in productsByPageing)
                    {

                        if (item.custom_fields.Length > 0)
                        {
                            var y = 0;
                        }

                        item.catName = cat.name;
                        item.catNameUrl = cat.custom_url.url;

                        products.Add(item);
                    }

                    if (prodResult.meta.pagination.total_pages == 0) break;

                } while (prodResult.meta.pagination.current_page != prodResult.meta.pagination.total_pages);
            }
            products = products.Where(b => b.is_visible).ToList();

            return products;
        }

        private ViewProduct fillProduct(ProductReturnByCategory product, List<Brand> bigBrands, string categoryName, BigcommerceSetting bigcommerceSettiing, List<string> filterList, List<Category> categories)
        {
            try
            {
                var image = "";

                if (product.sku.ToLower() == "CST-506571-S3".ToLower())
                {

                }

                if (product.images.Length > 0)
                {
                    foreach (var imageO in product.images)
                    {
                        if (imageO.is_thumbnail || imageO.url_standard != "")
                        {
                            image = imageO.url_standard;
                        }
                    }

                    /*    if(image == "")
                        {
                            image = imageO
                        }*/

                }
                else
                {
                    image = "https://cdn11.bigcommerce.com/s-f1as0rqass/stencil/182c9140-854e-013b-e4f7-06ea8e6920a1/e/226d81e0-9527-013b-2a6e-5a2e99bf64ad/img/ProductDefault.gif";
                }

                var brandName = "";
                foreach (var brand in bigBrands)
                {
                    if (brand.id == product.brand_id)
                    {
                        brandName = brand.name;
                        break;
                    }
                }

                var salePrice = product.sale_price;
                if (product.sale_price == 0)
                {
                    salePrice = product.price;
                }


                //  Tempur - Pedic

                var viewProduct = new ViewProduct()
                {
                    Category = categoryName,
                    ID = product.id,
                    Name = product.name,
                    Image = image,
                    SalePrice = salePrice,
                    SalePriceStr = salePrice.ToString(),
                    RetailPriceStr = product.retail_price == 0 ? "" : "$" + product.retail_price.ToString(),
                    PriceStr = product.price == 0 ? "" : "$" + product.price.ToString(),
                    DetailsUrl = product.custom_url == null ? "" : product.custom_url.url,
                    Height = product.height,
                    Width = product.width,
                    Depth = product.depth,
                    Weight = product.weight,
                    HeightStr = product.height.ToString(),
                    WidthStr = product.width.ToString(),
                    DepthStr = product.depth.ToString(),
                    WeightStr = product.weight.ToString(),
                    BrandID = product.brand_id,
                    BrandName = brandName,
                    Inventory_level = product.inventory_level,
                    Inventory_tracking = product.inventory_tracking,
                    Inventory_warning_level = product.inventory_warning_level,
                    Sku = product.sku,
                    MaxPriceStr = null,
                    MinPriceStr = null,
                    IsFeatured = product.is_featured,
                    SortOrder = product.sort_order,
                    TotalSold = product.total_sold
                };


                if (product.variants.Length > 1)
                {
                    viewProduct.MaxPriceStr = String.Format("{0:$#,##0.00;($#,##0.00);Zero}", product.variants.Max(x => x.price));
                    viewProduct.MinPriceStr = String.Format("{0:$#,##0.00;($#,##0.00);Zero}", product.variants.Min(x => x.price));
                }

                /*       if (product.catNameUrl.ToLower().IndexOf("King".ToLower()) > 0)
                       {
                           viewProduct.CustomField.Add(new CustomField
                           {
                               Name = "Bed Size",
                               Value = product.catName                       
                           });
                       }
                       else */
                if (bigcommerceSettiing.DontAddCatsToFilter != "True")
                {
                    int level = GetCategoryLevel(product.catNameUrl) - 1;
                    if (!String.IsNullOrEmpty(product.catName))
                    {
                        if (product.catName.ToLower() == "Cal King".ToLower() ||
                            product.catName.ToLower() == "Twin".ToLower() ||
                            product.catName.ToLower() == "Queen".ToLower() ||
                            product.catName.ToLower() == "Full".ToLower() ||
                            product.catName.ToLower() == "King".ToLower())
                        {
                            viewProduct.CustomField.Add(new CustomField
                            {
                                Name = "Size",
                                Value = product.catName
                            });

                            var catNameShot = GetParentCategory(product.catNameUrl);

                            var fullCatName = GetCategoryName(categories, catNameShot);


                            viewProduct.CustomField.Add(new CustomField
                            {
                                Name = "Category",
                                Value = (level - 1) + fullCatName
                            });
                        }
                        else
                        {

                            viewProduct.CustomField.Add(new CustomField
                            {
                                Name = "Category",
                                Value = level + product.catName//GetCategoryLevel(product.catNameUrl)
                            });
                        }
                    }
                }

                if (brandName != "")
                {
                    viewProduct.CustomField.Add(new CustomField
                    {
                        Name = "Brand",
                        Value = brandName,
                        ID = product.brand_id
                    });
                }

                foreach (var customFild in product.custom_fields)
                {

                    if (filterList.Count > 0)
                    {
                        var filer = filterList.FirstOrDefault(f => f == customFild.name);

                        if (filer == null)
                        {
                            continue;
                        }
                    }

                    if (customFild.name.ToLower() == "style")
                    {
                        viewProduct.CustomField.Add(new CustomField
                        {
                            Name = customFild.name,
                            Value = customFild.value
                        });
                    }
                    else if (customFild.name.ToLower() == "color")
                    {
                        viewProduct.CustomField.Add(new CustomField
                        {
                            Name = customFild.name,
                            Value = customFild.value
                        });
                    }
                    else if (customFild.name.ToLower() == "stock")
                    {
                        viewProduct.CustomField.Add(new CustomField
                        {
                            Name = customFild.name,
                            Value = customFild.value
                        });
                    }
                    else if (customFild.name.ToLower() == "dimensions" || customFild.name.ToLower() == "dimensons" ||
                        customFild.name.ToLower() == "dimension" || customFild.name.ToLower() == "dime" || customFild.name.ToLower() == "dimmensions")
                    {
                        viewProduct.Dimensions = customFild.value;
                        viewProduct = setDimensions(viewProduct, customFild.value, product);

                    }
                    else if (customFild.name.ToLower() == "weight")
                    {
                        try
                        {
                            float? w = float.Parse(customFild.value.Replace(" lbs", ""));
                            if (w != null && w > 0 && viewProduct.Weight == 0) viewProduct.Weight = w;
                        }
                        catch (Exception ex)
                        {
                            customFild.value = Regex.Replace(customFild.value, @"[^\u0000-\u007F]", String.Empty);
                            float? w = float.Parse(customFild.value.Replace(" lbs.", ""));
                            if (w != null && w > 0 && viewProduct.Weight == 0) viewProduct.Weight = w;
                        }
                    }
                    else if (customFild.name.ToLower() == "monthly price")
                    {
                        viewProduct.MonthlyPrice = customFild.value;

                        float? m = float.Parse(customFild.value.Replace("$", ""));

                        if (m != null)
                        {
                            viewProduct.SalePrice = m;
                            viewProduct.SalePriceStr = viewProduct.MonthlyPrice;
                        }
                    }
                    else
                    {
                        viewProduct.CustomField.Add(new CustomField
                        {
                            Name = customFild.name,
                            Value = customFild.value
                        });
                    }
                }


                return viewProduct;
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "func fillProduct " + ex.ToString(), product.ToString());
            }

            return new ViewProduct();
        }

        ViewProduct setDimensions(ViewProduct viewProduct, string value, ProductReturnByCategory customField)
        {
            string[] dimensions = value.ToLower().Split('x');

            for (int i = 0; i < dimensions.Length; i++)
            {
                if (dimensions[i].IndexOf("w") > 0)
                {
                    var width = dimensions[i].Replace("w.", "").Replace("w", "").Replace(" ", "").Replace("\"", "").Trim();

                    try
                    {
                        float? w = float.Parse(width);
                        if (w != null && w > 0) viewProduct.Width = w;
                        else
                        {

                        }
                    }
                    catch
                    {

                    }

                    if (viewProduct.Width == 0)
                    {

                    }

                    // break;
                }
                else if (dimensions[i].IndexOf("h") > 0)
                {
                    var height = dimensions[i].Replace("h.", "").Replace("h", "").Replace(" ", "").Replace("\"", "").Trim();
                    try
                    {
                        float? h = float.Parse(height);
                        if (h != null && h > 0) viewProduct.Height = h;
                        else
                        {

                        }
                    }
                    catch
                    {

                    }

                    if (viewProduct.Height == 0)
                    {

                    }

                    //   break;
                }
                else if (dimensions[i].IndexOf("d") > 0)
                {
                    var depth = dimensions[i].Replace("d.", "").Replace("d", "").Replace(" ", "").Replace("\"", "").Trim();
                    try
                    {
                        float? d = float.Parse(depth);
                        if (d != null && d > 0)
                        {
                            viewProduct.Depth = d;
                        }
                        else
                        {

                        }
                    }
                    catch
                    {

                    }

                    if (viewProduct.Depth == 0)
                    {

                    }

                }
                else
                {

                    string[] dim = value.ToLower().Split('x');

                    bool success = false;
                    if (dim.Length > 0)
                    {
                        float ww;
                        success = float.TryParse(dim[0], out ww);
                        if (success && viewProduct.Width == 0)
                        {
                            viewProduct.Width = ww;
                        }
                    }

                    if (dim.Length > 1)
                    {
                        float hh;
                        success = float.TryParse(dim[1], out hh);
                        if (success && viewProduct.Height == 0)
                        {
                            viewProduct.Height = hh;
                        }
                    }

                    if (dim.Length > 2 && viewProduct.Depth == 0)
                    {
                        float dd;
                        success = float.TryParse(dim[2], out dd);
                        if (success)
                        {
                            viewProduct.Depth = dd;
                        }
                    }
                }
            }

            return viewProduct;
        }

        private void UploadFileToWebDavAsync2(string path, string sourceFilePath, string login, string password, int cnt, int all)
        {
            string log = "filterUpload";

            if (dontUploadToWebDav)
            {
                Program.LogIt(Program.LogType.Info, "FAKE upload " + sourceFilePath, log);
                return;
            }

            try
            {
                var webClient = new WebClient();
                webClient.Credentials = new NetworkCredential(login, password);
                webClient.UploadFile(path, "PUT", sourceFilePath);
                webClient.Dispose();

                Program.LogIt(Program.LogType.Info, "Uploaded -  " + cnt + " of " + all + " " + path, log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "func UploadFileToWebDavAsyn " + sourceFilePath + "\r\n" + ex.ToString(), log);
            }
        }

        public List<BigcommerceSetting> GetSettins()
        {
            var bigcommerceSettiings = new List<BigcommerceSetting>();

            bigcommerceSettiings.Add(new BigcommerceSetting
            {
                Name = "Brakenridge Furniture Company",
                ClientId = "jwx1mtrjnoq6vl7cbns94g0afm8aane",
                StoreId = "ulecrvdz85",
                AccessToken = "5ggazy1mthcposojuqvj3a8n7es1mdk",
                WebDavUser = "usicov@gmail.com",
                WebDavToken = "6cb451a9067252dcd4494cf710e5eed6dd02b0e1"
            });

            bigcommerceSettiings.Add(new BigcommerceSetting
            {
                Name = "BCI Rents",
                ClientId = "jwx1mtrjnoq6vl7cbns94g0afm8aane",
                StoreId = "938gzgkyw4",
                AccessToken = "blm4ri71626r1lx2caynkorzg5jyqnh",
                WebDavUser = "usicov@gmail.com",
                WebDavToken = "e67c6129a3855be3adb5d6e2d7483220b6bd7a2c"
            });

            bigcommerceSettiings.Add(new BigcommerceSetting
            {
                Name = "Discount Home Furniture",
                ClientId = "p8u2c13fe9j4fnp6l6f431wi1r3tzvs",
                StoreId = "9s96q01x2x",
                AccessToken = "6uy9up3yefs4osx5cu214m867edkgrq",
                WebDavUser = "usicov@gmail.com",
                WebDavToken = "c4c34a521a50d6f08cf261bfc0e9ea61b08572c3"
            });

            bigcommerceSettiings.Add(new BigcommerceSetting
            {
                Name = "Furniture Express Hawaii",
                ClientId = "zriuyrgdr0id55mt39c8by1v658ip5",
                StoreId = "lgywm3ayo5",
                AccessToken = "lxihb9e6u1tupvoguegr0tt35pe3jga",
                WebDavUser = "usicov@gmail.com",
                WebDavToken = "e8e785af94ffe7f30196ef7cbadc55b6c8326c16"
            });

            bigcommerceSettiings.Add(new BigcommerceSetting
            {
                Name = "",
                ClientId = "",
                StoreId = "",
                AccessToken = "",
                WebDavUser = "usicov@gmail.com",
                WebDavToken = ""
            });

            bigcommerceSettiings.Add(new BigcommerceSetting
            {
                Name = "",
                ClientId = "",
                StoreId = "",
                AccessToken = "",
                WebDavUser = "usicov@gmail.com",
                WebDavToken = ""
            });

            bigcommerceSettiings.Add(new BigcommerceSetting
            {
                Name = "",
                ClientId = "",
                StoreId = "",
                AccessToken = "",
                WebDavUser = "usicov@gmail.com",
                WebDavToken = ""
            });

            bigcommerceSettiings.Add(new BigcommerceSetting
            {
                Name = "",
                ClientId = "",
                StoreId = "",
                AccessToken = "",
                WebDavUser = "usicov@gmail.com",
                WebDavToken = ""
            });

            bigcommerceSettiings.Add(new BigcommerceSetting
            {
                Name = "",
                ClientId = "",
                StoreId = "",
                AccessToken = "",
                WebDavUser = "usicov@gmail.com",
                WebDavToken = ""
            });

            bigcommerceSettiings.Add(new BigcommerceSetting
            {
                Name = "",
                ClientId = "",
                StoreId = "",
                AccessToken = "",
                WebDavUser = "usicov@gmail.com",
                WebDavToken = ""
            });

            return bigcommerceSettiings;
        }

        public List<ViewProduct> getAllProducts(string globalPath, string webdavPuth, BigcommerceSetting bigcommerceSettiing, List<string> filterList)
        {
            var products = new List<ViewProduct>();
            string log = "filter";
            try
            {
                var bcapi = new BcApi(
                  SSettings.BigCommmerceClientId,
                  SSettings.BigCommmerceStoreId,
                  SSettings.BigCommmerceAccessToken,
                  SSettings.ExportBigCommercePause,
                   new Action(() => {
                       Program.LogIt(Program.LogType.Info, "Pause Req:" + SSettings.ExportBigCommercePause + " Threads:" + SSettings.ExportBigCommerceThreadCount, log + "_" + bigcommerceSettiing.Name);
                   }));


                var bigBrands = bcapi.BrandGetAll().data.ToList();
                var bigCategories = bcapi.CategoryGetAll().data.Where(b => b.is_visible).ToList();

                var categoriesWithProductAndCustomFields = new List<CategoryWithProductAndCustomFields>();
                using (StreamReader r = new StreamReader(globalPath + "\\produtsApiAll.json"))
                {
                    string json4 = r.ReadToEnd();
                    categoriesWithProductAndCustomFields = JsonConvert.DeserializeObject<List<CategoryWithProductAndCustomFields>>(json4);
                }

                foreach (var categoryWithProductAndCustomFields in categoriesWithProductAndCustomFields)
                {
                    foreach (var viewProduct in categoryWithProductAndCustomFields.ProductsView)
                    {

                        var newProduct = products.FirstOrDefault(v => v.ID == viewProduct.ID);
                        if (newProduct == null)
                        {
                            products.Add(viewProduct);
                        }
                        else
                        {
                            // var f = 0;
                        }
                    }
                }


                /*    foreach (var product in productsAll)
                    {

                        var viewProduct = fillProduct(product, bigBrands, "");
                        viewProduct.Category = product.catName;
                        viewProduct.CategoryUrl = product.catNameUrl;

                        if (viewProduct.Category.ToLower() != "ARCHIVE - DO NOT DESTROY".ToLower())
                        {

                        }

                        foreach (var customFild in product.custom_fields)
                        {
                            viewProduct.CustomField.Add(new CustomField()
                            {
                                Name = customFild.name,
                                Value = customFild.value
                            });
                        }

                        var newProduct = products.FirstOrDefault(v => v.ID == viewProduct.ID);
                        if (newProduct == null)
                        {
                            products.Add(viewProduct);
                        }
                        else
                        {
                            var f = 0;
                        }
                    }
                */
                var jsonProductsAll = System.Text.Json.JsonSerializer.Serialize(products);
                var filePath = globalPath + "\\ProductsViewAll.json";

                File.WriteAllText(filePath, jsonProductsAll);

                UploadFileToWebDavAsync2(webdavPuth + "/" + "ProductsViewAll.json",
                  filePath, bigcommerceSettiing.WebDavUser, bigcommerceSettiing.WebDavToken, 1, 1);

                filePath = globalPath + "\\stats.json";

                File.WriteAllText(filePath, System.Text.Json.JsonSerializer.Serialize(new FurnitureCommon.Stats() { Updated = DateTime.Now }));

                UploadFileToWebDavAsync2(webdavPuth + "/" + "stats.json",
                    filePath, bigcommerceSettiing.WebDavUser, bigcommerceSettiing.WebDavToken, 1, 1);

            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "func getAllProducts " + webdavPuth + "\r\n" + ex.ToString(), log + "_" + bigcommerceSettiing.Name);
            }

            return products;
        }


        public void GenerateBrandJson(BcApi bcapi, string searchFileName, string path, string webDavPath, BigcommerceSetting bigcommerceSetting)
        {
            var brandsWithProductAndCustomFields = new List<CategoryWithProductAndCustomFields>();

            var bigBrands = bcapi.BrandGetAll().data.ToList();

            var br = bigBrands.FirstOrDefault(b => b.id == 596);


            int cntCat = 1;

            var productsAll = new List<ViewProduct>();
            using (StreamReader r = new StreamReader(searchFileName))
            {
                string json4 = r.ReadToEnd();
                productsAll = JsonConvert.DeserializeObject<List<ViewProduct>>(json4);
            }


            foreach (var brand in bigBrands)
            {

                if (brand.name == "East Urban Home")
                {

                }

                var brandWithProductAndCustomFields = getCategoryAsBrands(searchFileName, brand.id, productsAll);

                if (brandWithProductAndCustomFields.ProductsView.Count == 0) continue;

                brandWithProductAndCustomFields.CategoryUrl = brand.custom_url.url;
                brandWithProductAndCustomFields.CategoryName = brand.name;

                brandWithProductAndCustomFields.Updated = DateTime.Now.ToString();

                var jsonCategory = JsonConvert.SerializeObject(brandWithProductAndCustomFields/*, settings*/);
                var categoryPuth = path + "\\Brands\\";


                Directory.CreateDirectory(categoryPuth);
                var sourceFilePath = categoryPuth + brandWithProductAndCustomFields.CategoryUrl.Replace("/", "_") + ".json";
                File.WriteAllText(sourceFilePath, jsonCategory);


                UploadFileToWebDavAsync2(webDavPath + "/" + brandWithProductAndCustomFields.CategoryUrl.Replace("-", "").Replace("/", "_").ToLower() + ".json/",
                   sourceFilePath,
                   bigcommerceSetting.WebDavUser,
                   bigcommerceSetting.WebDavToken, cntCat, bigBrands.Count);

                cntCat++;

                // brandsWithProductAndCustomFields.Add(brandWithProductAndCustomFields);
            }
        }

        public CategoryWithProductAndCustomFields getCategoryAsBrands(string searchFileName, int id, List<ViewProduct> productsAll)
        {

            // using (StreamReader r = new StreamReader(Server.MapPath("/filter/" + storeId + ".json")))


            // var selectedProducts = productsAll.Where(p => p.BrandName.ToLower() == brandname.ToLower()).ToList();

            var selectedProducts = productsAll.Where(p => p.BrandID == id).ToList();

            var categoryWithProductAndCustomField = new CategoryWithProductAndCustomFields();

            foreach (var item in selectedProducts)
            {
                var pruductNew = categoryWithProductAndCustomField.ProductsView.FirstOrDefault(c => c.ID == item.ID);

                if (pruductNew == null)
                {
                    categoryWithProductAndCustomField.ProductsView.Add(item);
                }

                foreach (var customFild in item.CustomField)
                {
                    var fild = categoryWithProductAndCustomField.CustomFilds.FirstOrDefault(c => c.CustomFieldName == customFild.Name);

                    if (fild == null)
                    {
                        categoryWithProductAndCustomField.CustomFilds.Add(new ListCastomFildsBigComerceApi()
                        {
                            CustomFieldName = customFild.Name
                        });
                    }
                }
            }

            for (int i = 0; i < categoryWithProductAndCustomField.ProductsView.Count; i++)
            {
                var product = categoryWithProductAndCustomField.ProductsView[i];

                foreach (var customFild in product.CustomField)
                {
                    if (customFild.Name == "Dimensions" | customFild.Name == "Weight" || customFild.Name == "Dimesnions")
                    {
                        continue;
                    }

                    var fild = categoryWithProductAndCustomField.CustomFilds.FirstOrDefault(c => c.CustomFieldName == customFild.Name);

                    if (fild != null)
                    {
                        var filter = fild.CastomFields.FirstOrDefault(c => c.Name == customFild.Value);

                        if (filter == null)
                        {
                            var castomFildBigComerceApi = new CastomFildBigComerceApi()
                            {
                                Name = customFild.Value
                            };

                            castomFildBigComerceApi.ProductIds.Add(i);
                            //    castomFildBigComerceApi.ProductInventoryListAll.Add(viewProduct);

                            fild.CastomFields.Add(castomFildBigComerceApi);
                        }
                        else if (!filter.ProductIds.Contains(i))
                        {
                            filter.ProductIds.Add(i);
                            //   filter.ProductInventoryListAll.Add(product);
                        }
                    }
                }
            }

            categoryWithProductAndCustomField.CustomFilds =
                categoryWithProductAndCustomField.CustomFilds.Where(c => c.CustomFieldName != "Dimensions"
                && c.CustomFieldName != "Weight" && c.CustomFieldName != "Dimesnions").ToList();

            return categoryWithProductAndCustomField;
        }
        /*
        public CategoryWithProductAndCustomFields searchProducts(string q, string storeId)
        {
            var productsAll = new List<ViewProduct>();
            // using (StreamReader r = new StreamReader(Server.MapPath("/filter/" + storeId + ".json")))
            using (StreamReader r = new StreamReader(Server.MapPath("/filter/ApiSearchAllOrange5Product.json")))
            {
                string json4 = r.ReadToEnd();
                productsAll = JsonConvert.DeserializeObject<List<ViewProduct>>(json4);
            }

            var selectedProducts = productsAll
                  .Where(p =>
                  (p.Name != null && p.Name.ToLower().Contains(q.ToLower())) ||
                  (p.CategoryUrl != null && p.CategoryUrl.ToLower().Contains(q.ToLower())) ||
                  (p.BrandName != null && p.BrandName.ToLower() == q.ToLower()) ||
                  (p.Sku != null && p.Sku.ToLower() == q.ToLower()))
                  .ToList();

            var categoryWithProductAndCustomField = new CategoryWithProductAndCustomFields();

            foreach (var item in selectedProducts)
            {
                categoryWithProductAndCustomField.ProductsView.Add(item);
                foreach (var customFild in item.CustomField)
                {
                    var fild = categoryWithProductAndCustomField.CustomFilds.FirstOrDefault(c => c.CustomFieldName == customFild.Name);

                    if (fild == null)
                    {
                        categoryWithProductAndCustomField.CustomFilds.Add(new ListCastomFildsBigComerceApi()
                        {
                            CustomFieldName = customFild.Name
                        });
                    }
                }
            }

            for (int i = 0; i < categoryWithProductAndCustomField.ProductsView.Count; i++)
            {
                var product = categoryWithProductAndCustomField.ProductsView[i];

                foreach (var customFild in product.CustomField)
                {
                    if (customFild.Name == "Dimensions" | customFild.Name == "Weight" || customFild.Name == "Dimesnions")
                    {
                        continue;
                    }

                    var fild = categoryWithProductAndCustomField.CustomFilds.FirstOrDefault(c => c.CustomFieldName == customFild.Name);

                    if (fild != null)
                    {
                        var filter = fild.CastomFields.FirstOrDefault(c => c.Name == customFild.Value);

                        if (filter == null)
                        {
                            var castomFildBigComerceApi = new CastomFildBigComerceApi()
                            {
                                Name = customFild.Value
                            };

                            castomFildBigComerceApi.ProductIds.Add(i);

                            //    castomFildBigComerceApi.ProductInventoryListAll.Add(viewProduct);

                            fild.CastomFields.Add(castomFildBigComerceApi);
                        }
                        else if (!filter.ProductIds.Contains(i))
                        {
                            filter.ProductIds.Add(i);
                            //   filter.ProductInventoryListAll.Add(product);
                        }
                    }
                }
            }

            categoryWithProductAndCustomField.CustomFilds =
                categoryWithProductAndCustomField.CustomFilds.Where(c => c.CustomFieldName != "Dimensions"
                && c.CustomFieldName != "Weight" && c.CustomFieldName != "Dimesnions").ToList();

            return categoryWithProductAndCustomField;
        }
        */
    }
}
