import { test } from 'node:test';
import assert from 'node:assert/strict';
import { loadInPriceRanges, split, splitInFour, DEFAULT_PRICE_EDGES } from '../src/parallel.js';
import { createClient } from '../src/client.js';
import { CATEGORY_PRICE_RANGE_QUERY, CATEGORY_TOTAL_QUERY, CATEGORY_PRODUCTS_QUERY } from '../src/query.js';

/** A platform with real paging (50), inclusive price filters, totals, a little latency and a concurrency meter. */
function platform(prices, { delay = 2, failOn = null } = {}) {
  const products = prices.map((price, i) => ({ entityId: i + 1, price }));
  const stats = { calls: 0, active: 0, maxActive: 0, byQuery: {} };
  const request = async (query, variables) => {
    stats.calls++;
    const kind = query === CATEGORY_PRICE_RANGE_QUERY ? 'range' : query === CATEGORY_TOTAL_QUERY ? 'total' : query === CATEGORY_PRODUCTS_QUERY ? 'plain' : 'other';
    stats.byQuery[kind] = (stats.byQuery[kind] ?? 0) + 1;
    stats.active++; stats.maxActive = Math.max(stats.maxActive, stats.active);
    await new Promise((r) => setTimeout(r, delay));
    stats.active--;
    if (failOn && failOn(kind, variables)) throw new Error('Query is too complex');

    const inRange = kind === 'range'
      ? products.filter((p) => p.price != null && p.price >= (variables.min ?? -Infinity) && p.price <= (variables.max ?? Infinity))
      : products;
    const start = variables.cursor ? Number(variables.cursor) : 0;
    const page = inRange.slice(start, start + 50);
    const end = start + page.length;
    return { site: { search: { searchProducts: { products: {
      pageInfo: { hasNextPage: end < inRange.length, endCursor: end < inRange.length ? String(end) : null },
      collectionInfo: { totalItems: inRange.length },
      edges: (kind === 'total' ? page.slice(0, 1) : page).map((p) => ({ node: { entityId: p.entityId, price: p.price } })),
    } } } } };
  };
  const sequential = async () => products.map((p) => ({ entityId: p.entityId, price: p.price }));
  return { products, stats, request, sequential };
}

const spread = (n) => Array.from({ length: n }, (_, i) => Math.round((5 + ((i * 7919) % 5000)) * 100) / 100);
const ids = (nodes) => nodes.map((n) => n.entityId).sort((a, b) => a - b);

test('every product exactly once, whatever the price spread', async () => {
  const p = platform(spread(853));
  const r = await loadInPriceRanges(p.request, 1, { fallback: p.sequential });
  assert.equal(r.fallback, false);
  assert.deepEqual(ids(r.nodes), p.products.map((x) => x.entityId));
  assert.equal(new Set(r.nodes.map((n) => n.entityId)).size, r.nodes.length, 'no duplicates in the result');
});

test('products on a range boundary are merged, not doubled', async () => {
  const p = platform([25, 25, 50, 100, 100, 100, ...spread(60)]);
  const r = await loadInPriceRanges(p.request, 1, { fallback: p.sequential });
  assert.deepEqual(ids(r.nodes), p.products.map((x) => x.entityId));
});

test('a dense range is split until its parts are small', async () => {
  const dense = Array.from({ length: 400 }, (_, i) => 100 + (i % 100));   // 400 products between 100 and 199
  const p = platform(dense);
  const r = await loadInPriceRanges(p.request, 1, { fallback: p.sequential, splitAbove: 100 });
  assert.ok(r.nodes.length === 400);
  assert.equal(r.fallback, false);
  assert.ok(r.ranges > DEFAULT_PRICE_EDGES.length, `ranges were added (${r.ranges})`);
  assert.deepEqual(ids(r.nodes), p.products.map((x) => x.entityId));
});

test('a product the price filter cannot see (hidden price) triggers the sequential fallback', async () => {
  const prices = spread(120); prices[17] = null;
  const p = platform(prices);
  const r = await loadInPriceRanges(p.request, 1, { fallback: p.sequential });
  assert.equal(r.fallback, true);
  assert.deepEqual(ids(r.nodes), p.products.map((x) => x.entityId));
});

test('never more requests at once than the concurrency limit', async () => {
  const p = platform(spread(900), { delay: 5 });
  await loadInPriceRanges(p.request, 1, { fallback: p.sequential, concurrency: 4 });
  // +1: the total is asked for alongside the ranges
  assert.ok(p.stats.maxActive <= 5, `max at once ${p.stats.maxActive}`);
  assert.ok(p.stats.maxActive >= 3, 'ranges really run in parallel');
});

test('identical prices cannot be split: the range is paged instead, nothing lost, splitting stops', async () => {
  const p = platform(Array(260).fill(99.99));
  const r = await loadInPriceRanges(p.request, 1, { fallback: p.sequential, maxRanges: 30 });
  assert.equal(r.fallback, false);
  assert.equal(r.nodes.length, 260);
  assert.ok(r.ranges <= 30);
});

test('a failing range fails the whole load: no partial category', async () => {
  const p = platform(spread(300), { failOn: (kind, v) => kind === 'range' && v.min === 400 });
  await assert.rejects(loadInPriceRanges(p.request, 1, { fallback: p.sequential }), /too complex/);
});

test('split: halves of a bounded range, doubling for the open one, stop at a cent', () => {
  assert.deepEqual(split({ min: 100, max: 200 }), [{ min: 100, max: 150 }, { min: 150, max: 200 }]);
  assert.deepEqual(split({ min: 6400, max: null }), [{ min: 6400, max: 12800 }, { min: 12800, max: null }]);
  assert.deepEqual(split({ min: 0, max: null }), [{ min: 0, max: 1 }, { min: 1, max: null }]);
  assert.equal(split({ min: 10, max: 10.01 }), null);
});

test('loadCategory: parallel only for categories above two pages', async () => {
  const p = platform(spread(120));
  const fetchImpl = async (url, init) => {
    const { query, variables } = JSON.parse(init.body);
    const data = await p.request(query, variables);
    // products need the fields the adapter reads
    for (const e of data.site.search.searchProducts.products.edges) Object.assign(e.node, {
      sku: `S${e.node.entityId}`, name: `P${e.node.entityId}`, path: '/p/', defaultImage: { url: 'https://cdn/x.jpg' },
      prices: { basePrice: { value: e.node.price } }, categories: { edges: [] }, customFields: { edges: [] },
    });
    return { ok: true, status: 200, json: async () => ({ data }) };
  };
  const client = createClient({ token: 't', fetchImpl });
  const big = await client.loadCategory({ id: 1, name: 'Big', path: '/big', productCount: 120 }, {}, { parallel: true, ranks: false });
  assert.equal(big.feed.ProductsView.length, 120);
  assert.ok(p.stats.byQuery.range > 0 && !p.stats.byQuery.plain, 'loaded in price ranges');

  p.stats.byQuery = {};
  const small = await client.loadCategory({ id: 1, name: 'Small', path: '/small', productCount: 100 }, {}, { parallel: true, ranks: false });
  assert.ok(small.feed && !p.stats.byQuery.range, 'up to two pages stay a plain listing');
});

test('splitInFour: quarters of a bounded range, doublings for the open one', () => {
  assert.deepEqual(splitInFour({ min: 0, max: 400 }), [{ min: 0, max: 100 }, { min: 100, max: 200 }, { min: 200, max: 300 }, { min: 300, max: 400 }]);
  assert.deepEqual(splitInFour({ min: 6400, max: null }), [{ min: 6400, max: 9600 }, { min: 9600, max: 12800 }, { min: 12800, max: 25600 }, { min: 25600, max: null }]);
  assert.equal(splitInFour({ min: 5, max: 5.01 }), null);
});

test('the order of the result does not depend on which response arrives first', async () => {
  const prices = Array.from({ length: 400 }, (_, i) => Math.round((5 + ((i * 7919) % 5000)) * 100) / 100);
  const orders = [];
  for (const delay of [1, 7, 3]) {
    // each run answers with different, jittery latencies
    const p = platform(prices, { delay });
    const inner = p.request;
    let n = 0;
    const jittery = (q, v) => new Promise((resolve, reject) => setTimeout(() => inner(q, v).then(resolve, reject), (n++ * 13 * delay) % 17));
    const result = await loadInPriceRanges(jittery, 1, { fallback: p.sequential });
    orders.push(result.nodes.map((nd) => nd.entityId).join(','));
  }
  assert.equal(new Set(orders).size, 1, 'three runs with different timing gave the same order');
});

test('result is ordered by price range, lowest first, FEATURED order kept inside a range', async () => {
  const p = platform([900, 30, 450, 60, 10, 2000]);
  const result = await loadInPriceRanges(p.request, 1, { fallback: p.sequential });
  const priceOf = new Map(p.products.map((x) => [x.entityId, x.price]));
  const bands = result.nodes.map((nd) => priceOf.get(nd.entityId));
  assert.deepEqual(bands, [...bands].sort((a, b) => a - b), 'one product per band here, so band order is price order');
});
