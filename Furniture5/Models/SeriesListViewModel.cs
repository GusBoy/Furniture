using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Furniture5.Models
{
    public class SeriesListViewModel
    {
            public List<FurnitureCommon.SeriesEntity> EntityList { get; set; }
            public PageViewModel PageViewModel { get; set; }
    }
}