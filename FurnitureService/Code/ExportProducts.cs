using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BigCommerceAPI;
using BigCommerceAPI.Data;

namespace FurnitureService
{
    public class ExportProducts
    {

        
        private string CleanString (string inp)
        {
            return inp.Replace(" ", "").Replace("(", "").Replace(")", "").Replace(",", "").Replace("&","");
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
                    if (c0.name == laTrim)
                    {
                        FindCat = new Category() { id = c0.id, parent_id = c0.parent_id, name = c0.name };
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

        public List<Category> SyncCategoryBigCommerce()
        {
            try
            {
                Program.LogIt(Program.LogType.Info, "SyncCategoryBigCommerce Start");

                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                var hierCats =  db.GetHierarchyCategoriesDirectVer2();


                var categories = new List<FurnitureDatabase.Model.CategoryDTO>();
                foreach (var hc in hierCats)
                {
                    categories.Add(new FurnitureDatabase.Model.CategoryDTO() { CategoryName = hc.CategoryName, CategoryLeveledName = hc.CategoryLeveledName, ParentId = hc.ParentId, CategoryId = hc.CategoryId });

                    categories = db.GetHierarchyCategoriesDirectVer2Plan(categories,hc);
                }

                var bcapi = new BcApi(SSettings.BigCommmerceClientId, SSettings.BigCommmerceStoreId, SSettings.BigCommmerceAccessToken);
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
                            layout_file = "category_with_facets.html",
                            meta_keywords = new string[] { cat.CategoryName },
                            name = cat.CategoryName,
                            custom_url = new Custom_Url() { url = "/" + CleanString(cat.CategoryLeveledName) + "/", is_customized = false }
                        };
                        
                        catNew.parent_id = ParentId==null?(0):(ParentId);

                        try
                        {
                            CategoryReturn catReturn = bcapi.CategoryCreate(catNew);
                            bigCategories.Add(catReturn.data);
                          
                            Program.LogIt(Program.LogType.Info, "Category added ("+ cat.CategoryLeveledName+")");

                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, "SyncCategoryBigCommerce " + ex.ToString());
                        }
                    }else
                    {
                        Program.LogIt(Program.LogType.Error, "Category skip " + cat.CategoryLeveledName);
                    }
                }

                Program.LogIt(Program.LogType.Error, "SyncCategoryBigCommerce Finished");

                return bigCategories;
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "SyncCategoryBigCommerce " + ex.ToString());
            }

            return null;
        }




        public async Task ExportToBigCommerce()
        {

           var bigCats =  SyncCategoryBigCommerce();
            if( bigCats==null)
            {
                Program.LogIt(Program.LogType.Error, "ExportToBigCommerce Can't find categories");
                return;
            }

           var mains = new FurnitureDatabase.FDatabase().GetGroupedProductsDirect("by3outstock");


            foreach(var main in mains)
            {
                BigCommerceAPI.Data.Product prod = new BigCommerceAPI.Data.Product();

                //prod.name=main.Info


            }



        }

    }
}
