using Furniture5.Models;
using FurnitureCommon;
using FurnitureDatabase.Model;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Runtime.Caching;

namespace Furniture5.Code
{
    public static class CacheSetting
    {
        public static bool IsUpdated()
        {
            DateTime newDate = (DateTime)new FurnitureDatabase.FDatabase().GetLastAshelyUpdateDate();
            var lastDate = MemoryCache.Default["lastDate"];

            if (lastDate == null || newDate > (DateTime)lastDate)
            {
                MemoryCache.Default["lastDate"] = newDate;
                return true;
            }

            return false;
        }

        public static List<ProductImportedDTO> GetProducts()
        {
            var db = new FurnitureDatabase.FDatabase();
            var products = MemoryCache.Default["products"];
            if (products == null || IsUpdated())
            {
                products = (List<ProductImportedDTO>)db.GetProductAll();
                MemoryCache.Default["products"] = products;
            }

            return (List<ProductImportedDTO>)products;
        }

        public static List<ProductImportedDTO> GetProductAllWithPrice()
        {
            var db = new FurnitureDatabase.FDatabase();
            var products = MemoryCache.Default["productsWithPrice"];
            if (products == null || IsUpdated())
            {
                products = (List<ProductImportedDTO>)db.GetProductAllWithPrice();
                MemoryCache.Default["productsWithPrice"] = products;
            }

            return (List<ProductImportedDTO>)products;
        }

        public static List<ViewProduct> GetProductAllWithFullData()
        {
            List<ViewProduct> productInventoryListAll = (List<ViewProduct>)MemoryCache.Default["producstAllWithFullData"];

            if (productInventoryListAll == null || IsUpdated())
            {
                productInventoryListAll = new List<ViewProduct>();
                var prodsDTO = CacheSetting.GetProductAllWithPrice();

                foreach (var prod in prodsDTO)
                {
                    var prodFull = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(prod.FullData);

                    var inventoryModel = new ViewProduct
                    {
                        Name = prodFull.alternateDescription3,
                        Color = prodFull.color,
                        Price = prod.Price,
                        Image = prodFull.image,
                        Category = prod.CategoryWondersign
                    };

                    if (String.IsNullOrEmpty(inventoryModel.Image) && prodFull.imageSet.Length > 0)
                    {
                        inventoryModel.Image = prodFull.imageSet[0];
                        productInventoryListAll.Add(inventoryModel);
                    }
                }
             
                MemoryCache.Default["producstAllWithFullData"] = productInventoryListAll;
            }

            return productInventoryListAll;
        }

        public static IList GetListCategoriesWithColor()
        {
            var database = new FurnitureDatabase.FDatabase();

            var categoriesWithColorCount = (List<CategoryWithColorCount>)MemoryCache.Default["categoriesWithColor"];
            if (categoriesWithColorCount == null || IsUpdated())
            {
                categoriesWithColorCount = new List<CategoryWithColorCount>();
                var prodsDTO = CacheSetting.GetProductAllWithFullData();
                var categories = database.GetListCategoriesDirect();
                var colors = database.GetAllColorsFromProductImported().OrderBy(x => x.Color).ToList();
               
                foreach (var category in categories)
                {
                    var collorsCount = new List<CollorCount>();

                    foreach (var color in colors)
                    {
                        try
                        {
                            var productInventoryListAll = new List<ViewProduct>();
                            var products = (from c in prodsDTO where c.Color == color.Color && c.Category.Contains(category.CategoryName) select c).ToList();

                            if (products.Count > 0)
                            {
                                foreach (var product in products)
                                {
                                    var p = productInventoryListAll.FirstOrDefault(c => c.Name == product.Name);

                                    if (p == null)
                                    {
                                        productInventoryListAll.Add(product);
                                    }
                                }

                                collorsCount.Add(new CollorCount
                                {
                                    ColorName = color.Color,
                                    Count = productInventoryListAll.Count,
                                    ProductInventoryListAll = productInventoryListAll
                                });
                            }
                        }
                        catch { }
                    }

                    var categoryWithColorCount = categoriesWithColorCount.FirstOrDefault(c => c.CategoryName == category.CategoryName);
                        if (collorsCount.Count > 0 && categoryWithColorCount == null)
                        {
                             
                            categoriesWithColorCount.Add(
                                new CategoryWithColorCount
                                {
                                    CategoryName = category.CategoryName,
                                    CollorsCount = collorsCount
                                });
                        }
                    
                }

                 MemoryCache.Default["categoriesWithColor"] = categoriesWithColorCount;
            }

            return categoriesWithColorCount;
        }

        public static IList GetListCategoriesWithStyle()
        {
            var database = new FurnitureDatabase.FDatabase();

            var categoriesWithColorCount = (List<CategoryWithColorCount>)MemoryCache.Default["categoriesWithColor"];
            if (categoriesWithColorCount == null || IsUpdated())
            {
                categoriesWithColorCount = new List<CategoryWithColorCount>();
                var prodsDTO = CacheSetting.GetProductAllWithFullData();
                var categories = database.GetListCategoriesDirect();
                var colors = database.GetAllColorsFromProductImported().OrderBy(x => x.Color).ToList();

                foreach (var category in categories)
                {
                    var collorsCount = new List<CollorCount>();

                    foreach (var color in colors)
                    {
                        try
                        {
                            var productInventoryListAll = new List<ViewProduct>();
                            var products = (from c in prodsDTO where c.Color == color.Color && c.Category.Contains(category.CategoryName) select c).ToList();

                            if (products.Count > 0)
                            {
                                foreach (var product in products)
                                {
                                    var p = productInventoryListAll.FirstOrDefault(c => c.Name == product.Name);

                                    if (p == null)
                                    {
                                        productInventoryListAll.Add(product);
                                    }
                                }

                                collorsCount.Add(new CollorCount
                                {
                                    ColorName = color.Color,
                                    Count = productInventoryListAll.Count,
                                    ProductInventoryListAll = productInventoryListAll
                                });
                            }
                        }
                        catch { }
                    }

                    var categoryWithColorCount = categoriesWithColorCount.FirstOrDefault(c => c.CategoryName == category.CategoryName);
                    if (collorsCount.Count > 0 && categoryWithColorCount == null)
                    {

                        categoriesWithColorCount.Add(
                            new CategoryWithColorCount
                            {
                                CategoryName = category.CategoryName,
                                CollorsCount = collorsCount
                            });
                    }

                }

                MemoryCache.Default["categoriesWithColor"] = categoriesWithColorCount;
            }

            return categoriesWithColorCount;
        }

        public static List<ProductAvailableDTO> ProductsAvalable()
        {
            var db = new FurnitureDatabase.FDatabase();
            var productsAvalable = MemoryCache.Default["productsAvalable"];
            if (productsAvalable == null || IsUpdated())
            {
                productsAvalable = (List<ProductAvailableDTO>)db.GetProductsAvailable();
                MemoryCache.Default["productsAvalable"] = productsAvalable;
            }

            return (List<ProductAvailableDTO>)productsAvalable;
        }

        public static List<ProductDirect> GetAllProductsDirect()
        {
            var db = new FurnitureDatabase.FDatabase();
            var prodsDTO = MemoryCache.Default["AllProductsDirect"];
            if (prodsDTO == null || IsUpdated())
            {
                prodsDTO = (List<ProductDirect>)db.LoadItemsProductDirect();
                MemoryCache.Default["AllProductsDirect"] = prodsDTO;
            }

            return (List<ProductDirect>)prodsDTO;
        }

        public static List<CategoryDTO> GetCategories()
        {
            var db = new FurnitureDatabase.FDatabase();
          
            var categories = new List<CategoryDTO>();

       //     if (categories == null || IsUpdated())
        //    {
                categories = db.GetHierarchyCategoriesDirectVer2();

                var categoriesWithOutgnores = new List<CategoryDTO>();

                if (SSettings.IgnoreCategories != null)
                {
                    foreach (var category in categories)
                    {
                        int k = 0;
                        foreach (var sIgnore in SSettings.IgnoreCategories)
                        {
                            if (category.CategoryName != sIgnore)
                            {
                                k++;
                            }
                        }

                        if (k == SSettings.IgnoreCategories.Count)
                        {
                            categoriesWithOutgnores.Add(category);
                        }
                    }
                }

                categories = categoriesWithOutgnores;
            //    MemoryCache.Default["categories"] = categories;
        /*    }
            else
            {
                categories = (List<CategoryDTO>)MemoryCache.Default["categories"];
            }*/

            return categories;
        }
    }
}