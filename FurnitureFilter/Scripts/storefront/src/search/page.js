// The search step of the search page, between loading the file of all products and drawing the filters (main.js).
// Whatever goes wrong in the new search (building or loading the index, running the query), the page still gets results: the old search
// (the whole phrase as part of a field, feeds.js) picks them and the error goes to the client's error log. Nothing here throws.
import { searchProducts } from '../feeds.js';
import { loadSearchIndex } from './index.js';
import { searchCatalog } from './query.js';
import { buildVocabulary, correctPhrase } from './suggest.js';
import { EMPTY_RULES } from '../rules.js';
import { applySearchRules, emptyFallback, oneWaySynonymGroups } from './rules.js';

/**
 * The search and, when it finds nothing, the search again with the misspelt words put right, and only then, so a good query is never
 * rewritten. The search page and the suggestions under the search box both go through here: one set of rules.
 * @param {object} index      from loadSearchIndex
 * @param {object[]} products the file's products
 * @param {string} phrase
 * @param {{ synonyms?: string[][], rules?: object, search?: Function, correct?: Function, vocabulary?: Map|((products: object[]) => Map) }} [options]
 *   vocabulary: the dictionary from buildVocabulary, or a function that makes it (called only when a correction is needed);
 *   rules: the merchant's rules (rules.js): ignore words and one-way synonyms go into the query, then exclusions, hides and pins (search/rules.js)
 * @returns {{ found: { products: object[], partial: boolean }, corrected: string|null }}
 */
export function findProducts(index, products, phrase, { synonyms = [], rules = EMPTY_RULES, search = searchCatalog, correct = correctPhrase, vocabulary = buildVocabulary } = {}) {
  const options = { synonyms, ignoreWords: rules.search.ignoreWords, oneWay: oneWaySynonymGroups(rules) };
  // the merchant's rules apply to what the shopper typed: a pin for `sofa` is a pin for `sofa`, not for a correction of it
  const ruled = (result, typed) => ({ ...result, products: applySearchRules(result.products, typed, rules, products) });
  let found = ruled(search(index, products, phrase, options), phrase);
  let corrected = null;
  if (found.products.length === 0) {
    const fixed = correct(phrase, typeof vocabulary === 'function' ? vocabulary(products) : vocabulary);
    if (fixed !== phrase) {
      const again = ruled(search(index, products, fixed, options), phrase);
      if (again.products.length > 0) { found = again; corrected = fixed; }
    }
  }
  return { found, corrected };
}

/**
 * @param {{ products: object[], searchTerm: string, build: string, synonyms?: string[][], rules?: object }} page
 * @param {object} [deps]   injectable for tests: cache, loadIndex, search, vocabulary, correct, report(error, context), now
 * @returns {Promise<{ products: object[], partial: boolean, corrected: string|null, fallback: boolean, indexFromCache: boolean, searchMs: number,
 *   empty: null|{ kind: 'page', url: string }|{ kind: 'popular' } }>}
 *   `corrected`: the phrase that found the products when the typed one found none (words the catalog lacks replaced by the nearest ones), else null;
 *   `fallback`: the old search picked the products because the new one failed;
 *   `empty`: nothing was found and the merchant set what to do then (rules.json): go to a page, or the products are the merchant's popular ones
 */
export async function runSearch({ products, searchTerm, build, synonyms = [], rules = EMPTY_RULES }, deps = {}) {
  const now = deps.now ?? (() => (globalThis.performance ? performance.now() : Date.now()));
  const loadIndex = deps.loadIndex ?? loadSearchIndex;
  const search = deps.search ?? searchCatalog;
  const started = now();
  const done = (result) => ({ ...result, searchMs: Math.round(now() - started) });
  try {
    const { index, fromCache } = await loadIndex(products, build, deps.cache);
    const { found, corrected } = findProducts(index, products, searchTerm, { synonyms, rules, search, correct: deps.correct, vocabulary: deps.vocabulary });
    if (found.products.length === 0) {
      const empty = emptyFallback(rules, products);
      if (empty?.kind === 'page') return done({ products: [], partial: false, corrected: null, fallback: false, indexFromCache: fromCache, empty });
      if (empty?.kind === 'popular') {
        return done({ products: empty.products, partial: false, corrected: null, fallback: false, indexFromCache: fromCache, empty: { kind: 'popular' } });
      }
    }
    return done({ products: found.products, partial: found.partial, corrected, fallback: false, indexFromCache: fromCache, empty: null });
  } catch (error) {
    try { deps.report?.(error, { stage: 'search' }); } catch { /* reporting must never break the page */ }
    return done({ products: searchProducts(products, searchTerm), partial: false, corrected: null, fallback: true, indexFromCache: false, empty: null });
  }
}
