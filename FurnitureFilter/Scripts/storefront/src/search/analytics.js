// The search page tells the store analytics what was searched and how many products were found: the GA4 recommended event
// `search` with `search_term`, pushed to window.dataLayer (GTM, or gtag.js reading it) and, when the page has gtag, sent through it too.
// Called once from main.js after the search, never from render(): facets, sorts and pages add no events. Nothing here throws.
import { SEARCH_TERM_MAX, SEND_GTAG } from '../config.js';

const SENT = '__orangeFiltersSearchSent';

/** The phrase as reported: spaces collapsed and trimmed, at most SEARCH_TERM_MAX characters. */
export const searchTermForAnalytics = (phrase) => String(phrase ?? '').replace(/\s+/g, ' ').trim().slice(0, SEARCH_TERM_MAX);

/**
 * @param {{ searchTerm: string, resultsCount: number }} search   resultsCount: products found, before any filter
 * @param {object} [win]   the page's window (a stub in tests)
 * @param {{ sendGtag?: boolean }} [options]
 * @returns {boolean} false when the page already reported its search
 */
export function reportSearch({ searchTerm, resultsCount }, win = globalThis.window, { sendGtag = SEND_GTAG } = {}) {
  if (!win || win[SENT]) return false;
  win[SENT] = true;
  const params = { search_term: searchTermForAnalytics(searchTerm), results_count: resultsCount };
  try {
    win.dataLayer = win.dataLayer || [];
    win.dataLayer.push({ event: 'search', ...params });
  } catch { /* the store's analytics must never break the page */ }
  if (sendGtag) {
    try {
      if (typeof win.gtag === 'function') win.gtag('event', 'search', { ...params });
    } catch { /* same */ }
  }
  return true;
}
