import { test } from 'node:test';
import assert from 'node:assert/strict';
import { warmCategories } from '../src/page.js';

const TREE = [
  { id: 1, name: 'Small', path: '/small/', productCount: 5 },
  { id: 2, name: 'Huge', path: '/huge/', productCount: 800 },
  { id: 3, name: 'Empty', path: '/empty/', productCount: 0 },
  { id: 4, name: 'Middle', path: '/Mid/Dle/', productCount: 120 },
];

function fakes({ cached = [], failOn = [], big = [] } = {}) {
  const loaded = [];
  const store = new Map(cached.map((k) => [k, { feed: { ProductsView: [] } }]));
  return {
    loaded,
    store,
    deps: {
      client: {
        loadCategoryTree: async () => TREE,
        loadCategory: async (category, settings, options) => {
          loaded.push({ name: category.name, path: category.path, options });
          if (failOn.includes(category.name)) throw new Error(`boom ${category.name}`);
          if (big.includes(category.name)) return { tooLarge: true, productCount: category.productCount };
          return { feed: { ProductsView: [{ ID: category.id }] } };
        },
      },
      cache: { get: async (k) => store.get(k) ?? null, set: async (k, v) => { store.set(k, v); return true; } },
      report: () => {},
    },
  };
}

const config = { token: 'tok' };

test('warm: biggest category first, empty ones never, each stored under the page cache key', async () => {
  const { deps, loaded, store } = fakes();
  const stats = await warmCategories(config, deps, { concurrency: 1 });
  assert.deepEqual(loaded.map((l) => l.name), ['Huge', 'Middle', 'Small']);
  assert.deepEqual(stats, { warmed: 3, cached: 0, failed: 0, skipped: 0, stopped: false });
  const keys = [...store.keys()];
  assert.ok(keys.every((k) => /^category:orangeFilters\.category:\/[a-z/]+:[a-z0-9]+$/.test(k)), keys.join(' '));
  assert.ok(keys.some((k) => k.startsWith('category:orangeFilters.category:/mid/dle:')), 'the key is lower case without the trailing slash');
});

test('warm: plain paging with only the free rank pass, so a visit stays light on the store', async () => {
  const { deps, loaded } = fakes();
  await warmCategories(config, deps);
  assert.ok(loaded.every((l) => l.options.parallel === false && l.options.ranks === 'featured'));
  assert.ok(loaded.every((l) => l.path.endsWith('/') && l.path === l.path.toLowerCase()));
});

test('warm: what is already cached is not loaded again', async () => {
  const first = fakes();
  await warmCategories(config, first.deps, { concurrency: 1 });
  const second = fakes({ cached: [...first.store.keys()] });
  const stats = await warmCategories(config, second.deps, { concurrency: 1 });
  assert.equal(second.loaded.length, 0);
  assert.equal(stats.cached, 3);
});

test('warm: a failing category does not stop the others; three failures in a row do', async () => {
  const some = fakes({ failOn: ['Huge'] });
  const stats = await warmCategories(config, some.deps, { concurrency: 1 });
  assert.equal(stats.failed, 1);
  assert.equal(stats.warmed, 2);

  const all = fakes({ failOn: ['Huge', 'Middle', 'Small'] });
  const stopped = await warmCategories(config, all.deps, { concurrency: 1 });
  assert.equal(stopped.failed, 3);
  assert.equal(stopped.stopped, false); // nothing was left to skip: the queue ended with the third failure
});

test('warm: stops when asked, loads no more after that', async () => {
  const { deps, loaded } = fakes();
  let calls = 0;
  const stats = await warmCategories(config, deps, { concurrency: 1, shouldStop: () => calls++ >= 1 });
  assert.equal(loaded.length, 1);
  assert.equal(stats.stopped, true);
});

test('warm: a category above the size guard is skipped, not stored', async () => {
  const { deps, store } = fakes({ big: ['Huge'] });
  const stats = await warmCategories(config, deps, { concurrency: 1 });
  assert.equal(stats.skipped, 1);
  assert.ok(![...store.keys()].some((k) => k.startsWith('category:orangeFilters.category:/huge:')));
});

test('warm: no token, a broken tree or a broken cache never throw', async () => {
  assert.equal((await warmCategories({}, {})).warmed, 0);
  const broken = { client: { loadCategoryTree: async () => { throw new Error('down'); } }, cache: { get: async () => null, set: async () => true }, report: () => {} };
  const brokenStats = await warmCategories(config, broken);
  assert.equal(brokenStats.warmed, 0);
  assert.equal(brokenStats.stopped, true, 'a failed category list is an unfinished warm-up, never a finished one');
  assert.equal(brokenStats.failed, 1);
  const noCache = { ...fakes().deps, cache: { get: async () => { throw new Error('idb'); }, set: async () => { throw new Error('idb'); } } };
  assert.equal((await warmCategories(config, noCache)).warmed, 3);
});

test('warm: the parallel option reaches the loader (default is plain paging)', async () => {
  const fast = fakes();
  await warmCategories(config, fast.deps, { parallel: true });
  assert.ok(fast.loaded.every((l) => l.options.parallel === true));
});

test('warm: with feedsUrl a category comes from its file, GraphQL only for the ones without', async () => {
  const { deps, loaded, store } = fakes();
  const asked = [];
  const wanted = { signature: null };
  // the first call tells us the signature the warm-up computes, by refusing; then we answer for real
  await warmCategories({ token: 'tok', feedsUrl: 'https://s.example/feeds' }, { ...deps, feedFetch: async (url) => { asked.push(url); return { ok: false }; } }, { concurrency: 1 });
  assert.equal(loaded.length, 3, 'no files: all three through GraphQL');
  const key = [...store.keys()][0];
  wanted.signature = key.split(':').pop();

  const second = fakes();
  const feed = { ProductsView: [{ ID: 1 }] };
  const files = new Map([
    ['huge.json', { format: 1, generatedAt: Date.now(), signature: wanted.signature, category: { id: 2 }, feed }],
    ['mid__dle.json', { format: 1, generatedAt: Date.now(), signature: wanted.signature, category: { id: 4 }, feed }],
  ]);
  const feedFetch = async (url) => { const f = files.get(url.split('/').pop()); return f ? { ok: true, json: async () => f } : { ok: false }; };
  const stats = await warmCategories({ token: 'tok', feedsUrl: 'https://s.example/feeds' }, { ...second.deps, feedFetch }, { concurrency: 1 });
  assert.deepEqual(second.loaded.map((l) => l.name), ['Small'], 'only the category without a file used GraphQL');
  assert.equal(stats.warmed, 3);
  assert.equal(stats.fromFile, 2);
  assert.equal(second.store.size, 3);
});
