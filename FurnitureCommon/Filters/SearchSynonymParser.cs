using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace FurnitureCommon.Filters
{
    /// <summary>
    /// The merchant's search synonyms (the "Search synonyms" field of the app settings): one group per line, words separated by commas,
    /// for example <c>couch, sofa, loveseat</c>. Words are trimmed, spaces inside a word are collapsed, everything is lower-cased, repeated
    /// words are dropped, and lines with fewer than two words (empty lines too) are ignored. The groups go to the storefront in the page
    /// config (<c>window.OrangeFiltersConfig.synonyms</c>), so the limits keep the config tag small.
    /// </summary>
    public static class SearchSynonymParser
    {
        public const int MaxGroups = 200;
        public const int MaxWordLength = 50;
        public const int MaxTextLength = 10000;

        private static readonly Regex Spaces = new Regex(@"\s+", RegexOptions.Compiled);

        /// <summary>The groups of the text, without the limits (an empty list for an empty text).</summary>
        public static List<List<string>> Parse(string text)
        {
            var groups = new List<List<string>>();
            if (string.IsNullOrWhiteSpace(text)) return groups;

            foreach (var line in text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None))
            {
                var words = line.Split(',')
                    .Select(w => Spaces.Replace(w, " ").Trim().ToLowerInvariant())
                    .Where(w => w.Length > 0)
                    .Distinct(StringComparer.Ordinal)
                    .ToList();
                if (words.Count >= 2) groups.Add(words);
            }

            return groups;
        }

        /// <summary>
        /// The groups of the text when it is within the limits; otherwise <paramref name="error"/> says, for the merchant, what is wrong
        /// and <paramref name="groups"/> is null.
        /// </summary>
        public static bool TryParse(string text, out List<List<string>> groups, out string error)
        {
            groups = null;
            error = null;
            var length = text == null ? 0 : text.Length;
            if (length > MaxTextLength)
            {
                error = string.Format(CultureInfo.InvariantCulture, "Search synonyms: at most {0:N0} characters in total, now {1:N0}.", MaxTextLength, length);
                return false;
            }

            var parsed = Parse(text);
            if (parsed.Count > MaxGroups)
            {
                error = string.Format("Search synonyms: at most {0} groups (one group per line), now {1}.", MaxGroups, parsed.Count);
                return false;
            }

            var tooLong = parsed.SelectMany(g => g).FirstOrDefault(w => w.Length > MaxWordLength);
            if (tooLong != null)
            {
                error = string.Format("Search synonyms: a word or phrase may have at most {0} characters: \"{1}...\".", MaxWordLength, tooLong.Substring(0, 30));
                return false;
            }

            groups = parsed;
            return true;
        }
    }
}
