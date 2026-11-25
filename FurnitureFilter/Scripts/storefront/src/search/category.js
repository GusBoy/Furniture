// The keyword box of a category page (spec storefront-category-search): the products of the open category that have every word.
//  - the index of the category is built on the first non-empty keyword, not when the page opens, and kept for the page;
//  - strict: only products with every word, no "any word will do" (that is the search page's fallback);
//  - the answer keeps the order of the file, whatever the sort is: sorting is the page's business (app.js), not a relevance order;
//  - an empty keyword (or one with nothing but punctuation) is every product, and costs no index.
import { buildSearchIndex } from './index.js';
import { queryWords, searchCatalog } from './query.js';

/**
 * @param {object[]} products                     the products of the category file
 * @param {{ synonyms?: string[][], buildIndex?: (products: object[]) => any }} [options]  buildIndex is injectable for tests
 * @returns {(keyword: string) => object[]}
 */
export function createKeywordFilter(products, { synonyms = [], buildIndex = buildSearchIndex } = {}) {
  let index = null;
  return function keywordFilter(keyword) {
    if (queryWords(keyword).length === 0) return products;
    index ??= buildIndex(products);
    const found = new Set(searchCatalog(index, products, keyword, { synonyms, partial: false }).products.map((p) => p.ID));
    return products.filter((p) => found.has(p.ID));
  };
}
