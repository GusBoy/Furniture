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

namespace ConsoleTest
{

    [Serializable]
    public class BaseDTO : INotifyPropertyChanged
    {
        [field: NonSerialized]
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void NotifyPropertyChanged([CallerMemberName] string propertyName = null)
        {

            PropertyChangedEventArgs e = new PropertyChangedEventArgs(propertyName);
            PropertyChanged?.Invoke(this, e);
        }
    }

    public class ProductImportedDTO : BaseDTO
    {
        public string Sku { get; set; }
        public string Data { get; set; }

        public DateTime? LastUpdate { get; set; }

        public string FullData { get; set; }

        public DateTime? LastUpdateFull { get; set; }

        public string SeriesId { get; set; }
    }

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

        public static async Task<int> ProductUpdateOrInsert(string sku, string datajson)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET Data =@Data, LastUpdate =GETDATE() where Sku=@Sku", new { Sku = sku, Data = datajson });

                if (res == 0)
                {
                    res = await cn.ExecuteNonQueryAsync("Insert into ProductImported (Sku, Data, LastUpdate) " +
                              "values (@Sku, @Data, GETDATE())", new { Sku = sku, Data = datajson });
                }
            }

            return res;
        }
        public static async Task<int> ProductUpdateFull(string sku, string dataFulljson, string seriesId)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET FullData =@Data, seriesId=@SeriesId LastUpdateFull=GETDATE() where Sku=@Sku", new { Sku = sku, Data = dataFulljson, SeriesId=seriesId });
            }

            return res;
        }

        //public static async Task<int> BankVerifiedUpdate(string barcode)
        //{
        //    int res = 0;
        //    using (var cn = new SqlConnection(Settings.MasterDBConnection))
        //    {
        //        res = await cn.ExecuteNonQueryAsync("Update CylinderMaster set BarcodeVerified =GetDate() where BarcodeNumber = @Barcode;", new { Barcode = barcode });
        //    }
        //    return res;
        //}


        public static ProductImportedDTO GetProductBySku(string  sku)
        {
            ProductImportedDTO product = null;

            using (var cn = new SqlConnection(ashleysql))
            {
                product = cn.ExecuteScalar<ProductImportedDTO>("Select top 1 [Data],[LastUpdate],FullData],[LastUpdateFull],[SeriesId] from ProductImported where sku=@Sku", new { Sku=sku });
                
            }
            return product;
        }


      








    }
}
