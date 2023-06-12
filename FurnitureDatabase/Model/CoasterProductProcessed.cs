using FurnitureCommon;
using System.Collections.Generic;

namespace FurnitureDatabase.Model
{
    public class CoasterProductProcessed
    {
        public CoasterProductImportedDTO Product { get; set; }
        public CoasterProductAPI ProductFromAPI { get; set; }        

        public string MainImageURL { get; set; }
        public List<string> ImageURLs { get; set; }
        public List<AdditionalFieldList> AdditionalFieldList { get; set; }
        public string Description { get; set; }
        public string Sku { get; set; }

        public BoxSize boxSize { get; set; }
    }
}
