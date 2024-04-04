using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace FurnitureService.BitcommerceThreme
{
    public class ThremeManager
    {
        public ThremeManager()
        {

        }

        public string GetThremeComponent(string card, string path, ThremeComponent mainThremeComponent)
        {
            var pattern = @"\{\{>\s*([^{}]+)\s*}}";
            var patternR = "[-_а-яА-Яa-zA-Z0-9]+=[(\" -_.а-яА-Яa-zA-Z0-9]+";

            List<ThremeComponent> thremesComponent = new List<ThremeComponent>();

            MatchCollection matches = Regex.Matches(card, pattern);

            string allHtml = card;
            foreach (Match match in matches)
            {
                var thremeComponent = new ThremeComponent();
                thremeComponent.HandlebarsHTMLThanderbars = match.Value;
                thremeComponent.HandlebarsHTMLUrl = match.Value.Replace("{{>", "").Replace("}}", "").Trim();
                thremeComponent.HandlebarsHTMLUrl = string.Join(" ", Regex.Split(thremeComponent.HandlebarsHTMLUrl, @"(?:\r\n|\n|\r)"));
                //thremeComponent.Parametrs.Add(match.Value);

                MatchCollection matchesR = Regex.Matches(match.Value, patternR);
                foreach (Match matchR in matchesR)
                {
                    thremeComponent.Parametrs.Add(matchR.Value);
                    thremeComponent.HandlebarsHTMLUrl = thremeComponent.HandlebarsHTMLUrl.Replace(matchR.Value, "");
                }

                string componentPath = path + "\\" + thremeComponent.HandlebarsHTMLUrl.Trim().Replace("/", "\\") + ".html";
                using (StreamReader r = new StreamReader(componentPath))
                {
                    thremeComponent.HandlebarsHTML = r.ReadToEnd();
                }


                foreach (var paramet in thremeComponent.Parametrs)
                {
                    string[] words = paramet.Split('=');

                    thremeComponent.HandlebarsHTML = thremeComponent.HandlebarsHTML.Replace(words[0], words[1]);
                }

                mainThremeComponent.ThremesComponent.Add(thremeComponent);

                allHtml = allHtml.Replace(thremeComponent.HandlebarsHTMLThanderbars, thremeComponent.HandlebarsHTML);

                MatchCollection matchesRR = Regex.Matches(allHtml, pattern);

                if (matchesRR.Count > 0)
                {
                    allHtml = GetThremeComponent(allHtml, path, thremeComponent);
                }
            }

         //   string allHtml = card;
         /*   foreach (var thremeComponent in thremesComponent)
            {
                allHtml = allHtml.Replace(thremeComponent.HandlebarsHTMLThanderbars, thremeComponent.HandlebarsHTML);
                mainThremeComponent.ThremesComponent = thremesComponent;
            }

            MatchCollection matchesRR = Regex.Matches(allHtml, pattern);

            if (matchesRR.Count > 0)
            {
                allHtml = GetThremeComponent(allHtml, path);
            }
         */
            return allHtml;
        }


        public List<ThremeComponent> GetThremeComponent(ThremeComponent thremeComponent, string path, int level = 0)
        {
            var pattern = @"\{\{>\s*([^{}]+)\s*}}";
            var patternR = "[-_а-яА-Яa-zA-Z0-9]+=[(\" -_.а-яА-Яa-zA-Z0-9]+";
            level++;

            var thremesComponent = new List<ThremeComponent>();
            var matches = Regex.Matches(thremeComponent.HandlebarsHTMLThanderbars, pattern);

            foreach (Match match in matches)
            {
                var thremeComponentLocal = new ThremeComponent();
                thremeComponentLocal.HandlebarsHTMLThanderbars = match.Value;
                thremeComponentLocal.HandlebarsHTMLUrl = match.Value.Replace("{{>", "").Replace("}}", "").Trim();
                thremeComponentLocal.HandlebarsHTMLUrl = string.Join(" ", Regex.Split(thremeComponentLocal.HandlebarsHTMLUrl, @"(?:\r\n|\n|\r)"));
                thremeComponentLocal.Level = level;
                //thremeComponent.Parametrs.Add(match.Value);

                var matchesR = Regex.Matches(match.Value, patternR);
                foreach (Match matchR in matchesR)
                {
                    thremeComponentLocal.Parametrs.Add(matchR.Value);
                    thremeComponentLocal.HandlebarsHTMLUrl = thremeComponentLocal.HandlebarsHTMLUrl.Replace(matchR.Value, "");
                }

                string componentPath = path + "\\" + thremeComponentLocal.HandlebarsHTMLUrl.Trim().Replace("/", "\\") + ".html";
                using (StreamReader r = new StreamReader(componentPath))
                {
                    thremeComponentLocal.HandlebarsHTML = r.ReadToEnd();
                }

                foreach (var paramet in thremeComponentLocal.Parametrs)
                {
                    string[] words = paramet.Split('=');

                    thremeComponentLocal.HandlebarsHTML = thremeComponentLocal.HandlebarsHTML.Replace(words[0], words[1]);
                }

                thremesComponent.Add(thremeComponentLocal);
            }

            foreach (var thremeComponentlocal in thremesComponent)
            {
                thremeComponent.HandlebarsHTMLThanderbars = thremeComponentlocal.HandlebarsHTMLThanderbars.Replace(thremeComponentlocal.HandlebarsHTMLThanderbars, thremeComponentlocal.HandlebarsHTML);

                var matchesRR = Regex.Matches(thremeComponent.HandlebarsHTMLThanderbars, pattern);

                if (matchesRR.Count > 0)
                {
                    //  thremeComponentlocal.ThremesComponent = GetThremeComponent(thremeComponentlocal, path, level);
                }
            }

            return thremesComponent;
        }

    }
}
