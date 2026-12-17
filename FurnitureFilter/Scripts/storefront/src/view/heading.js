import { esc } from './dom.js';
import { t, th } from './text.js';

export const PARTIAL_NOTE = 'Showing partial matches';
export const POPULAR_NOTE = 'Nothing matched your search. Here are some popular products.';

/**
 * The search page heading: "N results for '…'", and under it a note when no product had every word of the query
 * and the search fell back to products with any word.
 * `corrected`: the phrase that found the products when the typed one found none: the count and title are about it, and a line
 * under the title says what was typed.
 */
export function searchHeadingHtml(count, searchTerm, partial = false, corrected = null, popular = false) {
  // nothing was found and the merchant's popular products stand in for the results (rules.json, search.emptyPopular)
  if (popular) return `<h1 class="page-heading" style="display: block;">${th("{count} results for '{phrase}'", { count: 0, phrase: searchTerm }, esc)}</h1><p class="of-popular">${esc(t(POPULAR_NOTE))}</p>`;
  const shown = corrected || searchTerm;
  const title = `<h1 class="page-heading" style="display: block;">${th("{count} results for '{phrase}'", { count, phrase: shown }, esc)}</h1>`;
  const fixed = corrected ? `<p class="of-corrected">${correctedNote(searchTerm, corrected)}</p>` : '';
  return `${title}${fixed}${partial ? `<p class="of-partial">${esc(t(PARTIAL_NOTE))}</p>` : ''}`;
}

/** The line under the heading of a corrected search (text, escaped). */
export const correctedNote = (typed, corrected) => th("No results for '{typed}'. Showing results for '{corrected}'", { typed, corrected }, esc);
