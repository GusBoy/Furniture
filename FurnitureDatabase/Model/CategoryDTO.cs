using System;
using System.Collections.Generic;

namespace FurnitureDatabase.Model
{
   
    public class CategoryDTO : BaseDTO
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }

        public string CategoryAshley { get; set; }

        public string CategoryLeveledName { get; set; }
        public int? ParentId { get; set; }


        /// <summary>
        /// temp member
        /// </summary>
        public List<CategoryDTO> Childs { get; set; }
    }
}
