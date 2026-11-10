// Number helpers that reproduce what the C# generator writes into the feed.

/**
 * C# `float.ToString()` on .NET Framework: the value is a 32-bit float printed with up to
 * 7 significant digits ("G"), no trailing zeros, no thousands separator.
 */
export function fmtFloat(value) {
  const n = Number(value);
  if (!Number.isFinite(n)) return '0';
  return String(Number(Math.fround(n).toPrecision(7)));
}

/** C# `String.Format("{0:$#,##0.00;($#,##0.00);Zero}", x)`: negatives in parentheses, zero is the word "Zero". */
export function fmtCurrency(value) {
  const n = Number(value);
  if (n === 0 || !Number.isFinite(n)) return 'Zero';
  const body = '$' + Math.abs(n).toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  return n < 0 ? `(${body})` : body;
}

/**
 * Strict number parse in the spirit of C# `float.Parse`: optional sign, thousands commas, decimals,
 * exponent, surrounding spaces. Returns NaN where C# would throw (empty text, stray letters, "30-45").
 */
export function parseFloatLike(text) {
  if (text == null) return NaN;
  const s = String(text).trim();
  if (s === '') return NaN;
  if (/^[+-]?\d{1,3}(,\d{3})+(\.\d+)?$/.test(s)) return Number(s.replace(/,/g, ''));
  if (/^[+-]?(\d+\.?\d*|\.\d+)([eE][+-]?\d+)?$/.test(s)) return Number(s);
  return NaN;
}
