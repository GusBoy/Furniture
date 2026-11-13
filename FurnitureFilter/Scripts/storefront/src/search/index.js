// The search index of the search page: built in the browser from the file of all products (no index file on the server,
// the generator is not involved) and kept in the same IndexedDB cache as the file, one index per build of the files.
//
// Fields (weights in config.js: SEARCH_BOOST):
//   name      product name                                  typos forgiven (query.js)
//   sku       the whole SKU as ONE token, lower case          found only in full or by its beginning, never by its middle
//   brand     brand name
//   category  category name, words of its address, values of the `Category` custom field (a product may be in several)
//   facets    values of the other custom fields the facets are built from (Color, Material, Size ...), not their names
// Only the product ID is kept in the index: the products themselves stay in the file's array.
import MiniSearch from '../../../../GraphqlAdapter/src/minisearch.js';
import { NON_FACET_FIELDS } from '../config.js';

/** Bump whenever the fields or the tokenizing change: indexes cached under the old number are then ignored. */
export const SEARCH_INDEX_FORMAT = 1;

export const SEARCH_FIELDS = ['name', 'sku', 'brand', 'category', 'facets'];

const text = (value) => (value === null || value === undefined ? '' : String(value));
const customValues = (product, keep) => (Array.isArray(product.CustomField) ? product.CustomField : [])
  .filter((f) => f && keep(f.Name))
  .map((f) => text(f.Value));

/** Text of one field of a product, as the index sees it. */
export function fieldOf(product, field) {
  switch (field) {
    case 'ID': return product.ID;
    case 'name': return text(product.Name);
    case 'sku': return text(product.Sku).trim();
    case 'brand': return text(product.BrandName);
    case 'category': return [text(product.Category), text(product.CategoryUrl), ...customValues(product, (n) => n === 'Category')].join(' ');
    case 'facets': return customValues(product, (n) => n !== 'Category' && n !== 'Brand' && !NON_FACET_FIELDS.has(n)).join(' ');
    default: return '';
  }
}

/** The SKU is one token; every other field is split on spaces and punctuation (MiniSearch's own rule). */
function tokenize(value, field) {
  if (field !== 'sku') return MiniSearch.getDefault('tokenize')(value, field);
  return value ? [value] : [];
}

/** Options shared by building and by loading a cached index: both must be the same. */
export const INDEX_OPTIONS = { idField: 'ID', fields: SEARCH_FIELDS, storeFields: [], extractField: fieldOf, tokenize };

/** Products the search can return: entries without an ID are not products, a repeated ID counts once (the first). */
export function searchableProducts(products) {
  const seen = new Set();
  return (Array.isArray(products) ? products : []).filter((p) => {
    if (!p || typeof p !== 'object' || !p.ID || seen.has(p.ID)) return false;
    seen.add(p.ID);
    return true;
  });
}

export function buildSearchIndex(products) {
  const index = new MiniSearch(INDEX_OPTIONS);
  index.addAll(searchableProducts(products));
  return index;
}

export const searchIndexKey = (build) => `search:${build}:v${SEARCH_INDEX_FORMAT}`;

/**
 * The index for this build: from the cache when it holds one for the same products, otherwise built and stored.
 * A cache that is missing, fails or holds something unreadable only means building again.
 *
 * @param {object[]} products   the file's products
 * @param {string} build        build of the files (index.json)
 * @param {{ get(key): Promise<any>, set(key, value): Promise<boolean> }} [cache]
 * @param {{ defer?: (task: () => void) => void }} [options]  when to store a built index; by default after the page has had
 *   its turn (`JSON.stringify` of a 20 000-product index takes ~0.3 s and must not hold back the results)
 * @returns {Promise<{ index: MiniSearch, fromCache: boolean, stored: Promise<boolean> }>} `stored` settles once the index is in
 *   the cache (false when it could not be stored or came from there)
 */
export async function loadSearchIndex(products, build, cache, { defer = (task) => setTimeout(task, 0) } = {}) {
  const expected = searchableProducts(products).length;
  const key = build ? searchIndexKey(build) : null;
  if (cache && key) {
    try {
      const json = await cache.get(key);
      if (typeof json === 'string') {
        const index = MiniSearch.loadJSON(json, INDEX_OPTIONS);
        if (index.documentCount === expected) return { index, fromCache: true, stored: Promise.resolve(false) };
      }
    } catch { /* unreadable: build again */ }
  }

  const index = buildSearchIndex(products);
  const stored = !(cache && key) ? Promise.resolve(false) : new Promise((resolve) => {
    defer(() => {
      // not stored: the next search builds again
      try { Promise.resolve(cache.set(key, JSON.stringify(index))).then((ok) => resolve(ok === true), () => resolve(false)); } catch { resolve(false); }
    });
  });
  return { index, fromCache: false, stored };
}
