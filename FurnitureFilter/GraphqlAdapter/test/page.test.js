import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createClient } from '../src/client.js';
import { loadForPage, TOKEN_WARNING_DAYS } from '../src/page.js';
import { CATEGORY_BY_PATH_QUERY } from '../src/route.js';
import {
  CATEGORY_PRICE_RANGE_QUERY, CATEGORY_PRODUCTS_QUERY, CATEGORY_TOTAL_QUERY,
  SEARCH_PRICE_RANGE_QUERY, SEARCH_PRODUCTS_QUERY, SEARCH_TOTAL_QUERY,
} from '../src/query.js';

const KIND = new Map([
  [CATEGORY_BY_PATH_QUERY, 'route'], [CATEGORY_TOTAL_QUERY, 'categoryTotal'], [CATEGORY_PRODUCTS_QUERY, 'categoryPlain'],
  [CATEGORY_PRICE_RANGE_QUERY, 'categoryRange'], [SEARCH_TOTAL_QUERY, 'searchTotal'], [SEARCH_PRODUCTS_QUERY, 'searchPlain'],
  [SEARCH_PRICE_RANGE_QUERY, 'searchRange'],
]);

/**
 * A fake storefront. `categories`: { '/path': { id, name, count } } (the platform knows `/path/` and `/path` alike
 * unless `strictSlash`). Every category and search holds `count` products with spread prices.
 */
function storefront({ categories = {}, searchCount = 0, status = 200, message = 'Unauthorized' } = {}) {
  const stats = { byKind: {}, total: 0 };
  const catByPath = new Map(Object.entries(categories).map(([path, c]) => [path.replace(/\/+$/, ''), c]));
  const catById = new Map(Object.values(categories).map((c) => [c.id, c]));

  const product = (id, price, cat) => ({
    entityId: id, sku: `S${id}`, name: `Item ${id}`, path: `/item-${id}/`, brand: { entityId: 1, name: 'Acme' },
    defaultImage: { url: `https://cdn/${id}.jpg` },
    prices: { price: { value: price }, basePrice: { value: price }, salePrice: null, retailPrice: null },
    categories: { pageInfo: { hasNextPage: false }, edges: cat ? [{ node: { entityId: cat.id, name: cat.name, path: cat.path } }] : [] },
    customFields: { pageInfo: { hasNextPage: false }, edges: [{ node: { name: 'Color', value: id % 2 ? 'Red' : 'Blue' } }] },
    productOptions: { pageInfo: { hasNextPage: false }, edges: [] },
    variants: { pageInfo: { hasNextPage: false }, edges: [] },
  });
  const listing = (count, cat) => Array.from({ length: count }, (_, i) => ({ id: i + 1, price: 10 + (i * 37) % 900, cat }));

  const answer = (kind, v) => {
    if (kind === 'route') {
      const hit = catByPath.get(v.withoutSlash);
      return { site: { withSlash: { node: hit ? { __typename: 'Category', entityId: hit.id, name: hit.name } : null }, withoutSlash: { node: hit ? { __typename: 'Category', entityId: hit.id, name: hit.name } : null } } };
    }
    const isSearch = kind.startsWith('search');
    const cat = isSearch ? null : catById.get(v.categoryId);
    const items = isSearch ? listing(searchCount, null) : listing(cat ? cat.count : 0, cat && { ...cat, path: `/${cat.slug ?? cat.name.toLowerCase()}/` });
    const ranged = kind.endsWith('Range');
    const hits = ranged ? items.filter((p) => p.price >= (v.min ?? -Infinity) && p.price <= (v.max ?? Infinity)) : items;
    const start = v.cursor ? Number(v.cursor) : 0;
    const page = hits.slice(start, start + 50);
    const end = start + page.length;
    const isTotal = kind.endsWith('Total');
    return { site: { search: { searchProducts: { products: {
      pageInfo: { hasNextPage: end < hits.length, endCursor: end < hits.length ? String(end) : null },
      collectionInfo: { totalItems: hits.length },
      edges: (isTotal ? page.slice(0, 1) : page).map((p) => ({ node: product(p.id, p.price, p.cat) })),
    } } } } };
  };

  const fetchImpl = async (url, init) => {
    const { query, variables } = JSON.parse(init.body);
    const kind = KIND.get(query);
    stats.byKind[kind] = (stats.byKind[kind] ?? 0) + 1;
    stats.total++;
    if (status !== 200) return { ok: false, status, json: async () => ({ errors: [{ message }] }) };
    return { ok: true, status: 200, json: async () => ({ data: answer(kind, variables) }) };
  };
  return { stats, fetchImpl };
}

const memoryCache = () => {
  const data = new Map();
  return { data, async get(k) { return data.get(k) ?? null; }, async set(k, v) { data.set(k, structuredClone(v)); return true; } };
};
const memoryStorage = () => {
  const m = new Map();
  return { m, getItem: (k) => m.get(k) ?? null, setItem: (k, v) => m.set(k, v), removeItem: (k) => m.delete(k) };
};

function setup(store, config = {}, extra = {}) {
  const reports = [];
  const deps = {
    client: createClient({ token: 't', fetchImpl: store.fetchImpl }),
    cache: extra.cache ?? memoryCache(),
    storage: extra.storage ?? memoryStorage(),
    report: (error, context) => reports.push({ message: error.message, ...context }),
    now: extra.now,
  };
  const run = (page, more = {}) => loadForPage({ token: 't', page, ...config, ...more }, deps);
  return { run, reports, deps };
}

const BEDS = { '/bedroom/beds': { id: 7, name: 'Beds', count: 34 } };

test('small category: built from the platform, name from the route, sequential listing', async () => {
  const store = storefront({ categories: BEDS });
  const { run, reports } = setup(store);
  const r = await run({ pathname: '/bedroom/beds/' });
  assert.equal(r.kind, 'category');
  assert.equal(r.fromCache, false);
  assert.equal(r.feed.CategoryName, 'Beds');
  assert.equal(r.feed.ProductsView.length, 34);
  assert.equal(store.stats.byKind.categoryPlain, 1, 'one product request');
  assert.equal(store.stats.byKind.categoryRange, undefined, 'no price ranges for a small category');
  assert.deepEqual(reports, []);
});

test('both address spellings load the same category', async () => {
  for (const pathname of ['/bedroom/beds', '/bedroom/beds/']) {
    const r = await setup(storefront({ categories: BEDS })).run({ pathname });
    assert.equal(r.kind, 'category');
    assert.equal(r.feed.CategoryName, 'Beds');
  }
});

test('return visit: no request at all, same feed', async () => {
  const store = storefront({ categories: BEDS });
  const { run } = setup(store);
  const first = await run({ pathname: '/bedroom/beds' });
  const before = store.stats.total;
  const again = await run({ pathname: '/bedroom/beds/' });
  assert.equal(again.kind, 'category');
  assert.equal(again.fromCache, true);
  assert.equal(store.stats.total, before, 'the platform is not asked again');
  assert.deepEqual(again.feed, first.feed);
});

test('cache of another settings set is not reused', async () => {
  const store = storefront({ categories: BEDS });
  const { run } = setup(store);
  await run({ pathname: '/bedroom/beds' }, { adapterSettings: { filterList: ['Color'] } });
  const before = store.stats.total;
  const r = await run({ pathname: '/bedroom/beds' }, { adapterSettings: { filterList: ['Size'] } });
  assert.equal(r.fromCache, false);
  assert.ok(store.stats.total > before);
});

test('big category: loaded in parallel price ranges, complete', async () => {
  const store = storefront({ categories: { '/living-room': { id: 3, name: 'Living Room', count: 420 } } });
  const r = await setup(store).run({ pathname: '/living-room' });
  assert.equal(r.kind, 'category');
  assert.equal(r.feed.ProductsView.length, 420);
  assert.ok(store.stats.byKind.categoryRange > 1, 'ranges were used');
});

test('category above the guard is skipped with its size, not downloaded', async () => {
  const store = storefront({ categories: { '/living-room': { id: 3, name: 'Living Room', count: 420 } } });
  const r = await setup(store).run({ pathname: '/living-room' }, { maxProducts: 100 });
  assert.deepEqual([r.kind, r.reason, r.productCount], ['skip', 'too-large', 420]);
  assert.equal(store.stats.byKind.categoryRange, undefined);
  assert.equal(store.stats.byKind.categoryPlain, undefined);
});

test('not a category and the home page: skipped, page untouched', async () => {
  const store = storefront({ categories: BEDS });
  const { run, reports } = setup(store);
  assert.deepEqual([(await run({ pathname: '/about-us/' })).kind, (await run({ pathname: '/about-us/' })).reason], ['skip', 'not-category']);
  const before = store.stats.total;
  const home = await run({ pathname: '/' });
  assert.deepEqual([home.kind, home.reason], ['skip', 'not-category']);
  assert.equal(store.stats.total, before, 'the home page makes no request');
  assert.deepEqual(reports, []);
});

test('search page: built from platform search, cached for the next visit', async () => {
  const store = storefront({ searchCount: 60 });
  const { run } = setup(store);
  const r = await run({ pathname: '/search.php', searchTerm: ' king bed ' });
  assert.equal(r.kind, 'search');
  assert.equal(r.feed.ProductsView.length, 60);
  assert.equal(r.productCount, 60);
  assert.equal(store.stats.byKind.route, undefined, 'a search needs no category lookup');

  const before = store.stats.total;
  const again = await run({ pathname: '/search.php', searchTerm: 'KING BED' });
  assert.equal(again.fromCache, true);
  assert.equal(store.stats.total, before);
});

test('search above the limit: skipped', async () => {
  const store = storefront({ searchCount: 90 });
  const r = await setup(store).run({ pathname: '/search.php', searchTerm: 'a' }, { maxSearchProducts: 50 });
  assert.deepEqual([r.kind, r.reason, r.productCount], ['skip', 'too-large', 90]);
});

test('expired token: the platform refuses, result is an error and a report, nothing thrown', async () => {
  const store = storefront({ categories: BEDS, status: 401 });
  const { run, reports } = setup(store);
  const r = await run({ pathname: '/bedroom/beds' });
  assert.equal(r.kind, 'error');
  assert.match(r.error.message, /Unauthorized/);
  assert.equal(reports.length, 1);
  assert.deepEqual([reports[0].stage, reports[0].level], ['load', 'error']);
});

test('a failing cache or failing report never breaks loading', async () => {
  const store = storefront({ categories: BEDS });
  const brokenCache = { get: async () => { throw new Error('idb'); }, set: async () => { throw new Error('idb'); } };
  const r = await loadForPage({ token: 't', page: { pathname: '/bedroom/beds' } }, {
    client: createClient({ token: 't', fetchImpl: store.fetchImpl }), cache: brokenCache, storage: memoryStorage(),
    report: () => { throw new Error('reporting is down'); },
  });
  assert.equal(r.kind, 'category', 'the cache failing only means no cache');
  assert.equal(r.feed.ProductsView.length, 34);

  // a platform error with a reporter that throws is still just an error result
  const down = storefront({ categories: BEDS, status: 500, message: 'down' });
  const failed = await loadForPage({ token: 't', page: { pathname: '/bedroom/beds' } }, {
    client: createClient({ token: 't', fetchImpl: down.fetchImpl }), cache: memoryCache(), storage: memoryStorage(),
    report: () => { throw new Error('reporting is down'); },
  });
  assert.equal(failed.kind, 'error');
});

test('no token: skipped and reported', async () => {
  const reports = [];
  const r = await loadForPage({ page: { pathname: '/bedroom/beds' } }, { report: (e, c) => reports.push(c.stage) });
  assert.deepEqual([r.kind, r.reason], ['skip', 'no-token']);
  assert.deepEqual(reports, ['config']);
});

test('token warning: reported once inside 30 days, silent outside, still loads', async () => {
  const nowMs = Date.UTC(2026, 10, 10, 12);
  const unix = (days) => Math.floor((nowMs + days * 86400000) / 1000);
  const cases = [[29, true], [TOKEN_WARNING_DAYS, true], [31, false], [200, false]];
  for (const [days, warns] of cases) {
    const store = storefront({ categories: BEDS });
    const { run, reports } = setup(store, { tokenExpires: unix(days) }, { now: () => nowMs });
    const r = await run({ pathname: '/bedroom/beds' });
    assert.equal(r.kind, 'category', `${days} days left still loads`);
    const warnings = reports.filter((x) => x.stage === 'token');
    assert.equal(warnings.length, warns ? 1 : 0, `${days} days`);
    if (warns) assert.equal(warnings[0].level, 'warning');
  }
  const expired = setup(storefront({ categories: BEDS }), { tokenExpires: unix(-1) }, { now: () => nowMs });
  await expired.run({ pathname: '/bedroom/beds' });
  assert.match(expired.reports.find((x) => x.stage === 'token').message, /expired/);
});

test('a remembered category id that went empty is looked up again, once', async () => {
  const store = storefront({ categories: { '/bedroom/beds': { id: 8, name: 'Beds', count: 12 } } });
  const storage = memoryStorage();
  // an old visit remembered id 99, which no longer exists on the platform
  storage.setItem('orangeFilters.category:/bedroom/beds', JSON.stringify({ id: 99, name: 'Beds', productCount: 5 }));
  const { run } = setup(store, {}, { storage });
  const r = await run({ pathname: '/bedroom/beds' });
  assert.equal(r.kind, 'category');
  assert.equal(r.feed.ProductsView.length, 12);
  assert.equal(JSON.parse(storage.getItem('orangeFilters.category:/bedroom/beds')).id, 8, 'the entry was replaced');
});

test('a genuinely empty category stays empty, no endless retry', async () => {
  const store = storefront({ categories: { '/empty': { id: 5, name: 'Empty', count: 0 } } });
  const { run } = setup(store);
  const r = await run({ pathname: '/empty' });
  assert.equal(r.kind, 'category');
  assert.equal(r.feed.ProductsView.length, 0);
  assert.ok(store.stats.byKind.route <= 1);
});

test('elapsed time is reported', async () => {
  let t = 1000;
  const { run } = setup(storefront({ categories: BEDS }), {}, { now: () => (t += 5) });
  const r = await run({ pathname: '/bedroom/beds' });
  assert.ok(r.elapsedMs > 0);
});
