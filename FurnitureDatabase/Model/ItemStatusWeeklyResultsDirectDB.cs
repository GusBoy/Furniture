using RepoDb.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureDatabase.Model
{
    [Map("[ItemStatusWeeklyResultsDirect]")] 
    public class ItemStatusWeeklyResultsDirectDB
    {
        public DateTime? DateUpdated{ get; set; }
        public Guid ItemStatusWeeklyResultsDirectId { get; set; }
        public string Sku { get; set; }
        
        public DateTime? week1Date { get; set; }
        public int? week1Qty { get; set; }
        public DateTime? week2Date { get; set; }
        public int? week2Qty { get; set; }
        public DateTime? week3Date { get; set; }
        public int? week3Qty { get; set; }
        public DateTime? week4Date { get; set; }
        public int? week4Qty { get; set; }
        public DateTime? week5Date { get; set; }
        public int? week5Qty { get; set; }
        public DateTime? week6Date { get; set; }
        public int? week6Qty { get; set; }
        public DateTime? week7Date { get; set; }
        public int? week7Qty { get; set; }
        public float itemCubesFt { get; set; }
        public float itemCubesM { get; set; }
        public float itemFreight { get; set; }
        public float itemSellPrice { get; set; }
        public string status { get; set; }
        public string description { get; set; }

        public string Customer { get; set; }
        public string Warehouse { get; set; }
    }
}
