using FurnitureDatabase.Model;
using Microsoft.Data.SqlClient;
using RepoDb;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureDatabase
{
    public class FDatabase
    {
        public string ashleysql = ConfigurationManager.AppSettings.Get("AshleySql");

        public FDatabase()
        {
             RepoDb.SqlServerBootstrap.Initialize();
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
        public  async Task<int> ProductUpdateOrInsertDirect(ProductAvailable product, string datajson,int page)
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
        public  async Task<int> ProductUpdateFullDirect(ProductAvailable product, string dataFulljson,string category,string status, string seriesId)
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
