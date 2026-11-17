using System;
using System.Collections.Generic;
using System.Linq;
using FurnitureCommon.Filters;

namespace FurnitureService.Checks
{
    /// <summary>The merchant's search synonyms: the text of the settings field to groups, and the limits the form enforces.</summary>
    internal static class SynonymChecks
    {
        private static bool Same(List<List<string>> groups, params string[][] expected)
        {
            return groups != null && groups.Count == expected.Length && groups.Zip(expected, (g, e) => g.SequenceEqual(e)).All(x => x);
        }

        public static void Run(Action<string, bool> check)
        {
            const string sample = "Couch, sofa ,  LOVESEAT\r\n\r\nnightstand, bedside   table\nsingle\n , ,\rTV stand, tv stand, media console, tv  stand";
            var groups = SearchSynonymParser.Parse(sample);
            check("synonyms: the example parses to groups, trimmed, lower-cased, inner spaces collapsed, repeats dropped",
                Same(groups,
                    new[] { "couch", "sofa", "loveseat" },
                    new[] { "nightstand", "bedside table" },
                    new[] { "tv stand", "media console" }));
            check("synonyms: one-word and empty lines are ignored", groups.All(g => g.Count >= 2) && !groups.SelectMany(g => g).Contains("single"));

            List<List<string>> parsed;
            string error;
            check("synonyms: the example is within the limits", SearchSynonymParser.TryParse(sample, out parsed, out error) && error == null && parsed.Count == 3);
            check("synonyms: an empty or missing text is no groups, not an error",
                SearchSynonymParser.TryParse(null, out parsed, out error) && parsed.Count == 0
                && SearchSynonymParser.TryParse("   \r\n  ", out parsed, out error) && parsed.Count == 0
                && SearchSynonymParser.Parse(null).Count == 0);

            var lines200 = string.Join("\n", Enumerable.Range(1, 200).Select(i => "a" + i + ", b" + i));
            check("synonyms: 200 groups are accepted", SearchSynonymParser.TryParse(lines200, out parsed, out error) && parsed.Count == 200);
            var lines201 = lines200 + "\na201, b201";
            var refused = !SearchSynonymParser.TryParse(lines201, out parsed, out error);
            check("synonyms: 201 groups are refused, the message says 200 at most", refused && parsed == null && error.Contains("200") && error.Contains("201"));
            check("synonyms: one-word lines do not count as groups toward the limit", SearchSynonymParser.TryParse(lines200 + "\nalone\n\n", out parsed, out error));

            var word50 = new string('x', 50);
            check("synonyms: a 50-character word is accepted", SearchSynonymParser.TryParse("sofa, " + word50, out parsed, out error));
            refused = !SearchSynonymParser.TryParse("sofa, " + word50 + "y", out parsed, out error);
            check("synonyms: a 51-character word is refused with the limit in the message", refused && parsed == null && error.Contains("50"));

            var longText = "sofa, couch\n" + new string(' ', SearchSynonymParser.MaxTextLength);
            refused = !SearchSynonymParser.TryParse(longText, out parsed, out error);
            check("synonyms: more than 10 000 characters in total are refused", refused && error.Contains("10,000"));
            check("synonyms: exactly 10 000 characters are accepted",
                SearchSynonymParser.TryParse("sofa, couch" + new string(' ', SearchSynonymParser.MaxTextLength - 11), out parsed, out error));
        }
    }
}
