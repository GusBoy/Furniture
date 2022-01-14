using FurnitureService.Database.Model;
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

namespace FurnitureService
{
        public class DatabaseService
    {
        public static string ashleysql = ConfigurationManager.AppSettings.Get("AshleySql");

        public static string ConnectionCheckDatabase()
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

        public static async Task<int> ProductInsert(string sku,string datajson)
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
         

        public static async Task<int> ProductUpdateOrInsert(string sku, string datajson,int page)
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
        public static async Task<int> StateLoadPageUpdate(int page)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE [STATE] SET PageLoadProduct=@PageLoadProduct;", new { PageLoadProduct = page });
            }

            return res;
        }
        public static async Task<int> StateFilledPageUpdate(int page)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE [STATE] SET PageFilledProduct=@PageFilledProduct;", new { PageFilledProduct = page });
            }

            return res;
        }

        public static async Task<int> ProductUpdateFull(string sku, string dataFulljson, string seriesId,int page)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET FullData =@Data, seriesId=@SeriesId LastUpdateFull=GETDATE() where Sku=@Sku;UPDATE [STATE] SET PageFilledProduct=@PageFilledProduct;", new { Sku = sku, Data = dataFulljson, SeriesId=seriesId, PageFilledProduct=page });
            }

            return res;
        }


        public static StateDTO GetState()
        {
            StateDTO state = null;

            using (var cn = new SqlConnection(ashleysql))
            {
                state = cn.ExecuteQuery<StateDTO>("Select top 1 [PageLoadProduct],[PageFilledProduct] from [State]").FirstOrDefault();

            }
            return state;
        }

        public static ProductImportedDTO GetProductBySku(string  sku)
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




      








    }
}
