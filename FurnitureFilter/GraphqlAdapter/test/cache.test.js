import { test } from 'node:test';
import assert from 'node:assert/strict';
import { DEFAULT_TTL_MS, FEED_FORMAT_VERSION, createFeedCache } from '../src/cache.js';

/**
 * A small in-memory IndexedDB: enough of open / upgrade / transaction / get / put / delete for the cache.
 * `mode` 'hang' never answers (some private modes), 'fail' errors on open, 'blocked' fires onblocked.
 */
function fakeIndexedDB({ mode = 'ok', failTransactions = false } = {}) {
  const stores = new Map();
  const log = { opens: 0, transactions: 0 };
  const later = (fn) => setTimeout(fn, 0);

  const factory = {
    stores, log,
    open() {
      log.opens++;
      const request = {};
      later(() => {
        if (mode === 'hang') return;
        if (mode === 'fail') { request.error = new Error('SecurityError'); request.onerror?.(); return; }
        if (mode === 'blocked') { request.onblocked?.(); return; }
        const db = {
          objectStoreNames: { contains: (n) => stores.has(n) },
          createObjectStore: (n) => stores.set(n, new Map()),
          transaction(name) {
            log.transactions++;
            const tx = {};
            tx.objectStore = () => {
              const data = stores.get(name);
              const done = (request2, result) => later(() => {
                if (failTransactions) { tx.error = new Error('QuotaExceededError'); tx.onerror?.(); return; }
                request2.result = result;
                tx.oncomplete?.();
              });
              return {
                get(key) { const r = {}; done(r, data.get(key) === undefined ? undefined : structuredClone(data.get(key))); return r; },
                put(value, key) { const r = {}; if (!failTransactions) data.set(key, structuredClone(value)); done(r, key); return r; },
                delete(key) { const r = {}; data.delete(key); done(r, undefined); return r; },
              };
            };
            return tx;
          },
        };
        request.result = db;
        if (!stores.has('feeds')) request.onupgradeneeded?.();
        request.onsuccess?.();
      });
      return request;
    },
  };
  return factory;
}

const feed = { CategoryName: 'Sofas', ProductsView: [{ ID: 1 }] };

test('hit: a stored feed comes back unchanged', async () => {
  const cache = createFeedCache({ indexedDB: fakeIndexedDB() });
  assert.equal(await cache.get('/sofas'), null, 'empty cache');
  assert.equal(await cache.set('/sofas', feed), true);
  assert.deepEqual(await cache.get('/sofas'), feed);
  assert.equal(await cache.get('/other'), null, 'other keys are separate');
});

test('expiry: used for under 24 hours, gone at 24', async () => {
  let t = 1_000_000;
  const idb = fakeIndexedDB();
  const cache = createFeedCache({ indexedDB: idb, now: () => t });
  await cache.set('/sofas', feed);

  t += 10 * 60 * 1000;
  assert.deepEqual(await cache.get('/sofas'), feed, '10 minutes later');
  t += 23 * 3600 * 1000 + 49 * 60 * 1000 + 59 * 1000;
  assert.deepEqual(await cache.get('/sofas'), feed, '23 h 59 min 59 s after storing');
  t += 1000;
  assert.equal(await cache.get('/sofas'), null, 'exactly 24 hours');
  assert.equal(idb.stores.get('feeds').has('/sofas'), false, 'the expired entry is removed');
});

test('the lifetime can be shortened but never exceeds 24 hours', async () => {
  assert.equal(createFeedCache({ indexedDB: fakeIndexedDB() }).ttlMs, DEFAULT_TTL_MS);
  assert.equal(createFeedCache({ indexedDB: fakeIndexedDB(), ttlMs: 5 * DEFAULT_TTL_MS }).ttlMs, DEFAULT_TTL_MS);
  let t = 0;
  const cache = createFeedCache({ indexedDB: fakeIndexedDB(), now: () => t, ttlMs: 1000 });
  await cache.set('k', feed);
  t = 999;
  assert.deepEqual(await cache.get('k'), feed);
  t = 1000;
  assert.equal(await cache.get('k'), null);
});

test('format version: entries of another version are ignored and removed', async () => {
  const idb = fakeIndexedDB();
  await createFeedCache({ indexedDB: idb, version: 1 }).set('/sofas', feed);

  const newer = createFeedCache({ indexedDB: idb, version: 2 });
  assert.equal(await newer.get('/sofas'), null);
  assert.equal(idb.stores.get('feeds').has('/sofas'), false);
  assert.equal(FEED_FORMAT_VERSION, 1);
});

test('a clock set back does not keep an entry alive', async () => {
  let t = 5_000_000;
  const cache = createFeedCache({ indexedDB: fakeIndexedDB(), now: () => t });
  await cache.set('k', feed);
  t = 1_000_000;
  assert.equal(await cache.get('k'), null);
});

test('no IndexedDB at all: no cache, no errors', async () => {
  const cache = createFeedCache({ indexedDB: undefined });
  assert.equal(await cache.set('k', feed), false);
  assert.equal(await cache.get('k'), null);
  await assert.doesNotReject(cache.clear('k'));
});

test('IndexedDB that refuses to open: no cache, no errors, no retry storm', async () => {
  for (const mode of ['fail', 'blocked']) {
    const idb = fakeIndexedDB({ mode });
    const cache = createFeedCache({ indexedDB: idb, timeoutMs: 200 });
    assert.equal(await cache.set('k', feed), false, mode);
    assert.equal(await cache.get('k'), null, mode);
    assert.equal(idb.log.opens, 1, `${mode}: opened once, then given up`);
  }
});

test('IndexedDB that never answers: gives up after the timeout instead of hanging', async () => {
  const cache = createFeedCache({ indexedDB: fakeIndexedDB({ mode: 'hang' }), timeoutMs: 50 });
  const started = Date.now();
  assert.equal(await cache.get('k'), null);
  assert.equal(await cache.set('k', feed), false);
  assert.ok(Date.now() - started < 1000);
});

test('open() throwing synchronously is contained', async () => {
  const cache = createFeedCache({ indexedDB: { open() { throw new Error('SecurityError'); } } });
  assert.equal(await cache.get('k'), null);
  assert.equal(await cache.set('k', feed), false);
});

test('storage full: set reports false, get still works', async () => {
  const idb = fakeIndexedDB({ failTransactions: true });
  const cache = createFeedCache({ indexedDB: idb, timeoutMs: 200 });
  assert.equal(await cache.set('k', feed), false);
  assert.equal(await cache.get('k'), null);
});

test('a damaged entry is not trusted', async () => {
  const idb = fakeIndexedDB();
  const cache = createFeedCache({ indexedDB: idb });
  await cache.set('seed', feed);
  idb.stores.get('feeds').set('junk', 'not an object');
  idb.stores.get('feeds').set('empty', { version: FEED_FORMAT_VERSION, storedAt: Date.now() });
  assert.equal(await cache.get('junk'), null);
  assert.equal(await cache.get('empty'), null);
});

test('clear removes one entry', async () => {
  const cache = createFeedCache({ indexedDB: fakeIndexedDB() });
  await cache.set('a', feed);
  await cache.set('b', feed);
  await cache.clear('a');
  assert.equal(await cache.get('a'), null);
  assert.deepEqual(await cache.get('b'), feed);
});
