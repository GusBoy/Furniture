// The keyword box of a category page and the answer when nothing matches it (spec storefront-category-search).
// Plain strings, so the module loads without a page and the markup can be tested.
import { esc } from './dom.js';
import { t, th } from './text.js';

export const KEYWORD_PLACEHOLDER = 'Search in this category…';

/** The box above the facets. It sits OUTSIDE #filterDiv, which is redrawn on every change: the shopper's focus and caret must survive that. */
export const keywordBoxHtml = (value = '') => `<div class="of-keyword"><input type="search" id="of-keyword" placeholder="${esc(t(KEYWORD_PLACEHOLDER))}" aria-label="${esc(t('Search in this category'))}" autocomplete="off" value="${esc(value)}"></div>`;

/** Put in the product grid when no product of the category has every word. The link clears the keyword (app.js: data-action="chip-keyword"). */
export const keywordEmptyHtml = (keyword) => `<p class="of-keyword-empty">${th('No products in this category match "{keyword}".', { keyword }, esc)} <a href="#" data-action="chip-keyword">${esc(t('Clear search'))}</a></p>`;
