import { esc } from './dom.js';

export const PARTIAL_NOTE = 'Showing partial matches';

/**
 * The search page heading: "N results for '…'", and under it a note when no product had every word of the query
 * and the search fell back to products with any word.
 */
export function searchHeadingHtml(count, searchTerm, partial = false) {
  const title = `<h1 class="page-heading" style="display: block;">${count} results for '${esc(searchTerm)}'</h1>`;
  return partial ? `${title}<p class="of-partial">${PARTIAL_NOTE}</p>` : title;
}
