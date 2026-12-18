using System.Linq;
using FilterAppWeb.Helper;
using FurnitureFeed;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Filter
{
    /// <summary>
    /// What the service sends to the analytics after a store's run (task 5.7): the catalog the run counted, as catalog_reported (the
    /// body by <see cref="AdminEvents"/>, sent by <see cref="AdminTracker"/>). Null when there is nothing to send.
    /// </summary>
    public static class FeedCatalogReport
    {
        public static JObject Body(string storeId, RunReport report)
        {
            if (string.IsNullOrWhiteSpace(storeId) || report == null || report.Catalog == null) return null;
            return AdminEvents.CatalogReported(storeId, report.CatalogProducts,
                report.Catalog.Select(c => new CategoryCount { Id = c.Id, Name = c.Name, Products = c.Products }));
        }
    }
}
