using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureDatabase.Model
{
    public class MapCategoryDTO
    {
        public string Customer { get; set; }

        public int MapCategoryId { get; set; }

        public string AshleyCategory { get; set; }

        public string GregCategory { get; set; }
        public string SubCategoryRules { get; set; }

        public bool? CheckForSize { get; set; }


    }
}
