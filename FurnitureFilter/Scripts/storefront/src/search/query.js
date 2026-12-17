// What the search page shows for a phrase (spec storefront-search):
//  - the phrase is split into words on spaces and commas; the order of the words does not matter;
//  - every word must be found (AND); when no product has them all, any word will do (OR) and the answer is `partial`;
//  - a word is found in the name (typos forgiven: 1 from SEARCH_FUZZY_ONE letters, 2 from SEARCH_FUZZY_TWO), in the brand,
//    category or facet values (no typos), or as the whole SKU or its beginning (never a typo, never its middle);
//  - only the LAST word may be unfinished (a word beginning): the earlier ones are typed out, `red` must not find `Redwood`;
//  - a word of a merchant synonym group finds any word of the group; a group entry of several words needs all of them;
//  - the order is by score (name and SKU weigh most, exact above beginning or typo), equal scores keep the file's order.
import { SEARCH_BOOST, SEARCH_FUZZY_ONE, SEARCH_FUZZY_TWO, STOP_WORDS } from '../config.js';
import { searchableProducts } from './index.js';

const AND = 'AND';
const OR = 'OR';

/** Typos forgiven in a word of a product name. */
export const typosFor = (term) => (term.length >= SEARCH_FUZZY_TWO ? 2 : term.length >= SEARCH_FUZZY_ONE ? 1 : 0);

/**
 * Words of the phrase, lower case; punctuation stuck to the ends of a word (`sofa,` `"king"`) is dropped.
 * Stop words (config.js) are dropped too, unless nothing else is left: a query of stop words only searches for them.
 */
export function queryWords(phrase, ignoreWords = []) {
  const words = String(phrase ?? '').toLowerCase().split(/[\s,]+/)
    .map((w) => w.replace(/^[^\p{L}\p{N}]+|[^\p{L}\p{N}]+$/gu, ''))
    .filter(Boolean);
  // the merchant's ignore words (rules.json) count like the built-in stop words: whole words only
  const extra = new Set(ignoreWords);
  const meaningful = words.filter((w) => !STOP_WORDS.has(w) && !extra.has(w));
  return meaningful.length > 0 ? meaningful : words;
}

/**
 * word -> its synonym group (a word in several groups gets all of them). `oneWay` (search/rules.js oneWaySynonymGroups) adds the merchant's
 * one-way rules: `sofa => couch` makes `sofa` find `couch` and never the other way round.
 */
export function synonymMap(groups, oneWay = null) {
  const map = new Map();
  if (oneWay) for (const [word, all] of oneWay) map.set(word, new Set(all));
  for (const group of Array.isArray(groups) ? groups : []) {
    for (const word of group) {
      const all = map.get(word) || new Set();
      for (const other of group) all.add(other);
      map.set(word, all);
    }
  }
  return map;
}

// the beginning of a word only for the last term of the last word (a word may split into terms: `b123-31` -> b123, 31)
const lastTermOnly = (term, i, terms) => i === terms.length - 1;

/** One way to write the word, searched in the text fields: typos only in the name, so two subqueries. */
function textQuery(text, unfinished) {
  const prefix = unfinished ? lastTermOnly : false;
  return {
    combineWith: OR,
    queries: [
      { queries: [text], combineWith: AND, fields: ['name'], prefix, fuzzy: typosFor },
      { queries: [text], combineWith: AND, fields: ['brand', 'category', 'facets'], prefix, fuzzy: false },
    ],
  };
}

/** One word of the phrase: the word and its synonyms in the text fields, or the SKU. */
function wordQuery(word, unfinished, synonyms) {
  const spellings = [...(synonyms.get(word) || [word])];
  if (!spellings.includes(word)) spellings.unshift(word);
  return {
    combineWith: OR,
    queries: [
      // the typed word may be unfinished; its synonyms are whole words
      ...spellings.map((s) => textQuery(s, unfinished && s === word)),
      { queries: [word], fields: ['sku'], prefix: true, fuzzy: false, tokenize: (s) => [s] },
    ],
  };
}

/** The query tree MiniSearch runs for these words. */
export function buildQuery(words, synonyms, combineWith) {
  return { combineWith, queries: words.map((w, i) => wordQuery(w, i === words.length - 1, synonyms)) };
}

/**
 * @param {import('minisearch').default} index   from loadSearchIndex
 * @param {object[]} products                    the file's products (the index holds only their IDs)
 * @param {string} phrase
 * @param {{ synonyms?: string[][], partial?: boolean, ignoreWords?: string[], oneWay?: Map<string, Set<string>>|null }} [options]
 *   partial: false = strict, only products with every word; nothing is found instead of "any word will do" (the category box)
 * @returns {{ products: object[], partial: boolean }} products best first; an empty phrase gives every product in file order
 */
export function searchCatalog(index, products, phrase, { synonyms = [], partial = true, ignoreWords = [], oneWay = null } = {}) {
  const all = searchableProducts(products);
  const words = queryWords(phrase, ignoreWords);
  if (words.length === 0) return { products: all, partial: false };

  const byId = new Map(all.map((p, i) => [p.ID, { product: p, position: i }]));
  const map = synonymMap(synonyms, oneWay);
  const run = (combineWith) => index.search(buildQuery(words, map, combineWith), { boost: SEARCH_BOOST })
    .filter((r) => byId.has(r.id))
    .sort((a, b) => b.score - a.score || byId.get(a.id).position - byId.get(b.id).position)
    .map((r) => byId.get(r.id).product);

  const every = run(AND);
  if (every.length > 0 || words.length === 1 || !partial) return { products: every, partial: false };
  return { products: run(OR), partial: true };
}
