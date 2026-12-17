// The panel under the theme's search box (spec storefront-search-suggestions): markup only, no data loading and no events (src/suggestions.js).
// Every dynamic text goes through esc(); every rule of the style sits under .of-suggest, so the theme is left alone.
import { STOP_WORDS } from '../config.js';
import { queryWords } from '../search/query.js';
import { esc } from './dom.js';
import { linksHtml } from './suggestextras.js';
import { t, tf, th } from './text.js';

export const SUGGEST_MIN_CHARS = 2;
export const MAX_CATEGORIES = 4;
export const MAX_PRODUCTS = 5;
export const SEARCHING_TEXT = 'Searching…';
export const LIST_ID = 'of-suggest-list';
export { itemId, searchUrl } from './suggestextras.js';
import { itemId, searchUrl } from './suggestextras.js';

const slashed = (path) => (String(path).endsWith('/') ? String(path) : `${path}/`);

/**
 * Categories whose name has a word of the phrase, or, for the last word, a word that begins with it (the shopper may still be typing it).
 * Entries of the feed index without a `name` (a generator from before the names) never match. Most products first, at most MAX_CATEGORIES.
 * A name that several categories share (King under Beds and under Bedroom Sets) is told apart by its parent: `Beds › King`.
 * @param {{ path: string, name?: string, products?: number }[]} categories   entries of feeds/index.json
 * @returns {{ name: string, label: string, path: string, products: number }[]}
 */
export function suggestCategories(categories, phrase) {
  const words = queryWords(phrase);
  if (words.length === 0 || !Array.isArray(categories)) return [];
  const named = categories.filter((c) => c && typeof c.name === 'string' && c.name.trim() !== '' && typeof c.path === 'string');
  const byPath = new Map(named.map((c) => [slashed(c.path).toLowerCase(), c]));
  const matches = (name) => {
    const parts = name.toLowerCase().split(/[^\p{L}\p{N}]+/u).filter(Boolean);
    return words.some((w, i) => parts.some((p) => (i === words.length - 1 ? p.startsWith(w) : p === w)));
  };
  return named
    .filter((c) => matches(c.name))
    .map((c, position) => ({ c, position }))
    .sort((a, b) => (b.c.products || 0) - (a.c.products || 0) || a.position - b.position)
    .slice(0, MAX_CATEGORIES)
    .map(({ c }) => {
      const parentPath = slashed(c.path).replace(/[^/]+\/$/, '').toLowerCase();
      const parent = parentPath !== '/' ? byPath.get(parentPath) : null;
      return { name: c.name, label: parent ? `${parent.name} › ${c.name}` : c.name, path: slashed(c.path), products: c.products || 0 };
    });
}

/** The name with the beginnings of the typed words in <mark>; the text is escaped. */
export function highlight(name, phrase) {
  const words = String(phrase ?? '').toLowerCase().split(/[\s,]+/).filter((w) => w && !STOP_WORDS.has(w));
  const text = String(name ?? '');
  if (words.length === 0) return esc(text);
  let out = '';
  let last = 0;
  for (const m of text.matchAll(/[\p{L}\p{N}]+/gu)) {
    const hit = words.some((w) => m[0].toLowerCase().startsWith(w));
    if (!hit) continue;
    const longest = Math.max(...words.filter((w) => m[0].toLowerCase().startsWith(w)).map((w) => w.length));
    out += `${esc(text.slice(last, m.index))}<mark>${esc(text.slice(m.index, m.index + longest))}</mark>`;
    last = m.index + longest;
  }
  return out + esc(text.slice(last));
}

/** `$879.99`: SalePriceStr comes without the sign, PriceStr with it. */
export function priceText(product) {
  const sale = String(product.SalePriceStr ?? '').trim();
  if (sale) return sale.startsWith('$') ? sale : `$${sale}`;
  return String(product.PriceStr ?? '').trim();
}

function productItem(product, n, phrase) {
  const image = product.Image ? `<img class="of-suggest-img" src="${esc(product.Image)}" alt="" loading="lazy">` : '<span class="of-suggest-img"></span>';
  const price = priceText(product);
  return `<a class="of-suggest-item of-suggest-product" role="option" id="${itemId(n)}" href="${esc(product.DetailsUrl || '#')}">${image}`
    + `<span class="of-suggest-name">${highlight(product.Name, phrase)}</span>${price ? `<span class="of-suggest-price">${esc(price)}</span>` : ''}</a>`;
}

/**
 * @param {object} view
 * @param {string} view.phrase          what the shopper typed
 * @param {boolean} [view.loading]      the files are still coming: only "Searching…"
 * @param {object[]} [view.products]    products found (best first); the panel shows the first MAX_PRODUCTS
 * @param {number} [view.total]         how many the search page will show for the phrase (the count in "All results")
 * @param {object[]} [view.categories]  entries of the feed index
 * @param {string|null} [view.corrected] the corrected phrase the products were found by when the typed one found none
 * @param {object[]} [view.links]       the merchant's links for the phrase (linksFor), shown first
 * @returns {{ html: string, items: number }}  `items`: how many selectable entries (category, product and "All results" links) the panel has
 */
export function suggestionsHtml({ phrase, loading = false, products = [], total = products.length, categories = [], corrected = null, links = [] }) {
  if (loading) return { html: `<div class="of-suggest-status">${esc(t(SEARCHING_TEXT))}</div>`, items: 0 };
  const cats = suggestCategories(categories, corrected || phrase);
  const shown = products.slice(0, MAX_PRODUCTS);
  if (links.length === 0 && cats.length === 0 && shown.length === 0) return { html: `<div class="of-suggest-status">${th("No results for '{phrase}'", { phrase }, esc)}</div>`, items: 0 };

  let n = 0;
  let html = '';
  html += linksHtml(links, n);
  n += links.length;
  if (corrected) html += `<div class="of-suggest-did">${esc(t('Did you mean'))} <b>${esc(corrected)}</b>?</div>`;
  if (cats.length > 0) {
    html += `<div class="of-suggest-title">${esc(t('Categories'))}</div>`;
    for (const c of cats) html += `<a class="of-suggest-item of-suggest-category" role="option" id="${itemId(n++)}" href="${esc(c.path)}"><span class="of-suggest-name">${highlight(c.label, corrected || phrase)}</span></a>`;
  }
  if (shown.length > 0) {
    html += `<div class="of-suggest-title">${esc(t('Products'))}</div>`;
    for (const p of shown) html += productItem(p, n++, corrected || phrase);
    html += `<a class="of-suggest-item of-suggest-all" role="option" id="${itemId(n++)}" href="${esc(searchUrl(phrase))}">${esc(tf('All results ({total})', { total }))}</a>`;
  }
  return { html, items: n };
}
