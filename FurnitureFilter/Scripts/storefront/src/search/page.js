// The search step of the search page, between loading the file of all products and drawing the filters (main.js).
// Whatever goes wrong in the new search (building or loading the index, running the query), the page still gets results: the old search
// (the whole phrase as part of a field, feeds.js) picks them and the error goes to the client's error log. Nothing here throws.
import { searchProducts } from '../feeds.js';
import { loadSearchIndex } from './index.js';
import { searchCatalog } from './query.js';

/**
 * @param {{ products: object[], searchTerm: string, build: string, synonyms?: string[][] }} page
 * @param {object} [deps]   injectable for tests: cache, loadIndex, search, report(error, context), now
 * @returns {Promise<{ products: object[], partial: boolean, fallback: boolean, indexFromCache: boolean, searchMs: number }>}
 *   `fallback`: the old search picked the products because the new one failed
 */
export async function runSearch({ products, searchTerm, build, synonyms = [] }, deps = {}) {
  const now = deps.now ?? (() => (globalThis.performance ? performance.now() : Date.now()));
  const loadIndex = deps.loadIndex ?? loadSearchIndex;
  const search = deps.search ?? searchCatalog;
  const started = now();
  const done = (result) => ({ ...result, searchMs: Math.round(now() - started) });
  try {
    const { index, fromCache } = await loadIndex(products, build, deps.cache);
    const found = search(index, products, searchTerm, { synonyms });
    return done({ products: found.products, partial: found.partial, fallback: false, indexFromCache: fromCache });
  } catch (error) {
    try { deps.report?.(error, { stage: 'search' }); } catch { /* reporting must never break the page */ }
    return done({ products: searchProducts(products, searchTerm), partial: false, fallback: true, indexFromCache: false });
  }
}
