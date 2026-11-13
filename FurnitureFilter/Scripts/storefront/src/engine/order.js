// The order of the values inside a facet: sizes by size, everything else naturally (2 before 10, case ignored).

/** Size groups from the smallest; names inside a group are synonyms. */
const SIZE_RANKS = [
  ['5XS'], ['4XS'], ['3XS', 'XXXS'], ['2XS', 'XXS'], ['XS'], ['XS/S'], ['S'], ['S/M'], ['M'], ['M/L'], ['L'], ['L/XL'],
  ['XL'], ['2XL', 'XXL'], ['3XL', 'XXXL'], ['4XL', 'XXXXL'], ['5XL', 'XXXXXL'],
];
const SIZE_RANK = new Map(SIZE_RANKS.flatMap((names, rank) => names.map((n) => [n, rank])));

const collator = new Intl.Collator('en', { numeric: true, sensitivity: 'base' });
const byCode = (a, b) => (a > b ? 1 : a < b ? -1 : 0);
const sizeRank = (value) => SIZE_RANK.get(String(value).trim().toUpperCase().replace(/\s+/g, ''));

/**
 * Compares two values of one facet. Never returns 0 for different strings, so the order is the same on every run.
 * @param {string} facet
 * @param {string} a
 * @param {string} b
 */
export function compareValues(facet, a, b) {
  if (facet === 'Size') {
    const ra = sizeRank(a);
    const rb = sizeRank(b);
    if (ra !== undefined && rb !== undefined && ra !== rb) return ra - rb;
    if (ra !== undefined && rb === undefined) return -1;
    if (ra === undefined && rb !== undefined) return 1;
  }
  return collator.compare(a, b) || byCode(a, b);
}
