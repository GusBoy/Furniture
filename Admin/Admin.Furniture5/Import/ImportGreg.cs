using Admin.Hosting.Legacy;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
namespace Furniture5.Import
{
    public static class ImportGreg
    {
        public static async Task LoadAsync()
        {
            try
            {
                var export = CSVLibraryAK.CSVLibraryAK.Import(LegacyPaths.Combine("Import", "GregProducts.csv"), true);

                foreach (DataRow dr in export.Rows) // search whole table
                {
                    try
                    {
                        var productName = dr["Product Name"] + "";
                        var sku = dr["Product Code/SKU"] + "";
                        var category = dr["Category"] + "";

                        var database = new FurnitureDatabase.FDatabase();
                        await database.GregProductInsertAsync(productName, sku, category);
                    }
                    catch (Exception ex)
                    {
                        Utils.AddLog("GregImport", ex.ToString(), NLog.LogLevel.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                Utils.AddLog("GregImportStart", ex.ToString(), NLog.LogLevel.Error);
            }
        }
    }
}