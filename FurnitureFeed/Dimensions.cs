using System;

namespace FurnitureFeed
{
    /// <summary>Port of GraphqlAdapter/src/dimensions.js (itself a port of FilterBuilder.setDimensions).</summary>
    public static class Dimensions
    {
        /// <summary>Custom field names the generator treats as the dimensions text, misspellings included.</summary>
        public static readonly string[] FieldNames = { "dimensions", "dimensons", "dimension", "dime", "dimmensions" };

        private static string Clean(string text, params string[] prefixes)
        {
            var s = text;
            foreach (var p in prefixes) s = s.Replace(p, "");
            return s.Replace(" ", "").Replace("\"", "").Trim();
        }

        /// <summary>
        /// Reads a text like 30"W x 20"D x 40"H and overrides Width/Height/Depth where the part parses to a positive number.
        /// Quirks kept on purpose: a part is classified by the first of w, h, d found at index > 0; a part with none of them
        /// triggers the positional fallback over the whole text, which fills only what is still empty.
        /// </summary>
        public static void Apply(FeedProduct view, string text)
        {
            var whole = (text ?? "").ToLowerInvariant();
            foreach (var part in whole.Split('x'))
            {
                if (part.IndexOf('w') > 0)
                {
                    var n = Numbers.ParseFloatLike(Clean(part, "w.", "w"));
                    if (n > 0) view.Width = (float)n.Value;
                }
                else if (part.IndexOf('h') > 0)
                {
                    var n = Numbers.ParseFloatLike(Clean(part, "h.", "h"));
                    if (n > 0) view.Height = (float)n.Value;
                }
                else if (part.IndexOf('d') > 0)
                {
                    var n = Numbers.ParseFloatLike(Clean(part, "d.", "d"));
                    if (n > 0) view.Depth = (float)n.Value;
                }
                else
                {
                    var dim = whole.Split('x');
                    var a = Numbers.ParseFloatLike(dim[0]);
                    if (a.HasValue && IsEmpty(view.Width)) view.Width = (float)a.Value;
                    var b = dim.Length > 1 ? Numbers.ParseFloatLike(dim[1]) : null;
                    if (b.HasValue && IsEmpty(view.Height)) view.Height = (float)b.Value;
                    var c = dim.Length > 2 ? Numbers.ParseFloatLike(dim[2]) : null;
                    if (c.HasValue && IsEmpty(view.Depth)) view.Depth = (float)c.Value;
                }
            }
        }

        private static bool IsEmpty(float? value)
        {
            return !value.HasValue || value.Value == 0f;
        }
    }
}
