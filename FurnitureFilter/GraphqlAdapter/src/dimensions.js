import { parseFloatLike } from './format.js';

/** Custom field names the generator treats as the dimensions text (including its misspellings). */
export const DIMENSION_FIELD_NAMES = ['dimensions', 'dimensons', 'dimension', 'dime', 'dimmensions'];

const clean = (text, ...prefixes) => {
  let s = text;
  for (const p of prefixes) s = s.split(p).join('');
  return s.split(' ').join('').split('"').join('').trim();
};

/**
 * Port of `FilterBuilder.setDimensions`: reads "30"W x 20"D x 40"H" style text and overrides
 * Width/Height/Depth of `view` where the part parses to a positive number. Anything that does not
 * parse is ignored, so the values taken from the product itself stay.
 *
 * Quirks kept on purpose (they decide which numbers end up in the feed):
 *  - the part is classified by the first of w, h, d found at index > 0;
 *  - a part with none of those letters triggers the positional fallback over the whole text.
 */
export function applyDimensions(view, text) {
  const next = { ...view };
  const parts = String(text).toLowerCase().split('x');

  for (const part of parts) {
    if (part.indexOf('w') > 0) {
      const n = parseFloatLike(clean(part, 'w.', 'w'));
      if (n > 0) next.Width = n;
    } else if (part.indexOf('h') > 0) {
      const n = parseFloatLike(clean(part, 'h.', 'h'));
      if (n > 0) next.Height = n;
    } else if (part.indexOf('d') > 0) {
      const n = parseFloatLike(clean(part, 'd.', 'd'));
      if (n > 0) next.Depth = n;
    } else {
      // Positional fallback ("30 x 20 x 40"): only fills what is still empty.
      const dim = String(text).toLowerCase().split('x');
      const a = parseFloatLike(dim[0]);
      if (dim.length > 0 && Number.isFinite(a) && !next.Width) next.Width = a;
      const b = parseFloatLike(dim[1]);
      if (dim.length > 1 && Number.isFinite(b) && !next.Height) next.Height = b;
      const c = parseFloatLike(dim[2]);
      if (dim.length > 2 && Number.isFinite(c) && !next.Depth) next.Depth = c;
    }
  }

  return next;
}
