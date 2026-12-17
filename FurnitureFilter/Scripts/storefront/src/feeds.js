// Where the storefront client gets its products: the files the server generator publishes (FurnitureFeed), nothing else.
//   feeds/index.json                  the table of contents: which build is current and which category files it has (always fetched, never cached)
//   feeds/<build>/<file>.json         one file per category page: { format, generatedAt, signature, category, feed }
//   feeds/<build>/all-products.json   every product once, for the search page: { format, generatedAt, signature, products }
//   feeds/<build>/suggest.json.gz     the same products, only the suggestions' fields, gzip (search/lightproducts.js); not in older builds
// No API, no token. Whatever is wrong (no index, no file for this page, a file in another format, no answer in time) the answer is
// `{ kind: 'skip', reason }` and the page stays as the theme made it. Nothing here throws.
import { createFeedCache } from '../../../GraphqlAdapter/src/cache.js';
import { feedFileName } from '../../../GraphqlAdapter/src/feedfile.js';
import { lightProducts } from './search/lightproducts.js';

export const FEEDS_FORMAT = 1;
export const FEEDS_TIMEOUT_MS = 4000;
export const INDEX_FILE = 'index.json';
export const ALL_PRODUCTS_FILE = 'all-products.json';
export const SUGGEST_FILE = 'suggest.json.gz';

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

/** A cache that fails is a cache that is not there. */
function safeCache(rawCache) {
  return {
    get: async (key) => { try { return await rawCache.get(key); } catch { return null; } },
    set: async (key, value) => { try { return await rawCache.set(key, value); } catch { return false; } },
  };
}

const fileKey = (build, file) => `feed:${build}:${file}`;

/**
 * The one loader behind loadFeeds and loadAllProducts: the table of contents (always fresh), then one file of the current build (from the
 * cache when it holds that build, else fetched and stored). Never throws.
 * @param {{ feedsUrl: string, file: string|null, all: boolean, index?: object }} request   `all`: the file is the file of all products;
 *   `index`: a table of contents already read (loadSuggestProducts falling back), so it is not asked again
 * @returns {Promise<{kind:'category'|'products', feed?:object, category?:object, products?:object[], categories:object[], fromCache:boolean,
 *   build:string, ageMs:number, elapsedMs:number} | {kind:'skip', reason:string, elapsedMs:number}>}
 */
async function loadData({ feedsUrl, file, all, index: knownIndex }, deps = {}) {
  const now = deps.now ?? Date.now;
  const started = now();
  const done = (result) => ({ ...result, elapsedMs: now() - started });
  if (!feedsUrl) return done({ kind: 'skip', reason: 'no-url' });

  const fetchImpl = deps.fetchImpl ?? globalThis.fetch;
  const timeoutMs = deps.timeoutMs ?? FEEDS_TIMEOUT_MS;
  const cache = safeCache(deps.cache ?? createFeedCache());
  const base = String(feedsUrl).replace(/\/+$/, '');
  const controller = typeof AbortController === 'function' ? new AbortController() : null;

  async function getJson(url, init = {}) {
    const response = await fetchImpl(url, { credentials: 'omit', signal: controller?.signal, ...init });
    if (!response.ok) return { missing: response.status === 404 };
    return { json: await response.json() };
  }

  async function run() {
    if (!file) return { kind: 'skip', reason: 'not-category' };

    // the table of contents says which build is current: always asked, never from the browser's cache
    const index = validIndex(knownIndex) ? knownIndex : (await getJson(`${base}/${INDEX_FILE}`, { cache: 'no-store' })).json;
    if (!validIndex(index)) return { kind: 'skip', reason: 'no-index' };

    if (!all && !index.categories.some((c) => c && c.file === file)) return { kind: 'skip', reason: 'no-file' };

    const key = fileKey(index.build, file);
    let entry = await cache.get(key);
    let fromCache = true;
    if (!entry || !(Array.isArray(entry.feed?.ProductsView) || Array.isArray(entry.products))) {
      fromCache = false;
      const answer = await getJson(`${base}/${encodeURIComponent(index.build)}/${file}`);
      if (answer.missing) return { kind: 'skip', reason: 'no-file' };
      const body = answer.json;
      if (!sameBuild(body, index)) return { kind: 'skip', reason: 'bad-file' };
      if (all ? !Array.isArray(body.products) : !Array.isArray(body.feed?.ProductsView)) return { kind: 'skip', reason: 'bad-file' };
      entry = all
        ? { products: body.products, generatedAt: body.generatedAt }
        : { feed: body.feed, category: body.category, generatedAt: body.generatedAt };
      await cache.set(key, entry);
    }

    // the age is for the console only: an old file is still used (cards and prices come from the theme)
    const ageMs = Number.isFinite(entry.generatedAt) ? now() - entry.generatedAt : 0;
    const categories = index.categories.filter((c) => c && typeof c === 'object');
    if (all) return { kind: 'products', products: entry.products, categories, fromCache, build: index.build, ageMs };
    return { kind: 'category', feed: entry.feed, category: entry.category, categories, fromCache, build: index.build, ageMs };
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
  const term = String(searchTerm ?? '').trim();
  const result = await loadData({ feedsUrl, file: term ? ALL_PRODUCTS_FILE : feedFileName(pathname), all: Boolean(term) }, deps);
  if (result.kind !== 'products') return result;
  return { kind: 'search', feed: { ProductsView: result.products }, categories: result.categories || [], searchTerm: term, fromCache: result.fromCache, build: result.build, ageMs: result.ageMs, elapsedMs: result.elapsedMs };
}

/**
 * Every product of the current build, without a page to go with it: what the suggestions under the theme's search box search in. The same
 * file and the same cache entry as the search page, so whichever comes first pays for the download.
 * @returns {Promise<{kind:'products', products:object[], categories:object[], build:string, fromCache:boolean, ageMs:number, elapsedMs:number}
 *   | {kind:'skip', reason:string, elapsedMs:number}>}
 *   `categories`: the entries of the table of contents ({ path, file, products, name? }); `name` is there from the generator that writes names
 */
export function loadAllProducts({ feedsUrl }, deps = {}) {
  return loadData({ feedsUrl, file: ALL_PRODUCTS_FILE, all: true }, deps);
}

/** The bytes of the light file as text: gzip (starts 1f 8b) is unpacked, anything else was already unpacked by the host and is read as is. */
export async function unpackText(buffer, Decompression = globalThis.DecompressionStream) {
  const bytes = new Uint8Array(buffer);
  if (bytes[0] === 0x1f && bytes[1] === 0x8b) {
    const stream = new Blob([bytes]).stream().pipeThrough(new Decompression('gzip'));
    return new Response(stream).text();
  }
  return new TextDecoder().decode(bytes);
}

/**
 * The products the suggestions search in, the lightest way there is (spec storefront-search-suggestions, "Suggestions read a light file
 * of the catalog"):
 *   1. the file of all products when the cache already holds it for the current build (the shopper has been on the search page);
 *   2. else the light file: from the cache (`feed:<build>:suggest.json.gz`, the products already restored) or fetched, unpacked and stored;
 *   3. else, when the build has no light file, it does not read, or the browser cannot unpack gzip: loadAllProducts, as before.
 * The light products have only the members the search and the panel read (search/lightproducts.js). Never throws.
 * @param {{ feedsUrl: string }} page
 * @param {object} [deps]   injectable for tests: fetchImpl, cache ({get, set}), now, timeoutMs, DecompressionStream (null: none)
 * @returns {Promise<{kind:'products', products:object[], categories:object[], build:string, fromCache:boolean, ageMs:number, elapsedMs:number,
 *   source:'light'|'all'} | {kind:'skip', reason:string, elapsedMs:number}>}
 */
export async function loadSuggestProducts({ feedsUrl }, deps = {}) {
  const now = deps.now ?? Date.now;
  const started = now();
  const done = (result) => ({ ...result, elapsedMs: now() - started });
  if (!feedsUrl) return done({ kind: 'skip', reason: 'no-url' });

  const fetchImpl = deps.fetchImpl ?? globalThis.fetch;
  const timeoutMs = deps.timeoutMs ?? FEEDS_TIMEOUT_MS;
  const rawCache = deps.cache ?? createFeedCache();
  const cache = safeCache(rawCache);
  const Decompression = 'DecompressionStream' in deps ? deps.DecompressionStream : globalThis.DecompressionStream;
  const base = String(feedsUrl).replace(/\/+$/, '');
  const controller = typeof AbortController === 'function' ? new AbortController() : null;
  const request = (url, init = {}) => fetchImpl(url, { credentials: 'omit', signal: controller?.signal, ...init });
  let index = null;

  // null: take the file of all products instead
  async function light() {
    const indexAnswer = await request(`${base}/${INDEX_FILE}`, { cache: 'no-store' });
    index = indexAnswer.ok ? await indexAnswer.json() : null;
    if (!validIndex(index)) return { kind: 'skip', reason: 'no-index' };
    const categories = index.categories.filter((c) => c && typeof c === 'object');
    const ageOf = (entry) => (Number.isFinite(entry.generatedAt) ? now() - entry.generatedAt : 0);

    const full = await cache.get(fileKey(index.build, ALL_PRODUCTS_FILE));
    if (full && Array.isArray(full.products)) {
      return { kind: 'products', products: full.products, categories, fromCache: true, build: index.build, ageMs: ageOf(full), source: 'all' };
    }
    const key = fileKey(index.build, SUGGEST_FILE);
    let entry = await cache.get(key);
    let fromCache = true;
    if (!entry || !Array.isArray(entry.products)) {
      if (typeof Decompression !== 'function') return null;
      fromCache = false;
      const answer = await request(`${base}/${encodeURIComponent(index.build)}/${SUGGEST_FILE}`);
      if (!answer.ok) return null;
      const body = JSON.parse(await unpackText(await answer.arrayBuffer(), Decompression));
      if (!sameBuild(body, index)) return null;
      entry = { products: lightProducts(body), generatedAt: body.generatedAt };
      await cache.set(key, entry);
    }
    return { kind: 'products', products: entry.products, categories, fromCache, build: index.build, ageMs: ageOf(entry), source: 'light' };
  }

  let timer;
  const deadline = new Promise((resolve) => {
    timer = setTimeout(() => { controller?.abort(); resolve({ kind: 'skip', reason: 'timeout' }); }, timeoutMs);
  });
  let result;
  try {
    result = await Promise.race([light().catch(() => null), deadline]);
  } finally {
    clearTimeout(timer);
  }
  if (result) return done(result);
  // the light way failed in time: the file of all products, with what is left of the time and the table of contents already read
  const all = await loadData({ feedsUrl, file: ALL_PRODUCTS_FILE, all: true, index },
    { ...deps, cache: rawCache, now, timeoutMs: Math.max(timeoutMs - (now() - started), 1) });
  return done(all.kind === 'products' ? { ...all, source: 'all' } : all);
}
