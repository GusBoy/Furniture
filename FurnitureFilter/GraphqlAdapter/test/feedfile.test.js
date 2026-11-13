import { test } from 'node:test';
import assert from 'node:assert/strict';
import { DEFAULT_FEED_MAX_AGE_MS, feedFileName, fetchFeedFile, readFeedFile, wrapFeedFile } from '../src/feedfile.js';
import { loadForPage } from '../src/page.js';

const NOW = 1_800_000_000_000;
const feed = { ProductsView: [{ ID: 1 }, { ID: 2 }], CustomFilds: [] };
const category = { id: 7, name: 'King', path: '/bedroom/king/', productCount: 2 };
const file = (over = {}) => ({ ...wrapFeedFile({ feed, category, signature: 'sig', now: NOW - 1000 }), ...over });
const ok = (body) => async () => ({ ok: true, json: async () => body });

test('file name: lower case, no slashes, same for both spellings, none for the home page', () => {
  assert.equal(feedFileName('/Bedroom/Bedroom-Sets/King/'), 'bedroom__bedroom-sets__king.json');
  assert.equal(feedFileName('/bedroom/bedroom-sets/king'), 'bedroom__bedroom-sets__king.json');
  assert.equal(feedFileName('/a b/c?x=1#y'), 'a%20b__c.json');
  assert.equal(feedFileName('/'), null);
});

test('read: a fresh file for the same settings is used', () => {
  assert.deepEqual(readFeedFile(file(), { signature: 'sig', now: NOW }), { feed, category });
});

test('read: other settings, other format, too old, from the future, broken: all refused', () => {
  const r = (f, extra = {}) => readFeedFile(f, { signature: 'sig', now: NOW, ...extra });
  assert.equal(r(file({ signature: 'other' })), null);
  assert.equal(r(file({ format: 99 })), null);
  assert.equal(r(file({ generatedAt: NOW - DEFAULT_FEED_MAX_AGE_MS })), null, 'exactly the maximum age');
  assert.ok(r(file({ generatedAt: NOW - DEFAULT_FEED_MAX_AGE_MS + 1 })));
  assert.equal(r(file({ generatedAt: NOW + 3_600_000 })), null);
  assert.equal(r(file({ feed: { ProductsView: 'x' } })), null);
  assert.equal(r(null), null);
  assert.equal(r('text'), null);
  assert.equal(r(file({ generatedAt: NOW - 2 * 3_600_000 }), { maxAgeMs: 3_600_000 }), null, 'a shorter limit can be given');
});

test('fetch: asks the folder for the file, uses the answer, never throws', async () => {
  const seen = [];
  const fetchImpl = async (url, init) => { seen.push([url, init.credentials]); return { ok: true, json: async () => file() }; };
  const got = await fetchFeedFile('https://s.example/feeds/', '/Bedroom/King/', { signature: 'sig', fetchImpl, now: () => NOW });
  assert.deepEqual(got, { feed, category });
  assert.deepEqual(seen, [['https://s.example/feeds/bedroom__king.json', 'omit']]);

  assert.equal(await fetchFeedFile('https://s.example/f', '/x/', { signature: 'sig', fetchImpl: async () => ({ ok: false }), now: () => NOW }), null);
  assert.equal(await fetchFeedFile('https://s.example/f', '/x/', { signature: 'sig', fetchImpl: async () => { throw new Error('offline'); } }), null);
  assert.equal(await fetchFeedFile('https://s.example/f', '/x/', { signature: 'sig', fetchImpl: async () => ({ ok: true, json: async () => { throw new Error('not json'); } }) }), null);
  assert.equal(await fetchFeedFile('', '/x/', { signature: 'sig', fetchImpl: ok(file()) }), null);
});

test('fetch: an answer that never comes is given up after the timeout', async () => {
  const hang = (url, init) => new Promise((_, reject) => init.signal.addEventListener('abort', () => reject(new Error('aborted'))));
  const t0 = Date.now();
  assert.equal(await fetchFeedFile('https://s.example/f', '/x/', { signature: 'sig', fetchImpl: hang, timeoutMs: 50 }), null);
  assert.ok(Date.now() - t0 < 1000);
});

// ---- on a page: the file first, GraphQL only when the file cannot be used ----

function page({ feedFetch } = {}) {
  const graphql = [];
  const client = { request: async () => { graphql.push('request'); throw new Error('GraphQL must not be asked'); }, loadCategory: async () => { graphql.push('loadCategory'); throw new Error('no GraphQL'); } };
  const stored = new Map();
  const cache = { get: async (k) => stored.get(k) ?? null, set: async (k, v) => { stored.set(k, v); return true; } };
  return { graphql, stored, run: (config = {}) => loadForPage({ token: 't', page: { pathname: '/bedroom/king/' }, feedsUrl: 'https://s.example/feeds', ...config }, { client, cache, feedFetch, now: () => NOW, report: () => {} }) };
}

// the signature a page computes for its default settings is part of the file: ask the page itself for it
async function pageSignature() {
  let seen = null;
  const { run } = page({ feedFetch: async () => ({ ok: true, json: async () => { seen = 'asked'; return {}; } }) });
  await run();
  assert.equal(seen, 'asked');
  const probe = [];
  const cache = { get: async (k) => { probe.push(k); return null; }, set: async () => true };
  await loadForPage({ token: 't', page: { pathname: '/bedroom/king/' } }, { client: { request: async () => { throw new Error('stop'); } }, cache, report: () => {} });
  return probe[0].split(':').pop();
}

test('page: a good file is the whole answer, GraphQL is not touched, and the file is kept in the browser cache', async () => {
  const signature = await pageSignature();
  const { run, graphql, stored } = page({ feedFetch: ok(file({ signature })) });
  const result = await run();
  assert.equal(result.kind, 'category');
  assert.equal(result.fromFile, true);
  assert.deepEqual(result.feed, feed);
  assert.deepEqual(graphql, []);
  assert.equal(stored.size, 1);
});

test('page: without feedsUrl the files are not even asked for', async () => {
  let asked = false;
  const { run } = page({ feedFetch: async () => { asked = true; return { ok: false }; } });
  const result = await run({ feedsUrl: undefined });
  assert.equal(asked, false);
  assert.equal(result.kind, 'error'); // our GraphQL stub refuses: it is the GraphQL path that ran
});

test('page: a missing, old or foreign file falls through to GraphQL', async () => {
  const signature = await pageSignature();
  for (const [name, feedFetch] of [
    ['404', async () => ({ ok: false })],
    ['old', ok(file({ signature, generatedAt: NOW - 2 * DEFAULT_FEED_MAX_AGE_MS }))],
    ['other settings', ok(file({ signature: 'other' }))],
    ['offline', async () => { throw new Error('offline'); }],
  ]) {
    const { run, graphql } = page({ feedFetch });
    const result = await run();
    assert.equal(result.kind, 'error', name);
    assert.ok(graphql.length > 0, `${name}: GraphQL was used`);
  }
});
