using FurnitureDatabase.Model;
using Microsoft.Data.SqlClient;
using Newtonsoft.Json;
using RepoDb;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using FurnitureCommon;

namespace FurnitureDatabase
{
    public class FDatabase
    {
        public string ashleysql = ConfigurationManager.AppSettings.Get("AshleySql");

        public FDatabase()
        {
             RepoDb.SqlServerBootstrap.Initialize();
        }


        private List<FurnitureCommon.ProductDirect> LoadItemsProductDirect()
        {
                List<FurnitureCommon.ProductDirect> prodDetailList = new List<FurnitureCommon.ProductDirect>();

                var prodsDTO = GetProductFullDataAllDirect();
                int cnt = 0;
                foreach (var prod in prodsDTO)
                {
                    if (prod.FullData != null)
                    {
                        var prodFull = JsonConvert.DeserializeObject<FurnitureCommon.ProductDirect>(prod.FullData);

                        if (prodFull.statusCode == "N" || prodFull.statusCode == "C")
                        {
                            prodFull.Cnt = cnt;
                            prodDetailList.Add(prodFull);
                            cnt++;
                        }
                    }
                }
            
            return prodDetailList;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="variant">by3outstock - only with current status;by3- group by series 3 symbols; Else return All </param>
        /// <param name="ent"></param>
        /// <param name="prev"></param>
        /// <returns></returns>
        private bool? ConditionCheck(string variant, FurnitureCommon.ProductDirect ent, FurnitureCommon.ProductDirect prev)
        {
            bool conditionCheck = false;
            if (variant == "by3outstock")  //sdelati parameter bez Outstock
            {
                if (ent.productAvailabilityInfo != null)
                {
                    var Avai = ent.productAvailabilityInfo.FirstOrDefault();
                    if (Avai.isOutOfStock == true)
                    {
                        return null;
                    }
                    if (Avai.unavailable == true)
                    {
                        return null;
                    }
                }

                if (ent.statusCode != "C")
                {
                    return null;
                }

                if (prev == null) return true;

                var shortPrevSeriaId = prev.seriesID.ToLower().Substring(0, 3);
                var shorSeriaId = ent.seriesID.ToLower().Substring(0, 3);
                conditionCheck = shortPrevSeriaId == shorSeriaId; //&& prev.itemClass == ent.itemClass;
            }
            else
                if (variant == "by3")  //sdelati parameter bez Outstock
            {
                if (prev == null) return true;

                var shortPrevSeriaId = prev.seriesID.ToLower().Substring(0, 3);
                var shorSeriaId = ent.seriesID.ToLower().Substring(0, 3);

                conditionCheck = shortPrevSeriaId == shorSeriaId; //&& prev.itemClass == ent.itemClass;
            }
            else
            {
                if (prev == null) return true;

                conditionCheck = true;// prev.seriesID.ToLower() == ent.seriesID.ToLower() && prev.itemClass == ent.itemClass;
            }

            return conditionCheck;
        }

        public List<MainProductDirect> GetGroupedProductsDirect(string variant)
        {
            List<ProductDirect> listSaved = LoadItemsProductDirect();

            foreach (var m in listSaved)
            {
                if (String.IsNullOrEmpty(m.image))
                {
                    if (m.imageSet != null)
                    {
                        if (m.imageSet.Count() > 0)
                        {
                            m.image = m.imageSet.First();
                        }
                        else
                        {
                            m.image = "https://catalog.ashleydirect.com/assets/images/image-not-found.png";
                        }
                    }
                }
                else
                {
                    if (m.image.Contains("NOIMAGEAVAILABLE"))
                    {
                        m.image = "https://catalog.ashleydirect.com/assets/images/image-not-found.png";
                    }
                }
            }


            List<MainProductDirect> mains = new List<MainProductDirect>();
            FurnitureCommon.ProductDirect prev = null;
            foreach (var ent in listSaved)
            {

                bool? conditionCheck = ConditionCheck(variant, ent, prev);

                if (conditionCheck == null) continue;

                if (prev == null)
                {

                    var m = new MainProductDirect();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;

                    continue;
                }




                if (conditionCheck == true)
                {
                    var last = mains.Last();
                    if (last.Entities.FirstOrDefault(s => s.sku == ent.sku) == null)
                    {
                        last.Entities.Add(ent);
                    }

                }
                else
                {
                    var m = new MainProductDirect();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;
                }
            }
             
            return mains;
        }

        public string ConnectionCheckDatabase()
        {
            try
            {
               

                using (var cn = new Microsoft.Data.SqlClient.SqlConnection(ashleysql))
                {
                    cn.Open();
                    cn.Close();
                }
            }
            catch (Exception ex)
            {
                return "The Master database could not be opened.\r\n" + ex.Message;
            }

            return String.Empty;
        }
        public  StateDTO GetState()
        {
            StateDTO state = null;

            using (var cn = new SqlConnection(ashleysql))
            {
                state = cn.ExecuteQuery<StateDTO>("Select top 1 [PageLoadProductAPI],[PageLoadProductDirect] from [State]").FirstOrDefault();

            }
            return state;
        }

        public List<CategoryDTO> GetListCategoriesDirect()
        {
            List<CategoryDTO> categoryDTOs = new List<CategoryDTO>();

            using (var cn = new SqlConnection(ashleysql))
            {
                var categories = cn.ExecuteQuery<CategoryDTO>("Select Distinct [Category] As CategoryName from ProductImported order by 1");
                if (categories != null)
                {
                    categoryDTOs.AddRange(categories);
                }
            }
            return categoryDTOs;
        }

        private CategoryDTO  SearchCategory(List<CategoryDTO> catsDTOs,string name)
        {
            if(catsDTOs ==null)
            {
                return null;
            }

            foreach(var c in catsDTOs)
            {
                if(c.CategoryName==name)
                {
                    return c;
                }else
                {
                   var result =  SearchCategory(c.Childs, name);
                   if (result != null) return result;
                }
            }

            return null;
        }


        public List<CategoryDTO> GetHierarchyCategoriesDirect()
        {
            List<CategoryDTO> catsDTOs = GetListCategoriesDirect();

            List<CategoryDTO> cats = new List<CategoryDTO>();

            foreach(var cat in catsDTOs)
            {
                var catArray = cat.CategoryName.Split('-');

                foreach(var ca in catArray)
                {
                    CategoryDTO c = new CategoryDTO();
                    c.CategoryName = ca.Trim();

                    var result = SearchCategory(cats, c.CategoryName);
                    if(result == null)
                    {
                        cats.Add(c);
                    }
                    else
                    {
                        if (result.Childs == null) result.Childs = new List<CategoryDTO>();
                        
                        result.Childs.Add(c);
                    }
                }
            }
            return catsDTOs;
        }



        #region Direct

        //public async Task<int> ProductInsertDirect(string sku,string datajson)
        //{
        //    string sql = "Insert into ProductImported (Sku, Data, LastUpdate) " +
        //                 "values (@Sku, @Data, GETDATE())";
        //    int res = 0;
        //    using (var cn = new SqlConnection(ashleysql))
        //    {
        //        res = await cn.ExecuteNonQueryAsync(sql, new { Sku = sku, Data = datajson });
        //    }

        //    return res;
        //}
        public  async Task<int> ProductUpdateOrInsertDirect(ProductAvailableDTO product, string datajson,int page)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET Data =@Data, LastUpdate =GETDATE() where Sku=@Sku; UPDATE [STATE] SET PageLoadProductDirect=@PageLoadProductDirect;", new { Sku = product.Sku, Data = datajson, PageLoadProductDirect = page });

                if (res <= 1)
                {
                    res = await cn.ExecuteNonQueryAsync("Insert into ProductImported (Sku, Data, LastUpdate) " +
                              "values (@Sku, @Data, GETDATE()) ; UPDATE [STATE] SET PageLoadProductDirect=@PageLoadProductDirect;", new { Sku = product.Sku, Data = datajson, PageLoadProductDirect = page });
                }

                
                await cn.ExecuteNonQueryAsync("BEGIN \r\n" +
                    "IF NOT EXISTS(SELECT * FROM ProductAvailable WHERE Sku = @Sku AND Price = @Price AND Quantity = @Quantity AND IsOutOfStock=@IsOutOfStock AND Unavailable=@Unavailable AND Warehouse=@Warehouse ) " +
                    "BEGIN \r\n" +
                    "INSERT INTO ProductAvailable(Sku, Quantity, Price, LastUpdate,IsOutOfStock,Unavailable,Warehouse) " +
                    " VALUES(@Sku, @Quantity, @Price, GETDATE(),@IsOutOfStock,@Unavailable,@Warehouse)" +
                    " \r\nEND " +
                    "\r\nEND", 
                    new { Sku = product.Sku,Quantity= product.Quantity,Price=product.Price, IsOutOfStock=product.IsOutOfStock, Unavailable = product.Unavailable, Warehouse=product.Warehouse});

            }

            return res;
        }
        public  async Task<int> StateLoadPageAPIUpdate(int page)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE [STATE] SET PageLoadProductAPI=@PageLoadProductAPI;", new { PageLoadProductAPI = page });
            }

            return res;
        }
        public  async Task<int> StateLoadPageDirectUpdate(int page)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE [STATE] SET PageLoadProductDirect=@PageLoadProductDirect;", new { PageLoadProductDirect = page });
            }

            return res;
        }
        public  async Task<int> ProductUpdateFullDirect(ProductAvailableDTO product, string dataFulljson,string category,string status, string seriesId)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET FullData =@Data, seriesId=@SeriesId, LastUpdateFull=GETDATE(), Category=@Category, Status=@Status where Sku=@Sku;", new { Sku = product.Sku, Data = dataFulljson, SeriesId=seriesId, Category=category,Status=status });

                await cn.ExecuteNonQueryAsync("BEGIN \r\n" +
                "IF NOT EXISTS(SELECT * FROM ProductAvailable WHERE Sku = @Sku AND Price = @Price AND Quantity = @Quantity AND IsOutOfStock=@IsOutOfStock AND Unavailable=@Unavailable AND Warehouse=@Warehouse ) " +
                "BEGIN \r\n" +
                "INSERT INTO ProductAvailable(Sku, Quantity, Price, LastUpdate,IsOutOfStock,Unavailable,Warehouse) " +
                " VALUES(@Sku, @Quantity, @Price, GETDATE(),@IsOutOfStock,@Unavailable,@Warehouse)" +
                " \r\nEND " +
                "\r\nEND",
                new { Sku = product.Sku, Quantity = product.Quantity, Price = product.Price, IsOutOfStock = product.IsOutOfStock, Unavailable = product.Unavailable, Warehouse = product.Warehouse });

            }



            return res;
        }
      
        public  ProductImportedDTO GetProductBySkuDirect(string  sku)
        {
            ProductImportedDTO product = null;

            using (var cn = new SqlConnection(ashleysql))
            {
                
               var res = cn.ExecuteQuery<ProductImportedDTO>("Select top 1 sku,[Data],[LastUpdate],FullData],[LastUpdateFull],[SeriesId] from ProductImported where sku=@Sku", new { Sku=sku });
                if(res!=null)
                {
                    product = res.FirstOrDefault();
                }
            }
            return product;
        }

        public IEnumerable<string> GetProductAllSkusDirect(bool selectAllnull = false)
        {

            using (var cn = new SqlConnection(ashleysql))
            {
                if (selectAllnull)
                {
                    var res = cn.ExecuteQuery<string>("Select sku from ProductImported where [LastUpdateFull] is null;");
                    return res;
                }
                else
                {
                    var res = cn.ExecuteQuery<string>("Select sku from ProductImported;");
                    return res;
                }
            }


        }

        public IEnumerable<ProductImportedDTO> GetProductDataAllDirect()
        {
            using (var cn = new SqlConnection(ashleysql))
            {

                var res = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                    "[Sku],[Data],[LastUpdate], " +
                    " [SeriesId],[Category] from ProductImported order by SeriesId");
                return res;
            }
        }

        public IEnumerable<ProductImportedDTO> GetProductFullDataAllDirect()
        {
            using (var cn = new SqlConnection(ashleysql))
            {

                var res = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                    "[Sku],[FullData],[LastUpdateFull], " +
                    " [SeriesId],[Category] from ProductImported order by SeriesId");
                return res;
            }
        }


        #endregion

        #region API

        public async Task<int> ProductFullUpdateApi(string sku, string datajson, string category, string seriesId)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImportedAPI SET [FullData] =@FullData, LastUpdateFull =GETDATE() , Category=@Category, SeriesId=@SeriesId where Sku=@Sku; ", new { Sku = sku, FullData = datajson, Category = category, SeriesId = seriesId });
            }

            return res;
        }

        public async Task<int> ProductUpdateOrInsertApi(string sku, string datajson, int page)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImportedAPI SET Data =@Data, LastUpdate =GETDATE() where Sku=@Sku; UPDATE [STATE] SET PageLoadProductAPI=@PageLoadProductAPI;", new { Sku = sku, Data = datajson, PageLoadProductAPI = page });

                if (res <= 1)
                {
                    res = await cn.ExecuteNonQueryAsync("Insert into ProductImportedAPI (Sku, Data, LastUpdate) " +
                              "values (@Sku, @Data, GETDATE()); UPDATE [STATE] SET PageLoadProductAPI=@PageLoadProductAPI;", new { Sku = sku, Data = datajson, PageLoadProductAPI = page });
                }
            }

            return res;
        }

        public  IEnumerable<string> GetProductAllSkus(bool selectAllnull=false)
        {

            using (var cn = new SqlConnection(ashleysql))
            {
                if (selectAllnull)
                {
                    var res = cn.ExecuteQuery<string>("Select sku from ProductImportedApi where [LastUpdateFull] is null;");
                    return res;
                }
                else
                {
                    var res = cn.ExecuteQuery<string>("Select sku from ProductImportedApi ");
                    return res;
                }
            }

            
        }

        public IEnumerable<ProductImportedDTO> GetProductAllApi()
        {

            using (var cn = new SqlConnection(ashleysql))
            {
               
                    var res = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                        "[Sku],[Data],[LastUpdate],[FullData]," +
                        "[LastUpdateFull],[SeriesId],[Category] from ProductImportedApi "  );
                return res;

            }


        }

        #endregion
    }
}
