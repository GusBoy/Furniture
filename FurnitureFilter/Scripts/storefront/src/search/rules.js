// The merchant's search rules on the search page (design arch-epic-freshclick-parity, "Поиск: порядок шагов"):
//  1. redirectFor: a merchant redirect for the whole phrase, else the product of an exact SKU (skuRedirect), else the category of that name
//     (categoryRedirect); the first one found wins. Pure: the page decides whether to follow it (mayRedirect keeps it from looping, AD-22);
//  2. the merchant's ignore words and one-way synonyms go into the query (query.js);
//  3. applySearchRules: excluded products and categories go, products hidden for this phrase go, products pinned for it come first (AD-23);
//  4. emptyFallback: nothing left → the merchant's page, else the merchant's popular products.
import { safeUrl } from '../rules.js';

/** The same phrase is not redirected twice within this time in one tab: a redirect to a page that searches again cannot loop. */
export const REDIRECT_REPEAT_MS = 10000;
const REDIRECT_KEY = 'of-redirect';

export const normalizeTerm = (phrase) => String(phrase ?? '').trim().toLowerCase().replace(/\s+/g, ' ');
export const normalizeSku = (sku) => String(sku ?? '').toLowerCase().replace(/[\s-]+/g, '');

/**
 * @param {string} phrase
 * @param {ReturnType<import('../rules.js').parseRules>} rules
 * @param {{ products?: object[], categories?: { name?: string, path: string }[] }} data  the catalog's products and the categories of index.json
 * @returns {string|null} where to send the shopper
 */
export function redirectFor(phrase, rules, { products = [], categories = [] } = {}) {
  const term = normalizeTerm(phrase);
  if (!term) return null;
  const own = rules.search.redirects.find((r) => r.terms.includes(term));
  if (own) return own.url;

  if (rules.search.skuRedirect) {
    const sku = normalizeSku(term);
    const hits = sku ? products.filter((p) => p && normalizeSku(p.Sku) === sku) : [];
    if (hits.length === 1) {
      const url = safeUrl(hits[0].DetailsUrl);
      if (url) return url;
    }
  }

  if (rules.search.categoryRedirect) {
    const hits = categories.filter((c) => c && typeof c.name === 'string' && normalizeTerm(c.name) === term);
    if (hits.length === 1) return safeUrl(hits[0].path);
  }
  return null;
}

/**
 * Whether the page may follow a redirect for this phrase now, and notes that it did (sessionStorage-like `session`). A storage that throws
 * (private mode, blocked) lets the redirect happen: a loop is then still cut by the browser's own redirect limit.
 */
export function mayRedirect(phrase, session, now = Date.now()) {
  const term = normalizeTerm(phrase);
  try {
    const last = JSON.parse(session.getItem(REDIRECT_KEY) || 'null');
    if (last && last.term === term && now - last.at < REDIRECT_REPEAT_MS) return false;
    session.setItem(REDIRECT_KEY, JSON.stringify({ term, at: now }));
  } catch { /* no storage: allow */ }
  return true;
}

/**
 * Where the search page should go instead of showing results (redirectFor), or null. A target is taken only once per phrase within
 * REDIRECT_REPEAT_MS (mayRedirect), so coming back from that page shows the results instead of looping. No target: the session is not touched.
 */
export function searchRedirect(phrase, rules, catalog, session, now = Date.now()) {
  if (!normalizeTerm(phrase)) return null;
  const url = redirectFor(phrase, rules, catalog);
  return url && mayRedirect(phrase, session, now) ? url : null;
}

/** word -> the words it also finds; a one-way rule only expands its `from` word (query.js merges this with the two-way groups). */
export function oneWaySynonymGroups(rules) {
  const map = new Map();
  for (const { from, to } of rules.search.oneWaySynonyms) {
    const all = map.get(from) || new Set([from]);
    for (const t of to) all.add(t);
    map.set(from, all);
  }
  return map;
}

const inCategories = (product, paths) => {
  if (!paths.length) return false;
  const url = typeof product.CategoryUrl === 'string' ? product.CategoryUrl : '';
  const path = url.endsWith('/') ? url : `${url}/`;
  return url !== '' && paths.some((p) => path.startsWith(p));
};

/** The products the merchant took out of search altogether, or for this phrase. */
function removedFor(term, rules) {
  const removed = new Set(rules.search.excludeProducts);
  for (const h of rules.search.hides) if (h.term === term) for (const id of h.products) removed.add(id);
  return removed;
}

/**
 * @param {object[]} found      what the search found, best first
 * @param {string} phrase
 * @param {ReturnType<import('../rules.js').parseRules>} rules
 * @param {object[]} catalog    every product of the file (a pinned product comes first even when the search did not find it)
 */
export function applySearchRules(found, phrase, rules, catalog) {
  const s = rules.search;
  if (!s.excludeProducts.length && !s.excludeCategories.length && !s.hides.length && !s.pins.length && !s.exactSkuFirst) return found;
  const term = normalizeTerm(phrase);
  const removed = removedFor(term, rules);
  const keep = (p) => p && !removed.has(p.ID) && !inCategories(p, s.excludeCategories);

  const pinnedIds = s.pins.filter((r) => r.term === term).flatMap((r) => r.products);
  const byId = new Map((Array.isArray(catalog) ? catalog : []).map((p) => [p?.ID, p]));
  const pinned = [];
  const seen = new Set();
  for (const id of pinnedIds) {
    const product = byId.get(id);
    if (product && !seen.has(id) && keep(product)) { pinned.push(product); seen.add(id); }
  }
  const rest = found.filter((p) => keep(p) && !seen.has(p.ID));
  // rules.json search.exactSkuFirst: the product whose SKU is the phrase (spaces, dashes, case ignored) leads, right after the pins
  const sku = s.exactSkuFirst ? normalizeSku(phrase) : '';
  const exact = sku ? rest.filter((p) => normalizeSku(p.Sku) === sku) : [];
  return [...pinned, ...exact, ...rest.filter((p) => !exact.includes(p))];
}

/**
 * What the search page shows when nothing is left: { kind: 'page', url } (go there), { kind: 'popular', products } (show these instead,
 * excluded ones taken out), or null (the usual "no results").
 */
export function emptyFallback(rules, catalog) {
  if (rules.search.emptyPage) return { kind: 'page', url: rules.search.emptyPage };
  const byId = new Map((Array.isArray(catalog) ? catalog : []).map((p) => [p?.ID, p]));
  const removed = new Set(rules.search.excludeProducts);
  const products = rules.search.emptyPopular
    .filter((id) => !removed.has(id))
    .map((id) => byId.get(id))
    .filter((p) => p && !inCategories(p, rules.search.excludeCategories));
  return products.length ? { kind: 'popular', products } : null;
}
