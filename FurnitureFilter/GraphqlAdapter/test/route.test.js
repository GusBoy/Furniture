import { test } from 'node:test';
import assert from 'node:assert/strict';
import { CATEGORY_BY_PATH_QUERY, cacheKey, forgetCategory, pathVariants, resolveCategory } from '../src/route.js';
import { CATEGORY_TOTAL_QUERY } from '../src/query.js';
import { GraphqlError } from '../src/client.js';

/** Fake platform: knows routes by exact path (the way the real one distinguishes a trailing slash). */
function platform({ routes = {}, totals = {}, fail = null } = {}) {
  const calls = [];
  const request = async (query, variables) => {
    calls.push({ query, variables });
    if (fail) throw fail;
    if (query === CATEGORY_BY_PATH_QUERY) {
      const pick = (path) => (routes[path] ? { node: routes[path] } : { node: null });
      return { data: null, site: { withSlash: pick(variables.withSlash), withoutSlash: pick(variables.withoutSlash) } };
    }
    if (query === CATEGORY_TOTAL_QUERY) {
      return { site: { search: { searchProducts: { products: { collectionInfo: { totalItems: totals[variables.categoryId] ?? 0 } } } } } };
    }
    throw new Error('unexpected query');
  };
  return { calls, request };
}

const memoryStorage = () => {
  const data = new Map();
  return { data, getItem: (k) => (data.has(k) ? data.get(k) : null), setItem: (k, v) => data.set(k, v), removeItem: (k) => data.delete(k) };
};
const blockedStorage = () => ({
  getItem() { throw new Error('SecurityError'); },
  setItem() { throw new Error('QuotaExceededError'); },
  removeItem() { throw new Error('SecurityError'); },
});

const beds = { __typename: 'Category', entityId: 42, name: 'Beds' };

test('pathVariants: both spellings from either address, query and fragment ignored', () => {
  assert.deepEqual(pathVariants('/bedroom/beds'), { withoutSlash: '/bedroom/beds', withSlash: '/bedroom/beds/' });
  assert.deepEqual(pathVariants('/bedroom/beds/'), { withoutSlash: '/bedroom/beds', withSlash: '/bedroom/beds/' });
  assert.deepEqual(pathVariants('/bedroom/beds/?sort=price#top'), { withoutSlash: '/bedroom/beds', withSlash: '/bedroom/beds/' });
  assert.deepEqual(pathVariants('bedroom'), { withoutSlash: '/bedroom', withSlash: '/bedroom/' });
  assert.equal(pathVariants('/'), null);
  assert.equal(pathVariants(''), null);
});

test('one request with both aliases finds the category whichever spelling the platform knows', async () => {
  for (const known of ['/bedroom/beds', '/bedroom/beds/']) {
    for (const address of ['/bedroom/beds', '/bedroom/beds/']) {
      const p = platform({ routes: { [known]: beds }, totals: { 42: 120 } });
      const found = await resolveCategory(p.request, address);
      assert.deepEqual(found, { id: 42, name: 'Beds', productCount: 120, fromCache: false }, `${address} against platform path ${known}`);
      assert.equal(p.calls.filter((c) => c.query === CATEGORY_BY_PATH_QUERY).length, 1, 'a single id lookup');
    }
  }
});

test('the id lookup sends both spellings as variables', async () => {
  const p = platform({ routes: { '/a/': beds } });
  await resolveCategory(p.request, '/a');
  assert.deepEqual(p.calls[0].variables, { withSlash: '/a/', withoutSlash: '/a' });
  assert.match(CATEGORY_BY_PATH_QUERY, /route\(path: \$withSlash\)/);
  assert.match(CATEGORY_BY_PATH_QUERY, /route\(path: \$withoutSlash\)/);
});

test('productCount is the platform total, requested for the found category', async () => {
  const p = platform({ routes: { '/sets': beds }, totals: { 42: 297 } });
  const found = await resolveCategory(p.request, '/sets');
  assert.equal(found.productCount, 297);
  assert.deepEqual(p.calls[1].variables, { categoryId: 42 });
});

test('second visit: no request at all, from either spelling', async () => {
  const storage = memoryStorage();
  const p = platform({ routes: { '/bedroom/beds': beds }, totals: { 42: 120 } });
  await resolveCategory(p.request, '/bedroom/beds', { storage });
  const callsAfterFirst = p.calls.length;

  const again = await resolveCategory(p.request, '/bedroom/beds/', { storage });
  assert.deepEqual(again, { id: 42, name: 'Beds', productCount: 120, fromCache: true });
  assert.equal(p.calls.length, callsAfterFirst, 'no request on the second visit');
  assert.equal(storage.data.size, 1, 'one entry for both spellings');
});

test('letter case does not split the cache', () => {
  assert.equal(cacheKey('/Bedroom/Beds/'), cacheKey('/bedroom/beds'));
  assert.equal(cacheKey('/'), null);
});

test('refresh: asks the platform again and overwrites the entry', async () => {
  const storage = memoryStorage();
  const p = platform({ routes: { '/x': beds }, totals: { 42: 10 } });
  await resolveCategory(p.request, '/x', { storage });
  const found = await resolveCategory(p.request, '/x', { storage, refresh: true });
  assert.equal(found.fromCache, false);
  assert.equal(p.calls.filter((c) => c.query === CATEGORY_BY_PATH_QUERY).length, 2);
});

test('not a category: null, nothing cached, a stale entry is removed', async () => {
  const storage = memoryStorage();
  const product = { __typename: 'Product', entityId: 9 };
  const p = platform({ routes: { '/p/': product } });
  assert.equal(await resolveCategory(p.request, '/p', { storage }), null);
  assert.equal(await resolveCategory(p.request, '/nothing-here', { storage }), null);
  assert.equal(storage.data.size, 0);
  assert.equal(p.calls.filter((c) => c.query === CATEGORY_TOTAL_QUERY).length, 0, 'no count request for a non-category');

  storage.setItem(cacheKey('/gone'), JSON.stringify({ id: 5, name: 'Gone', productCount: 3 }));
  assert.equal(await resolveCategory(p.request, '/gone', { storage, refresh: true }), null);
  assert.equal(storage.data.size, 0, 'a category that vanished is forgotten');
});

test('forgetCategory removes the entry and tolerates a missing or blocked storage', () => {
  const storage = memoryStorage();
  storage.setItem(cacheKey('/a'), JSON.stringify({ id: 1, name: 'A' }));
  forgetCategory('/a/', storage);
  assert.equal(storage.data.size, 0);
  assert.doesNotThrow(() => forgetCategory('/a', undefined));
  assert.doesNotThrow(() => forgetCategory('/a', blockedStorage()));
  assert.doesNotThrow(() => forgetCategory('/', storage));
});

test('home page is never looked up', async () => {
  const p = platform();
  assert.equal(await resolveCategory(p.request, '/'), null);
  assert.equal(p.calls.length, 0);
});

test('blocked storage: still resolves, every time from the platform', async () => {
  const storage = blockedStorage();
  const p = platform({ routes: { '/bedroom/beds': beds }, totals: { 42: 120 } });
  const first = await resolveCategory(p.request, '/bedroom/beds', { storage });
  const second = await resolveCategory(p.request, '/bedroom/beds', { storage });
  assert.deepEqual([first.id, second.id, first.fromCache, second.fromCache], [42, 42, false, false]);
  assert.equal(p.calls.filter((c) => c.query === CATEGORY_BY_PATH_QUERY).length, 2);
});

test('no storage at all works too', async () => {
  const p = platform({ routes: { '/a': beds } });
  assert.equal((await resolveCategory(p.request, '/a')).id, 42);
});

test('a damaged cache entry is ignored, not trusted', async () => {
  const storage = memoryStorage();
  storage.setItem(cacheKey('/a'), '{not json');
  const p = platform({ routes: { '/a': beds, '/b': beds }, totals: { 42: 7 } });
  const found = await resolveCategory(p.request, '/a', { storage });
  assert.deepEqual(found, { id: 42, name: 'Beds', productCount: 7, fromCache: false });
  storage.setItem(cacheKey('/b'), JSON.stringify({ id: 'abc' }));
  assert.equal((await resolveCategory(p.request, '/b', { storage })).fromCache, false);
});

test('platform failures are thrown, never reported as "not a category"', async () => {
  const p = platform({ fail: new GraphqlError('graphql error: Unauthorized', { status: 401 }) });
  await assert.rejects(resolveCategory(p.request, '/bedroom/beds'), (e) => e instanceof GraphqlError && e.status === 401);
});
