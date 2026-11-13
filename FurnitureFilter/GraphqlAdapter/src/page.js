import { createClient } from './client.js';
import { createFeedCache } from './cache.js';
import { cacheKey, forgetCategory, pathVariants, resolveCategory } from './route.js';
import { fetchFeedFile } from './feedfile.js';

/** The client warns this long before the Storefront token runs out (the app renews it whenever a merchant opens it). */
export const TOKEN_WARNING_DAYS = 30;

/**
 * Feeds are built in the browser now, so there is no "too big, use the file" fallback: big categories load in
 * parallel price ranges. This is only a guard against a runaway catalog.
 */
export const DEFAULT_MAX_CATEGORY_PRODUCTS = 5000;

// Small stable fingerprint: a feed built with other facet settings must not come out of the cache.
function fingerprint(value) {
  const text = JSON.stringify(value ?? {});
  let hash = 5381;
  for (let i = 0; i < text.length; i++) hash = ((hash * 33) ^ text.charCodeAt(i)) >>> 0;
  return hash.toString(36);
}

/** The feed settings a page uses by default plus the given overrides, and the signature of the pair. */
export function feedSettings(adapterSettings) {
  // Product options (Size, ...) become facets by default, as the generator did for stores without a facet whitelist;
  // the adapter itself still leaves them out when a whitelist is given.
  const settings = { includeOptions: true, ...(adapterSettings ?? {}) };
  return { settings, signature: fingerprint(settings) };
}

/**
 * Everything the page needs for its filters, in one call. Never throws and never touches the page: the result tells
 * the caller what to do, and any failure becomes `{ kind: 'error' }` plus a report, so the theme stays as it was.
 *
 * @param {object} config
 * @param {string} config.token                 Storefront token
 * @param {number} [config.tokenExpires]        unix seconds
 * @param {string} [config.endpoint]            '/graphql' on a storefront
 * @param {{pathname:string, searchTerm?:string}} config.page
 * @param {object} [config.adapterSettings]     facet whitelist and other feed settings, passed to the adapter
 * @param {number} [config.maxProducts]         category size guard
 * @param {number} [config.maxSearchProducts]
 * @param {string} [config.feedsUrl]            folder of published feed files; without it the files are not tried
 * @param {number} [config.feedsMaxAgeMs]       oldest accepted file (default 24 hours)
 * @param {object} [deps]                       injectable for tests: client, cache, storage, report, now, fetchImpl
 * @returns {Promise<
 *   {kind:'category'|'search', feed:object, fromCache:boolean, elapsedMs:number, category?:object, productCount?:number}
 *   | {kind:'skip', reason:'no-token'|'not-category'|'too-large', elapsedMs:number, productCount?:number}
 *   | {kind:'error', error:Error, elapsedMs:number}>}
 */
export async function loadForPage(config, deps = {}) {
  const now = deps.now ?? Date.now;
  const started = now();
  const elapsed = () => now() - started;
  const report = (error, context) => {
    try { (deps.report ?? ((e, c) => console.warn('[orange-filters]', c?.stage ?? '', e?.message ?? e)))(error, context); } catch { /* reporting must not break the page */ }
  };

  try {
    warnAboutTokenExpiry(config?.tokenExpires, now(), report);

    if (!config?.token) {
      report(new Error('no Storefront token in the filter configuration'), { stage: 'config', level: 'error' });
      return { kind: 'skip', reason: 'no-token', elapsedMs: elapsed() };
    }

    const { client, cache, settings, signature } = prepare(config, deps);
    const term = String(config.page?.searchTerm ?? '').trim();

    const result = term
      ? await loadSearchPage({ client, cache, term, settings, signature, config })
      : await loadCategoryPage({ client, cache, settings, signature, config, storage: deps.storage, feedFetch: deps.feedFetch, now });
    return { ...result, elapsedMs: elapsed() };
  } catch (error) {
    report(error, { stage: 'load', level: 'error' });
    return { kind: 'error', error, elapsedMs: elapsed() };
  }
}

/** Client, failure-proof cache and feed settings: the same for loading a page and for warming the cache. */
function prepare(config, deps) {
  const client = deps.client ?? createClient({ endpoint: config.endpoint, token: config.token, fetchImpl: deps.fetchImpl });
  // A cache that fails is a cache that is not there: loading goes on without it.
  const rawCache = deps.cache ?? createFeedCache();
  const cache = {
    get: async (key) => { try { return await rawCache.get(key); } catch { return null; } },
    set: async (key, value) => { try { return await rawCache.set(key, value); } catch { return false; } },
  };
  return { client, cache, ...feedSettings(config.adapterSettings) };
}

/**
 * Fills the cache with every category of the store, biggest first, so the shopper's next click is instant.
 * Meant for idle time: few requests at once (each category is paged one request after another), nothing that is
 * already cached is loaded again, and it stops by itself after repeated failures or when `shouldStop()` says so.
 * Never throws and never touches the page.
 *
 * @param {object} config                same as loadForPage (token, endpoint, adapterSettings, maxProducts)
 * @param {object} [deps]                client, cache, fetchImpl, report, as in loadForPage
 * @param {object} [options]
 * @param {number} [options.concurrency]  categories loaded at the same time (default 3)
 * @param {boolean} [options.parallel]    load a big category in price ranges at once: finishes in ~2 s instead of one
 *                                        request after another (~15 s for 800 products), so a shopper moving on to the
 *                                        next page loses less; costs a short burst of requests
 * @param {() => boolean} [options.shouldStop]
 * @returns {Promise<{ warmed: number, cached: number, failed: number, skipped: number, stopped: boolean, fromFile?: number }>}
 */
export async function warmCategories(config, deps = {}, { concurrency = 3, shouldStop = () => false, parallel = false } = {}) {
  const stats = { warmed: 0, cached: 0, failed: 0, skipped: 0, stopped: false };
  if (!config?.token) return stats;
  try {
    const { client, cache, settings, signature } = prepare(config, deps);
    const maxProducts = config.maxProducts ?? DEFAULT_MAX_CATEGORY_PRODUCTS;
    const tree = await client.loadCategoryTree();
    const queue = tree.filter((c) => c.productCount > 0).sort((a, b) => b.productCount - a.productCount);
    let failures = 0;

    const worker = async () => {
      while (queue.length > 0) {
        if (shouldStop() || failures >= 3) { stats.stopped = true; return; }
        const node = queue.shift();
        const variants = pathVariants(node.path);
        const key = cacheKey(node.path);
        if (!variants || !key) { stats.skipped++; continue; }
        const feedKey = `category:${key}:${signature}`;
        try {
          if ((await cache.get(feedKey))?.feed) { stats.cached++; continue; }
          // a published file is one small request; GraphQL only when there is none
          if (config.feedsUrl) {
            const file = await fetchFeedFile(config.feedsUrl, node.path, { signature, fetchImpl: deps.feedFetch, now: deps.now, maxAgeMs: config.feedsMaxAgeMs });
            if (file) {
              await cache.set(feedKey, { feed: file.feed, category: file.category });
              stats.warmed++;
              stats.fromFile = (stats.fromFile ?? 0) + 1;
              failures = 0;
              continue;
            }
          }
          const category = { id: node.id, name: node.name, path: variants.withSlash.toLowerCase(), productCount: node.productCount };
          const loaded = await client.loadCategory(category, settings, { maxProducts, parallel, ranks: 'featured' });
          if (loaded.tooLarge) { stats.skipped++; continue; }
          await cache.set(feedKey, { feed: loaded.feed, category });
          stats.warmed++;
          failures = 0;
        } catch (error) {
          failures++;
          stats.failed++;
          try { (deps.report ?? (() => {}))(error, { stage: 'warm', level: 'warning' }); } catch { /* reporting must not break warming */ }
        }
      }
    };
    await Promise.all(Array.from({ length: Math.max(1, concurrency) }, worker));
  } catch (error) {
    // the category list itself failed (or the page went away): nothing was warmed, and it must not count as done
    stats.failed++;
    stats.stopped = true;
    try { (deps.report ?? (() => {}))(error, { stage: 'warm', level: 'warning' }); } catch { /* nothing to do */ }
  }
  return stats;
}

function warnAboutTokenExpiry(tokenExpires, nowMs, report) {
  if (!Number.isFinite(tokenExpires)) return;
  const daysLeft = (tokenExpires * 1000 - nowMs) / 86400000;
  if (daysLeft > TOKEN_WARNING_DAYS) return;
  const message = daysLeft <= 0
    ? 'the Storefront token has expired: the merchant must open the filter app to renew it'
    : `the Storefront token expires in ${Math.ceil(daysLeft)} days: the merchant must open the filter app to renew it`;
  report(new Error(message), { stage: 'token', level: 'warning' });
}

async function loadCategoryPage({ client, cache, settings, signature, config, storage, feedFetch, now }) {
  const variants = pathVariants(config.page?.pathname);
  const key = cacheKey(config.page?.pathname);
  if (!variants || !key) return { kind: 'skip', reason: 'not-category' };
  const feedKey = `category:${key}:${signature}`;

  const cached = await cache.get(feedKey);
  if (cached?.feed) return { kind: 'category', feed: cached.feed, category: cached.category, fromCache: true };

  // A published file is the fastest first visit: one request. Not there, old or for other settings: GraphQL below.
  if (config.feedsUrl) {
    const file = await fetchFeedFile(config.feedsUrl, config.page.pathname, { signature, fetchImpl: feedFetch, now, maxAgeMs: config.feedsMaxAgeMs });
    if (file) {
      await cache.set(feedKey, { feed: file.feed, category: file.category });
      return { kind: 'category', feed: file.feed, category: file.category, fromCache: false, fromFile: true };
    }
  }

  const maxProducts = config.maxProducts ?? DEFAULT_MAX_CATEGORY_PRODUCTS;
  // A remembered address can outlive its category (deleted, replaced): an empty answer for a remembered id means
  // "look the address up again", once. A real empty category stays empty after that.
  for (let attempt = 0; attempt < 2; attempt++) {
    const found = await resolveCategory(client.request, config.page.pathname, { storage, refresh: attempt > 0 });
    if (!found) return { kind: 'skip', reason: 'not-category' };

    const category = { id: found.id, name: found.name, path: variants.withSlash.toLowerCase(), productCount: found.productCount };
    const loaded = await client.loadCategory(category, settings, { maxProducts, parallel: true, ranks: 'featured' });
    if (loaded.tooLarge) return { kind: 'skip', reason: 'too-large', productCount: loaded.productCount };

    if (loaded.feed.ProductsView.length === 0 && found.fromCache && attempt === 0) {
      forgetCategory(config.page.pathname, storage);
      continue;
    }

    await cache.set(feedKey, { feed: loaded.feed, category });
    return { kind: 'category', feed: loaded.feed, category, fromCache: false };
  }
  return { kind: 'skip', reason: 'not-category' };
}

async function loadSearchPage({ client, cache, term, settings, signature, config }) {
  const feedKey = `search:${term.toLowerCase()}:${signature}`;
  const cached = await cache.get(feedKey);
  if (cached?.feed) return { kind: 'search', feed: cached.feed, productCount: cached.productCount, fromCache: true };

  const loaded = await client.loadSearch(term, settings, config.maxSearchProducts ? { maxProducts: config.maxSearchProducts } : {});
  if (loaded.tooLarge) return { kind: 'skip', reason: 'too-large', productCount: loaded.productCount };

  await cache.set(feedKey, { feed: loaded.feed, productCount: loaded.productCount });
  return { kind: 'search', feed: loaded.feed, productCount: loaded.productCount, fromCache: false };
}
