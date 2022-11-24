using FurnitureDatabase.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace FurnitureDatabase.Model
{
    public class InventoryModel
    {
        public string Sku { get; set; }
        public string ComlexSku { get; set; }
        public string Color { get; set; }
        public string Data { get; set; }
        public string Name { get; set; }
        public string Image { get; set; }

        public DateTime? LastUpdate { get; set; }

        public string FullData { get; set; }
        public DateTime? LastUpdateFull { get; set; }

        public string SeriesId { get; set; }
        public string Category { get; set; }
        public int? Avalable { get; set; }
        public float? Price { get; set; }
        public string Dimensions { get; set; }
        public float Width { get; set; }
        public float Height { get; set; }
        public float Depth { get; set; }
        public string Changed { get; set; }
        public int? FirtsAvalable { get; set; }
        public bool Subscribe { get; set; }
        public string FirtsAvalableDateTime { get; set; }
        

        public string FirtsAvalableDate 
        {
            get 
            { 
                if(FirtsAvalableDateTime != "")
                {
                    var date = Convert.ToDateTime(FirtsAvalableDateTime).Date;

                    return date.Month + "/" + date.Day + "/" + date.Year;
                }

                return "";
            }
        }

        public bool IsOutOfStock { get; set; }

    }
}