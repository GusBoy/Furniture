using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace FilterAppWeb.Models
{
    public class CheckBoxModel
    {
        public int Id { get; set; }
        public string Text { get; set; }
        public bool IsChecked { get; set; }
    }
}