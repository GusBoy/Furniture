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
                state = cn.ExecuteQuery<StateDTO>("Select top 1 [PageLoadProduct],[PageFilledProduct] from [State]").FirstOrDefault();

            }
            return state;
        }

        #region Direct

        public async Task<int> ProductInsert(string sku,string datajson)
        {
            string sql = "Insert into ProductImported (Sku, Data, LastUpdate) " +
                         "values (@Sku, @Data, GETDATE())";
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync(sql, new { Sku = sku, Data = datajson });
            }
           
            return res;
        }
        public  async Task<int> ProductUpdateOrInsert(string sku, string datajson,int page)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET Data =@Data, LastUpdate =GETDATE() where Sku=@Sku; UPDATE [STATE] SET PageLoadProduct=@PageLoadProduct;", new { Sku = sku, Data = datajson, PageLoadProduct = page });

                if (res <= 1)
                {
                    res = await cn.ExecuteNonQueryAsync("Insert into ProductImported (Sku, Data, LastUpdate) " +
                              "values (@Sku, @Data, GETDATE())", new { Sku = sku, Data = datajson });
                }
            }

            return res;
        }
        public  async Task<int> StateLoadPageUpdate(int page)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE [STATE] SET PageLoadProduct=@PageLoadProduct;", new { PageLoadProduct = page });
            }

            return res;
        }
        public  async Task<int> StateFilledPageUpdate(int page)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE [STATE] SET PageFilledProduct=@PageFilledProduct;", new { PageFilledProduct = page });
            }

            return res;
        }
        public  async Task<int> ProductUpdateFull(string sku, string dataFulljson, string seriesId,int page)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET FullData =@Data, seriesId=@SeriesId LastUpdateFull=GETDATE() where Sku=@Sku;UPDATE [STATE] SET PageFilledProduct=@PageFilledProduct;", new { Sku = sku, Data = dataFulljson, SeriesId=seriesId, PageFilledProduct=page });
            }

            return res;
        }
      
        public  ProductImportedDTO GetProductBySkuDirect(string  sku)
        {
            ProductImportedDTO product = null;

            using (var cn = new SqlConnection(ashleysql))
            {
                
               var res = cn.ExecuteQuery<ProductImportedDTO>("Select top 1 [Data],[LastUpdate],FullData],[LastUpdateFull],[SeriesId] from ProductImported where sku=@Sku", new { Sku=sku });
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
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImportedAPI SET Data =@Data, LastUpdate =GETDATE() where Sku=@Sku; UPDATE [STATE] SET PageLoadProduct=@PageLoadProduct;", new { Sku = sku, Data = datajson, PageLoadProduct = page });

                if (res <= 1)
                {
                    res = await cn.ExecuteNonQueryAsync("Insert into ProductImportedAPI (Sku, Data, LastUpdate) " +
                              "values (@Sku, @Data, GETDATE())", new { Sku = sku, Data = datajson });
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
