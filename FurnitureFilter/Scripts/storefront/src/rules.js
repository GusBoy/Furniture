// The merchant's rules file, {feedsUrl}/rules.json (design _bmad-output/freshclick-parity/arch-epic-freshclick-parity.md, AD-20, AD-21).
// The lists a merchant keeps (redirects, pins, facet options, texts ...) are too big for the config tag, so the server publishes them as a file
// next to the catalog files and the tag carries only its version (`rulesVersion`). Here the file is parsed: every field is checked on its own,
// a bad field is dropped and the others stay, and nothing ever throws. Anything missing means "as in 1.11.0" (AD-26).

export const RULES_FILE = 'rules.json';
export const RULES_FORMAT = 1;

export const RULES_LIMITS = {
  redirects: 500, terms: 20, pins: 500, hides: 500, products: 50, excludeProducts: 2000, excludeCategories: 200,
  oneWaySynonyms: 200, synonymTargets: 20, ignoreWords: 200, wordLength: 50, emptyPopular: 24,
  facets: 100, values: 100, mergePerFacet: 500, texts: 300, textLength: 200, tooltip: 200,
  popularSearches: 10, links: 100, linkTitle: 80, swatches: 500, hideInPaths: 200, css: 20000,
};

const PER_PAGE_MIN = 4;
const PER_PAGE_MAX = 100;

const isObject = (v) => v !== null && typeof v === 'object' && !Array.isArray(v);
const list = (v) => (Array.isArray(v) ? v : []);
const word = (v) => (typeof v === 'string' ? v.trim().toLowerCase().replace(/\s+/g, ' ').slice(0, RULES_LIMITS.wordLength) : '');
const words = (v, max) => [...new Set(list(v).map(word).filter(Boolean))].slice(0, max);
const productId = (v) => {
  const n = typeof v === 'string' && /^\d+$/.test(v.trim()) ? Number(v) : v;
  return Number.isInteger(n) && n > 0 ? n : null;
};
const productIds = (v, max) => [...new Set(list(v).map(productId).filter((n) => n !== null))].slice(0, max);
const plainText = (v, max) => (typeof v === 'string' ? v.trim().slice(0, max) : '');

/**
 * An address the client may send a shopper to (AD-22): a path from the store root (`/returns/`, not `//host`) or an https address.
 * Spaces, backslashes and control characters are refused anywhere in it. Anything else is null.
 */
export function safeUrl(value) {
  if (typeof value !== 'string') return null;
  const url = value.trim();
  if (!url || /[\s\\\u0000-\u001f]/.test(url)) return null;
  if (url.startsWith('/')) return url.startsWith('//') ? null : url;
  if (/^https:\/\/[^/?#]+/i.test(url)) return url;
  return null;
}

/** A category path as the catalog files write it: from the root and ending with `/`. */
const categoryPath = (v) => {
  const url = safeUrl(v);
  if (!url || !url.startsWith('/')) return null;
  return url.endsWith('/') ? url : `${url}/`;
};

function searchRules(s) {
  const src = isObject(s) ? s : {};
  return {
    ignoreWords: words(src.ignoreWords, RULES_LIMITS.ignoreWords),
    oneWaySynonyms: list(src.oneWaySynonyms)
      .filter(isObject)
      .map((r) => ({ from: word(r.from), to: words(r.to, RULES_LIMITS.synonymTargets).filter((t) => t !== word(r.from)) }))
      .filter((r) => r.from && r.to.length)
      .slice(0, RULES_LIMITS.oneWaySynonyms),
    redirects: list(src.redirects)
      .filter(isObject)
      .map((r) => ({ terms: words(r.terms, RULES_LIMITS.terms), url: safeUrl(r.url) }))
      .filter((r) => r.terms.length && r.url)
      .slice(0, RULES_LIMITS.redirects),
    skuRedirect: src.skuRedirect === true,
    categoryRedirect: src.categoryRedirect === true,
    excludeProducts: productIds(src.excludeProducts, RULES_LIMITS.excludeProducts),
    excludeCategories: [...new Set(list(src.excludeCategories).map(categoryPath).filter(Boolean))].slice(0, RULES_LIMITS.excludeCategories),
    pins: termProducts(src.pins, RULES_LIMITS.pins),
    hides: termProducts(src.hides, RULES_LIMITS.hides),
    emptyPage: safeUrl(src.emptyPage),
    emptyPopular: productIds(src.emptyPopular, RULES_LIMITS.emptyPopular),
    // shown under the search box before anything is typed, in this order
    popularSearches: words(src.popularSearches, RULES_LIMITS.popularSearches),
    // a link of the merchant's at the top of the suggestions when the typed phrase has one of its terms (a page that is not a product)
    links: list(src.links)
      .filter(isObject)
      .map((l) => ({ terms: words(l.terms, RULES_LIMITS.terms), title: plainText(l.title, RULES_LIMITS.linkTitle), url: safeUrl(l.url) }))
      .filter((l) => l.terms.length && l.title && l.url)
      .slice(0, RULES_LIMITS.links),
    recentSearches: src.recentSearches === true,
    exactSkuFirst: src.exactSkuFirst === true,
  };
}

function termProducts(value, max) {
  return list(value)
    .filter(isObject)
    .map((r) => ({ term: word(r.term), products: productIds(r.products, RULES_LIMITS.products) }))
    .filter((r) => r.term && r.products.length)
    .slice(0, max);
}

const MATCHES = new Set(['any', 'all']);
const SELECTS = new Set(['multi', 'single']);
const SORTS = new Set(['default', 'alpha', 'count', 'custom']);

/** One facet's options; every field falls back to the 1.11.0 behaviour. */
function facetOption(o) {
  return {
    match: MATCHES.has(o.match) ? o.match : 'any',
    select: SELECTS.has(o.select) ? o.select : 'multi',
    collapsed: o.collapsed === true,
    collapsedMobile: o.collapsedMobile === true,
    sort: SORTS.has(o.sort) ? o.sort : 'default',
    values: [...new Set(list(o.values).filter((v) => typeof v === 'string' && v.length > 0))].slice(0, RULES_LIMITS.values),
    tooltip: plainText(o.tooltip, RULES_LIMITS.tooltip),
    capitalize: o.capitalize === true,
  };
}

function facetRules(f) {
  const src = isObject(f) ? f : {};
  const options = new Map();
  if (isObject(src.options)) {
    for (const [name, o] of Object.entries(src.options).slice(0, RULES_LIMITS.facets)) if (isObject(o)) options.set(name, facetOption(o));
  }
  const merge = new Map();
  if (isObject(src.merge)) {
    for (const [name, map] of Object.entries(src.merge).slice(0, RULES_LIMITS.facets)) {
      if (!isObject(map)) continue;
      const pairs = Object.entries(map).filter(([from, to]) => from && typeof to === 'string' && to.length > 0 && from !== to).slice(0, RULES_LIMITS.mergePerFacet);
      if (pairs.length) merge.set(name, new Map(pairs));
    }
  }
  return {
    order: [...new Set(list(src.order).filter((n) => typeof n === 'string' && n.length > 0))].slice(0, RULES_LIMITS.facets),
    options,
    merge,
    onSale: src.onSale === true,
    inStock: src.inStock === true,
    hideCounts: src.hideCounts === true,
    swatches: swatches(src.swatches),
    hideIn: hideIn(src.hideIn),
    // left out of category pages (the search has its own exclusions)
    excludeProducts: productIds(src.excludeProducts, RULES_LIMITS.excludeProducts),
  };
}

const HEX_COLOR = /^#(?:[0-9a-f]{3}|[0-9a-f]{6})$/i;

/** value name -> a hex colour of the merchant's for the Color facet's circle; only #rgb / #rrggbb, so nothing else reaches the style. */
function swatches(v) {
  const map = new Map();
  if (!isObject(v)) return map;
  for (const [name, color] of Object.entries(v).slice(0, RULES_LIMITS.swatches)) {
    if (name && typeof color === 'string' && HEX_COLOR.test(color.trim())) map.set(name, color.trim().toLowerCase());
  }
  return map;
}

/** facet -> category paths where the merchant hides it (the category and everything under it). */
function hideIn(v) {
  const map = new Map();
  if (!isObject(v)) return map;
  for (const [name, paths] of Object.entries(v).slice(0, RULES_LIMITS.facets)) {
    const clean = [...new Set(list(paths).map(categoryPath).filter(Boolean))].slice(0, RULES_LIMITS.hideInPaths);
    if (name && clean.length) map.set(name, clean);
  }
  return map;
}

/** The merchant's own CSS for the panel, put in a <style> as text: no < at all, so it can never close the element. */
const cssText = (v) => (typeof v === 'string' ? v.replace(/</g, '').slice(0, RULES_LIMITS.css) : '');

function gridRules(g) {
  const perPage = isObject(g) ? g.perPage : null;
  return { perPage: Number.isInteger(perPage) && perPage >= PER_PAGE_MIN && perPage <= PER_PAGE_MAX ? perPage : null };
}

function texts(t) {
  const map = new Map();
  if (!isObject(t)) return map;
  for (const [key, value] of Object.entries(t).slice(0, RULES_LIMITS.texts)) {
    if (typeof value === 'string') map.set(key, value.slice(0, RULES_LIMITS.textLength));
  }
  return map;
}

/** @returns {{ search: ReturnType<typeof searchRules>, facets: ReturnType<typeof facetRules>, grid: { perPage: number|null }, texts: Map<string, string>, css: string }} */
export function parseRules(raw) {
  const ok = isObject(raw) && raw.format === RULES_FORMAT;
  const src = ok ? raw : {};
  return { search: searchRules(src.search), facets: facetRules(src.facets), grid: gridRules(src.grid), texts: texts(src.texts), css: cssText(src.css) };
}

export const EMPTY_RULES = Object.freeze(parseRules(null));

/** Address of the rules file of this version, or null when the config names no (valid) version: then there are no rules. */
export function rulesUrl(feedsUrl, version) {
  if (typeof version !== 'string' || !/^[0-9a-f]{12}$/.test(version)) return null;
  return `${String(feedsUrl).replace(/\/+$/, '')}/${RULES_FILE}?v=${version}`;
}

/**
 * Loads and parses the rules: never rejects. No version, a failed request, a timeout or a file that is not JSON all give EMPTY_RULES
 * (the error goes to `report`, AD-21).
 * @param {{ feedsUrl: string, version?: string }} where
 * @param {{ fetch?: typeof fetch, timeoutMs?: number, report?: (e: unknown, ctx: object) => void }} [deps]
 */
export async function loadRules({ feedsUrl, version }, { fetch: get = globalThis.fetch, timeoutMs = 4000, report = () => {} } = {}) {
  const url = rulesUrl(feedsUrl, version);
  if (!url || typeof get !== 'function') return EMPTY_RULES;
  const controller = typeof AbortController === 'function' ? new AbortController() : null;
  const timer = setTimeout(() => controller?.abort(), timeoutMs);
  try {
    const response = await get(url, { credentials: 'same-origin', signal: controller?.signal });
    if (!response.ok) throw new Error(`rules.json: HTTP ${response.status}`);
    return parseRules(await response.json());
  } catch (error) {
    report(error, { stage: 'rules' });
    return EMPTY_RULES;
  } finally {
    clearTimeout(timer);
  }
}
