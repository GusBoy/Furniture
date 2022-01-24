 
    using FurnitureDatabase.Model;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Web;

    namespace Furniture5.Models
    {
        public class CategoryWithChildrenViewModel
        {
            public List<CategoryWithChildren> Categories;

            public void FillData(List<CategoryDTO> categories)
            {
                Categories = new List<CategoryWithChildren>();
                var firstLevelCatageories = categories.Where(x => x.ParentId == null);
                foreach (var cat in firstLevelCatageories)
                {
                    var catWithChilds = new CategoryWithChildren()
                    {
                        category = cat,
                        Childs = new List<CategoryWithChildren>()
                    };
                    Categories.Add(catWithChilds);
                    var secondLevelCatageories = categories.Where(x => x.ParentId == cat.CategoryId);
                    foreach (var cat2 in secondLevelCatageories)
                    {
                        var catWithChilds2 = new CategoryWithChildren()
                        {
                            category = cat2,
                            Childs = new List<CategoryWithChildren>()
                        };
                        catWithChilds.Childs.Add(catWithChilds2);

                        var thirdLevelCatageories = categories.Where(x => x.ParentId == cat2.CategoryId);
                        foreach (var cat3 in thirdLevelCatageories)
                        {
                            catWithChilds2.Childs.Add(new CategoryWithChildren()
                            {
                                category = cat3,
                                Childs = new List<CategoryWithChildren>()
                            });
                        }
                    }
                }
            }

        }

        public class CategoryWithChildren
        {
            public CategoryDTO category;
            public List<CategoryWithChildren> Childs;
        }
 
}