using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace FurnitureFeed
{
    public class SkippedCategory
    {
        public string Path { get; set; }
        public string Name { get; set; }
        public string Reason { get; set; }
    }

    public class FailedCategory
    {
        public string Path { get; set; }
        public string Error { get; set; }
        /// <summary>The previous build's file for this category stayed in the new build.</summary>
        public bool KeptPrevious { get; set; }
    }

    /// <summary>What one run did for one store; saved in the store's record (LastRunReport) as JSON.</summary>
    public class RunReport
    {
        public string StoreId { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime FinishedAt { get; set; }
        public double Seconds { get; set; }

        /// <summary>Every file was published and every category was collected.</summary>
        public bool Ok { get; set; }

        /// <summary>Why the run did not publish anything, or null.</summary>
        public string Error { get; set; }

        public string Build { get; set; }
        public int CategoryFiles { get; set; }
        public int Products { get; set; }
        public long AllProductsBytes { get; set; }
        public bool LegacyFiles { get; set; }

        public List<SkippedCategory> Skipped { get; set; } = new List<SkippedCategory>();
        public List<FailedCategory> Failed { get; set; } = new List<FailedCategory>();
        /// <summary>Visible products left out because they are on no sales channel (the shop's search would not return them).</summary>
        public int NotOnAnyChannel { get; set; }
        public int ProductsWithoutSkuCount { get; set; }
        /// <summary>The first few, named; the count above is complete.</summary>
        public List<ProductWithoutSku> ProductsWithoutSku { get; set; } = new List<ProductWithoutSku>();
        public List<string> Warnings { get; set; } = new List<string>();

        public const int MaxListed = 100;

        public string ToJson()
        {
            return JsonConvert.SerializeObject(this, Formatting.None);
        }

        public static RunReport FromJson(string json)
        {
            return string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<RunReport>(json);
        }
    }
}
