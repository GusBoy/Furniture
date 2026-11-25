// The search step of the search page, between loading the file of all products and drawing the filters (main.js).
// Whatever goes wrong in the new search (building or loading the index, running the query), the page still gets results: the old search
// (the whole phrase as part of a field, feeds.js) picks them and the error goes to the client's error log. Nothing here throws.
import { searchProducts } from '../feeds.js';
import { loadSearchIndex } from './index.js';
import { searchCatalog } from './query.js';
import { buildVocabulary, correctPhrase } from './suggest.js';

/**
 * The search and, when it finds nothing, the search again with the misspelt words put right, and only then, so a good query is never
 * rewritten. The search page and the suggestions under the search box both go through here: one set of rules.
 * @param {object} index      from loadSearchIndex
 * @param {object[]} products the file's products
 * @param {string} phrase
 * @param {{ synonyms?: string[][], search?: Function, correct?: Function, vocabulary?: Map|((products: object[]) => Map) }} [options]
 *   vocabulary: the dictionary from buildVocabulary, or a function that makes it (called only when a correction is needed)
 * @returns {{ found: { products: object[], partial: boolean }, corrected: string|null }}
 */
export function findProducts(index, products, phrase, { synonyms = [], search = searchCatalog, correct = correctPhrase, vocabulary = buildVocabulary } = {}) {
  let found = search(index, products, phrase, { synonyms });
  let corrected = null;
  if (found.products.length === 0) {
    const fixed = correct(phrase, typeof vocabulary === 'function' ? vocabulary(products) : vocabulary);
    if (fixed !== phrase) {
      const again = search(index, products, fixed, { synonyms });
      if (again.products.length > 0) { found = again; corrected = fixed; }
    }
  }
  return { found, corrected };
}

/**
 * @param {{ products: object[], searchTerm: string, build: string, synonyms?: string[][] }} page
 * @param {object} [deps]   injectable for tests: cache, loadIndex, search, vocabulary, correct, report(error, context), now
 * @returns {Promise<{ products: object[], partial: boolean, corrected: string|null, fallback: boolean, indexFromCache: boolean, searchMs: number }>}
 *   `corrected`: the phrase that found the products when the typed one found none (words the catalog lacks replaced by the nearest ones), else null;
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
    const { found, corrected } = findProducts(index, products, searchTerm, { synonyms, search, correct: deps.correct, vocabulary: deps.vocabulary });
    return done({ products: found.products, partial: found.partial, corrected, fallback: false, indexFromCache: fromCache });
  } catch (error) {
    try { deps.report?.(error, { stage: 'search' }); } catch { /* reporting must never break the page */ }
    return done({ products: searchProducts(products, searchTerm), partial: false, corrected: null, fallback: true, indexFromCache: false });
  }
}
