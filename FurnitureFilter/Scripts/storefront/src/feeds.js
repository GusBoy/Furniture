// Where the storefront client gets its products: the files the server generator publishes (FurnitureFeed), nothing else.
//   feeds/index.json                  the table of contents: which build is current and which category files it has (always fetched, never cached)
//   feeds/<build>/<file>.json         one file per category page: { format, generatedAt, signature, category, feed }
//   feeds/<build>/all-products.json   every product once, for the search page: { format, generatedAt, signature, products }
// No API, no token. Whatever is wrong (no index, no file for this page, a file in another format, no answer in time) the answer is
// `{ kind: 'skip', reason }` and the page stays as the theme made it. Nothing here throws.
import { createFeedCache } from '../../../GraphqlAdapter/src/cache.js';
import { feedFileName } from '../../../GraphqlAdapter/src/feedfile.js';

export const FEEDS_FORMAT = 1;
export const FEEDS_TIMEOUT_MS = 4000;
export const INDEX_FILE = 'index.json';
export const ALL_PRODUCTS_FILE = 'all-products.json';

const text = (value) => String(value ?? '').toLowerCase();

/**
 * The OLD search of the search page: the phrase, as a whole and ignoring letter case, is part of the name, the category address, the brand
 * or the SKU. An empty phrase matches everything. Entries without an ID are not products. The search page now uses src/search; this stays
 * as its fallback when that search fails (main.js) and as the baseline of tools/search-compare.mjs.
 */
export function searchProducts(products, phrase) {
  const q = text(phrase);
  return (Array.isArray(products) ? products : []).filter((p) => p && p.ID !== 0 && (
    text(p.Name).includes(q) || text(p.CategoryUrl).includes(q) || text(p.BrandName).includes(q) || text(p.Sku).includes(q)));
}

const validIndex = (index) => index && typeof index === 'object' && index.format === FEEDS_FORMAT
  && typeof index.build === 'string' && index.build !== '' && Array.isArray(index.categories);

const sameBuild = (file, index) => file && typeof file === 'object' && file.format === FEEDS_FORMAT && file.signature === index.signature;

/**
 * @param {object} page
 * @param {string} page.feedsUrl     folder of the published files (`feeds/`), from the page config
 * @param {string} page.pathname     `location.pathname`
 * @param {string} [page.searchTerm] the search phrase; a page with one is the search page
 * @param {object} [deps]            injectable for tests: fetchImpl, cache ({get, set}), now, timeoutMs
 * @returns {Promise<
 *   {kind:'category'|'search', feed:{ProductsView:object[]}, category?:object, searchTerm?:string, fromCache:boolean, build:string, ageMs:number,
 *    elapsedMs:number}
 *   On the search page `feed.ProductsView` is EVERY product of the file and `searchTerm` the trimmed phrase: picking and ordering the
 *   products is the job of src/search (main.js), not of the loader.
 *   | {kind:'skip', reason:'no-url'|'not-category'|'no-index'|'no-file'|'bad-file'|'timeout'|'error', elapsedMs:number}>}
 */
export async function loadFeeds({ feedsUrl, pathname, searchTerm }, deps = {}) {
  const now = deps.now ?? Date.now;
  const started = now();
  const done = (result) => ({ ...result, elapsedMs: now() - started });
  if (!feedsUrl) return done({ kind: 'skip', reason: 'no-url' });

  const fetchImpl = deps.fetchImpl ?? globalThis.fetch;
  const timeoutMs = deps.timeoutMs ?? FEEDS_TIMEOUT_MS;
  // A cache that fails is a cache that is not there.
  const rawCache = deps.cache ?? createFeedCache();
  const cache = {
    get: async (key) => { try { return await rawCache.get(key); } catch { return null; } },
    set: async (key, value) => { try { return await rawCache.set(key, value); } catch { return false; } },
  };
  const base = String(feedsUrl).replace(/\/+$/, '');
  const controller = typeof AbortController === 'function' ? new AbortController() : null;

  async function getJson(url, init = {}) {
    const response = await fetchImpl(url, { credentials: 'omit', signal: controller?.signal, ...init });
    if (!response.ok) return { missing: response.status === 404 };
    return { json: await response.json() };
  }

  async function run() {
    const term = String(searchTerm ?? '').trim();
    const file = term ? ALL_PRODUCTS_FILE : feedFileName(pathname);
    if (!file) return { kind: 'skip', reason: 'not-category' };

    // the table of contents says which build is current: always asked, never from the browser's cache
    const indexAnswer = await getJson(`${base}/${INDEX_FILE}`, { cache: 'no-store' });
    if (!validIndex(indexAnswer.json)) return { kind: 'skip', reason: 'no-index' };
    const index = indexAnswer.json;

    if (!term && !index.categories.some((c) => c && c.file === file)) return { kind: 'skip', reason: 'no-file' };

    const key = `feed:${index.build}:${file}`;
    let entry = await cache.get(key);
    let fromCache = true;
    if (!entry || !(Array.isArray(entry.feed?.ProductsView) || Array.isArray(entry.products))) {
      fromCache = false;
      const answer = await getJson(`${base}/${encodeURIComponent(index.build)}/${file}`);
      if (answer.missing) return { kind: 'skip', reason: 'no-file' };
      const body = answer.json;
      if (!sameBuild(body, index)) return { kind: 'skip', reason: 'bad-file' };
      if (term ? !Array.isArray(body.products) : !Array.isArray(body.feed?.ProductsView)) return { kind: 'skip', reason: 'bad-file' };
      entry = term
        ? { products: body.products, generatedAt: body.generatedAt }
        : { feed: body.feed, category: body.category, generatedAt: body.generatedAt };
      await cache.set(key, entry);
    }

    // the age is for the console only: an old file is still used (cards and prices come from the theme)
    const ageMs = Number.isFinite(entry.generatedAt) ? now() - entry.generatedAt : 0;
    if (term) return { kind: 'search', feed: { ProductsView: entry.products }, searchTerm: term, fromCache, build: index.build, ageMs };
    return { kind: 'category', feed: entry.feed, category: entry.category, fromCache, build: index.build, ageMs };
  }

  let timer;
  const deadline = new Promise((resolve) => {
    timer = setTimeout(() => { controller?.abort(); resolve({ kind: 'skip', reason: 'timeout' }); }, timeoutMs);
  });
  try {
    // whatever arrives after the deadline is dropped: the race is already decided
    return done(await Promise.race([run().catch(() => ({ kind: 'skip', reason: 'error' })), deadline]));
  } finally {
    clearTimeout(timer);
  }
}
