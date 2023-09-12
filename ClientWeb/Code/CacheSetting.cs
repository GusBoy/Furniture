namespace ClientWeb.Code
{
    //public static class CacheSetting
    //{
    //    public static bool IsUpdated()
    //    {
    //        DateTime newDate = (DateTime)new FurnitureDatabase.FDatabase().GetLastAshelyUpdateDate();
    //        var lastDate = System.Runtime.Caching.MemoryCache.Default["lastDate"];

    //        if (lastDate == null || newDate > (DateTime)lastDate)
    //        {
    //            System.Runtime.Caching.MemoryCache.Default["lastDate"] = newDate;
    //            return true;
    //        }

    //        return false;
    //    }

    //    public static List<ProductImportedDTO> GetProducts()
    //    {
    //        FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
    //        var products = System.Runtime.Caching.MemoryCache.Default["products"];
    //        if (products == null || IsUpdated())
    //        {
    //            products = (List<ProductImportedDTO>)db.GetProductAll();
    //            System.Runtime.Caching.MemoryCache.Default["products"] = products;
    //        }

    //        return (List<ProductImportedDTO>)products;
    //    }

    //    public static List<ProductAvailableDTO> ProductsAvalable()
    //    {
    //        FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
    //        var productsAvalable = System.Runtime.Caching.MemoryCache.Default["productsAvalable"];
    //        if (productsAvalable == null || IsUpdated())
    //        {
    //            productsAvalable = (List<ProductAvailableDTO>)db.GetProductsAvailable();
    //            System.Runtime.Caching.MemoryCache.Default["productsAvalable"] = productsAvalable;
    //        }

    //        return (List<ProductAvailableDTO>)productsAvalable;
    //    }

    //    public static List<ProductDirect> GetAllProductsDirect()
    //    {
    //        FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
    //        var prodsDTO = System.Runtime.Caching.MemoryCache.Default["AllProductsDirect"];
    //        if (prodsDTO == null || IsUpdated())
    //        {
    //            prodsDTO = (List<ProductDirect>)db.LoadItemsProductDirect();
    //            System.Runtime.Caching.MemoryCache.Default["AllProductsDirect"] = prodsDTO;
    //        }

    //        return (List<ProductDirect>)prodsDTO;
    //    }

    //    public static List<CategoryDTO> GetCategories()
    //    {
    //        FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();

    //        var categories = new List<CategoryDTO>();

    //   //     if (categories == null || IsUpdated())
    //    //    {
    //            categories = db.GetHierarchyCategoriesDirectVer2();

    //            var categoriesWithOutgnores = new List<CategoryDTO>();

    //            if (SSettings.IgnoreCategories != null)
    //            {
    //                foreach (var category in categories)
    //                {
    //                    int k = 0;
    //                    foreach (var sIgnore in SSettings.IgnoreCategories)
    //                    {
    //                        if (category.CategoryName != sIgnore)
    //                        {
    //                            k++;
    //                        }
    //                    }

    //                    if (k == SSettings.IgnoreCategories.Count)
    //                    {
    //                        categoriesWithOutgnores.Add(category);
    //                    }
    //                }
    //            }

    //            categories = categoriesWithOutgnores;
    //        //    System.Runtime.Caching.MemoryCache.Default["categories"] = categories;
    //    /*    }
    //        else
    //        {
    //            categories = (List<CategoryDTO>)System.Runtime.Caching.MemoryCache.Default["categories"];
    //        }*/

    //        return categories;
    //    }
    //}
}