import { esc } from './dom.js';

export const PARTIAL_NOTE = 'Showing partial matches';

/**
 * The search page heading: "N results for '…'", and under it a note when no product had every word of the query
 * and the search fell back to products with any word.
 * `corrected`: the phrase that found the products when the typed one found none: the count and title are about it, and a line
 * under the title says what was typed.
 */
export function searchHeadingHtml(count, searchTerm, partial = false, corrected = null) {
  const shown = corrected || searchTerm;
  const title = `<h1 class="page-heading" style="display: block;">${count} results for '${esc(shown)}'</h1>`;
  const fixed = corrected ? `<p class="of-corrected">${correctedNote(searchTerm, corrected)}</p>` : '';
  return `${title}${fixed}${partial ? `<p class="of-partial">${PARTIAL_NOTE}</p>` : ''}`;
}

/** The line under the heading of a corrected search (text, escaped). */
export const correctedNote = (typed, corrected) => `No results for '${esc(typed)}'. Showing results for '${esc(corrected)}'`;
