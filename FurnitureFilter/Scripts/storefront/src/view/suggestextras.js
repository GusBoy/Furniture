// The merchant's extras in the suggestions panel (rules.json search.links, popularSearches, recentSearches): markup only, and nothing
// that pulls in the search index, so it is tested on its own. Every dynamic text goes through esc().
import { normalizeTerm } from '../search/rules.js';
import { esc } from './dom.js';
import { t } from './text.js';

export const MAX_LINKS = 3;
export const itemId = (n) => `of-suggest-item-${n}`;

/** The search page of the store for a phrase. */
export const searchUrl = (phrase) => `/search.php?search_query=${encodeURIComponent(String(phrase ?? '').trim())}`;

/** The merchant's links (rules.json search.links) one of whose terms starts with the phrase; each once, MAX_LINKS at most. */
export function linksFor(phrase, links = []) {
  const typed = normalizeTerm(phrase);
  if (!typed) return [];
  return links.filter((l) => l.terms.some((term) => normalizeTerm(term).startsWith(typed))).slice(0, MAX_LINKS);
}

const searchItem = (phrase, n) => `<a class="of-suggest-item of-suggest-word" role="option" id="${itemId(n)}" href="${esc(searchUrl(phrase))}"><span class="of-suggest-name">${esc(phrase)}</span></a>`;

/**
 * The panel for an empty field: the shopper's recent searches, then the merchant's popular ones (rules.json search.popularSearches).
 * @returns {{ html: string, items: number }} empty when there is nothing to list
 */
export function idleHtml({ recent = [], popular = [] }) {
  let n = 0;
  let html = '';
  if (recent.length) html += `<div class="of-suggest-title">${esc(t('Recent searches'))}</div>${recent.map((p) => searchItem(p, n++)).join('')}`;
  if (popular.length) html += `<div class="of-suggest-title">${esc(t('Popular searches'))}</div>${popular.map((p) => searchItem(p, n++)).join('')}`;
  return { html, items: n };
}


/** The entries of the merchant's links, numbered from `start` (the urls were checked by the rules parser). */
export const linksHtml = (links, start = 0) => links.map((l, i) => `<a class="of-suggest-item of-suggest-link" role="option" id="${itemId(start + i)}" href="${esc(l.url)}"><span class="of-suggest-name">${esc(l.title)}</span></a>`).join('');
