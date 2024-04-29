using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace FilterAppWeb.Models
{

    public class Filter
    {
        string Name { get; set; }
        string IsChecked { get; set; }
    }

    public class Range
    {
        string Name { get; set; }
        string IsChecked { get; set; }
    }

    public class UserItem
    {
        string ID = "";
        List<Filter> Filters = new List<Filter>();
        List<Range> Ranges = new List<Range>();
    }
}