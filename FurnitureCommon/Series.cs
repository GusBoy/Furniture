using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{

    public class SeriesList
    {
        public Link[] links { get; set; }
        public Metadata metadata { get; set; }
        public SeriesEntity[] entities { get; set; }
    }




    public class SeriesEntity
    {
        public string[] color { get; set; }
        public string division { get; set; }
        public string features { get; set; }
        public string id { get; set; }
        public string lifestyle { get; set; }
        public string mainImage { get; set; }
        public string name { get; set; }
        public string seriesIntroDate { get; set; }
        public string showroom { get; set; }
        public string status { get; set; }
        public Resources resources { get; set; }
        public object[] wholesaleLook1 { get; set; }
        public object[] wholesaleLook2 { get; set; }
        public string seriesGroupingDescription { get; set; }
        public string seriesGroupingDescriptionKey { get; set; }
        public string[] lastModifiedFields { get; set; }
        public DateTime lastModifiedDateTime { get; set; }
        public Link[] links { get; set; }
    }

    public class Resources
    {
        public ResProduct[] images { get; set; }
    }


    public class ResProduct
    {
        public string href { get; set; }
        public Hotspot[] hotspots { get; set; }
    }

    public class Hotspot
    {
        public string sku { get; set; }
        public Link link { get; set; }
        public float xCoordinate { get; set; }
        public float yCoordinate { get; set; }
    }

  



}
