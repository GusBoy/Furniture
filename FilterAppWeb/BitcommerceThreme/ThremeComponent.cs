using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureService.BitcommerceThreme
{
    public class ThremeComponent
    {
        public string HandlebarsHTML;
        public string HandlebarsHTMLUrl;
        public string HandlebarsHTMLThanderbars;
        public List<string> Parametrs = new List<string>();
        public int Level = 0;
        public List<ThremeComponent> ThremesComponent = new List<ThremeComponent>();
    }
}
