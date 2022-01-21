using System;
using System.Collections.Generic;

namespace FurnitureDatabase.Model
{
   
    public class CategoryDTO : BaseDTO
    {
        public int CategoryId { get; set; }
       public string CategoryName { get; set; }
       public int? ParentId { get; set; }

    }
}
