using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace FurnitureFeed
{
    /// <summary>Number rules of the reference transformation (GraphqlAdapter/src/format.js).</summary>
    public static class Numbers
    {
        private static readonly Regex Thousands = new Regex(@"^[+-]?\d{1,3}(,\d{3})+(\.\d+)?$", RegexOptions.Compiled);
        private static readonly Regex Plain = new Regex(@"^[+-]?(\d+\.?\d*|\.\d+)([eE][+-]?\d+)?$", RegexOptions.Compiled);

        /// <summary>float.ToString(): a 32-bit float with up to 7 significant digits, no trailing zeros, no separators.</summary>
        public static string FmtFloat(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return "0";
            return value.ToString("G7", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Strict parse in the spirit of float.Parse: sign, thousands commas, decimals, exponent, surrounding spaces.
        /// Null where float.Parse would throw (empty text, stray letters, "30-45").
        /// </summary>
        public static double? ParseFloatLike(string text)
        {
            if (text == null) return null;
            var s = text.Trim();
            if (s.Length == 0) return null;
            double result;
            if (Thousands.IsMatch(s))
                return double.TryParse(s.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out result) ? result : (double?)null;
            if (Plain.IsMatch(s))
                return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out result) ? result : (double?)null;
            return null;
        }
    }
}
