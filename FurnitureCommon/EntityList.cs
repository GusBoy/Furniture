using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{

    public class EntityListStrings
    {
        public Link[] links { get; set; }
        public Metadata metadata { get; set; }
        public string[] entities { get; set; }
    }

    


    public class ProductString
    {
        public string s;
    }

    public class EntityListStrings1
    {
        public Link[] links { get; set; }
        public Metadata metadata { get; set; }

        public ProductString[] entities { get; set; }

        public string JsonData { get; set; }
    }

    public class EntityList
    {
        public Link[] links { get; set; }
        public Metadata metadata { get; set; }
        public ProductAPI[] entities { get; set; }

        public string JsonData { get; set; }
    }


    public class Metadata
    {
        public int totalRecords { get; set; }
        public int currentPageRecords { get; set; }
    }

    public class Link
    {
        public string rel { get; set; }
        public string href { get; set; }
    }

    public class Additionaldimension
    {
        public string description { get; set; }
        public float alternateDimensionMm { get; set; }
        public float alternateDimensionInches { get; set; }
        public float widthMm { get; set; }
        public float widthInches { get; set; }
        public float heightMm { get; set; }
        public float heightInches { get; set; }
        public float depthMm { get; set; }
        public float depthInches { get; set; }
    }

    public class Cover
    {
        public string itemNumber { get; set; }
        public string cleaningCode { get; set; }
        public string cleaningCodeDescription { get; set; }
        public Content[] contents { get; set; }
        public string location { get; set; }
        public string name { get; set; }
        public string percentageMakeup { get; set; }
    }

    public class Content
    {
        public string contentTypeDescription { get; set; }
        public string percentage { get; set; }
    }

    public class Link1
    {
        public string rel { get; set; }
        public string href { get; set; }
    }

    public class Imageset
    {
        public string href { get; set; }
    }
}
