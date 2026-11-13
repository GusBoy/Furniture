import { NON_FACET_FIELDS } from '../config.js';
import { compareValues } from './order.js';
import { inRanges } from './ranges.js';

/** The facets shown first, in this order; the rest follow in order of appearance. */
const LEADING_FACETS = ['Category', 'Size'];

function fieldsOf(product, hiddenFacets) {
  const fields = new Map();
  for (const f of product.CustomField || []) {
    if (NON_FACET_FIELDS.has(f.Name) || hiddenFacets.has(f.Name)) continue;
    if (!fields.has(f.Name)) fields.set(f.Name, new Set());
    fields.get(f.Name).add(f.Value);
  }
  return fields;
}

const matches = (row, selection, skip) => {
  for (const [facet, picked] of selection) {
    if (facet === skip || picked.size === 0) continue;
    const values = row.fields.get(facet);
    if (!values) return false;
    let hit = false;
    for (const v of picked) if (values.has(v)) { hit = true; break; }
    if (!hit) return false;
  }
  return true;
};

const orderFacets = (names) => [
  ...LEADING_FACETS.filter((n) => names.includes(n)),
  ...names.filter((n) => !LEADING_FACETS.includes(n)),
];

/**
 * Applies the ranges and the selected facet values to the products.
 *  - a product passes when it has a selected value in every facet that has a selection (OR inside a facet);
 *  - the count of a value is the number of range-passing products with it that pass every OTHER facet,
 *    so the sibling values of a facet being chosen stay countable; selected values are always listed.
 *
 * @param {object[]} products
 * @param {{ selection: Map<string, Set<string>>, ranges: object, hiddenFacets: Set<string> }} filters
 * @returns {{ products: object[], facets: { name: string, values: { name: string, count: number, checked: boolean }[] }[] }}
 */
export function computeView(products, { selection, ranges, hiddenFacets }) {
  const rows = products.filter((p) => inRanges(p, ranges)).map((product) => ({ product, fields: fieldsOf(product, hiddenFacets) }));

  const names = [];
  for (const row of rows) for (const name of row.fields.keys()) if (!names.includes(name)) names.push(name);

  const facets = orderFacets(names).map((name) => {
    const counts = new Map();
    for (const row of rows) {
      if (!matches(row, selection, name)) continue;
      for (const value of row.fields.get(name) || []) counts.set(value, (counts.get(value) || 0) + 1);
    }
    const picked = selection.get(name) || new Set();
    for (const value of picked) if (!counts.has(value)) counts.set(value, 0);
    const values = [...counts]
      .map(([value, count]) => ({ name: value, count, checked: picked.has(value) }))
      .sort((a, b) => compareValues(name, a.name, b.name));
    return { name, values };
  });

  return { products: rows.filter((r) => matches(r, selection, null)).map((r) => r.product), facets };
}

/**
 * The products that pass the selected facet values and every range except `skipRange`: what a range's own bounds are taken from,
 * so a slider keeps its extent after it is set (like the counts of a facet being chosen).
 */
export function productsWithout(products, { selection, ranges, hiddenFacets }, skipRange) {
  const others = { ...ranges };
  delete others[skipRange];
  return products
    .filter((p) => inRanges(p, others))
    .filter((p) => matches({ fields: fieldsOf(p, hiddenFacets) }, selection, null));
}

/** Facet name -> every value, over all products: what a URL may refer to. */
export function knownValues(products, hiddenFacets) {
  const known = new Map();
  for (const p of products) {
    for (const [name, values] of fieldsOf(p, hiddenFacets)) {
      if (!known.has(name)) known.set(name, new Set());
      for (const v of values) known.get(name).add(v);
    }
  }
  return known;
}

/** "1Chairs" -> "Chairs": the Category values carry a sort digit. */
export const displayName = (facet, value) => (facet === 'Category' && value[0] === '1' ? value.slice(1) : value);
