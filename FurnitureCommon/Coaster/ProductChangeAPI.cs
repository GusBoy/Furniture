using System;
using System.Collections.Generic;

namespace FurnitureCommon
{
    public class Item
    {
        public string ItemNo { get; set; }
        public string ChangeAction { get; set; }
        public string ChangeDescription { get; set; }
        public DateTime DateChange { get; set; }
    }

    public class ProductChangeAPI
    {
        public string Message { get; set; }
        public List<Item> Items { get; set; }
    }    
}
