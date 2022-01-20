using System;
using System.Collections.Generic;

namespace FurnitureDatabase.Model
{
   
    public class CategoryDTO : BaseDTO
    {
       public string CategoryName { get; set; }
       public List<CategoryDTO> Childs { get; set; }

    }
}
