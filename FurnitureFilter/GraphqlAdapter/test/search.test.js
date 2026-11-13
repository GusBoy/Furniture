import { test } from 'node:test';
import assert from 'node:assert/strict';
import { DEFAULT_MAX_SEARCH_PRODUCTS, GraphqlError, createClient } from '../src/client.js';
import { SEARCH_PRICE_RANGE_QUERY, SEARCH_PRODUCTS_QUERY, SEARCH_TOTAL_QUERY } from '../src/query.js';
import { buildSearch, firstCategoryOf } from '../src/category.js';

const cats = [
  { entityId: 1, name: 'Beds', path: '/Bedroom/Beds/' },
  { entityId: 2, name: 'Sofas', path: '/living-room/sofas/' },
];

const node = (id, price, extra = {}) => ({
  entityId: id, sku: `S${id}`, name: `Item ${id}`, path: `/item-${id}/`, brand: { entityId: 1, name: 'Acme' },
  defaultImage: { url: `https://cdn/${id}.jpg` },
  prices: { price: { value: price }, basePrice: { value: price }, salePrice: null, retailPrice: null },
  categories: { pageInfo: { hasNextPage: false }, edges: [{ node: cats[id % 2 === 0 ? 0 : 1] }, { node: cats[id % 2 === 0 ? 1 : 0] }] },
  customFields: { pageInfo: { hasNextPage: false }, edges: [] },
  productOptions: { pageInfo: { hasNextPage: false }, edges: [] },
  variants: { pageInfo: { hasNextPage: false }, edges: [] },
  ...extra,
});

/** A fake platform: every product matches every phrase; price filters, paging and totals behave like the real one. */
function platform(count, { dropPrice = () => false, failTotal = false, failRange = false } = {}) {
  const products = Array.from({ length: count }, (_, i) => ({ id: i + 1, price: dropPrice(i + 1) ? null : 10 + (i * 37) % 900 }));
  const stats = { byQuery: {}, active: 0, maxActive: 0, terms: new Set() };
  const request = async (query, v) => {
    const kind = query === SEARCH_TOTAL_QUERY ? 'total' : query === SEARCH_PRICE_RANGE_QUERY ? 'range' : query === SEARCH_PRODUCTS_QUERY ? 'plain' : 'other';
    stats.byQuery[kind] = (stats.byQuery[kind] ?? 0) + 1;
    stats.terms.add(v.term);
    stats.active++; stats.maxActive = Math.max(stats.maxActive, stats.active);
    await new Promise((r) => setTimeout(r, 1));
    stats.active--;
    if (kind === 'other') throw new Error('unexpected query');
    if (kind === 'total' && failTotal) throw Object.assign(new Error('Unauthorized'), { status: 401 });
    if (kind === 'range' && failRange) throw Object.assign(new Error('Query is too complex'), { status: 200 });

    const hits = kind === 'range'
      ? products.filter((p) => p.price != null && p.price >= (v.min ?? -Infinity) && p.price <= (v.max ?? Infinity))
      : products;
    const start = v.cursor ? Number(v.cursor) : 0;
    const page = hits.slice(start, start + 50);
    const end = start + page.length;
    return { site: { search: { searchProducts: { products: {
      pageInfo: { hasNextPage: end < hits.length, endCursor: end < hits.length ? String(end) : null },
      collectionInfo: { totalItems: hits.length },
      edges: (kind === 'total' ? page.slice(0, 1) : page).map((p) => ({ node: node(p.id, p.price ?? 1) })),
    } } } } };
  };
  return { products, stats, request };
}

// createClient builds its own request from fetch, so the tests answer fetch the way the platform would.
const clientFor = (p) => createClient({
  token: 't',
  fetchImpl: async (url, init) => {
    const { query, variables } = JSON.parse(init.body);
    try {
      const data = await p.request(query, variables);
      return { ok: true, status: 200, json: async () => ({ data }) };
    } catch (e) { return { ok: false, status: e.status ?? 500, json: async () => ({ errors: [{ message: e.message }] }) }; }
  },
});

test('small result: one plain listing, no price ranges', async () => {
  const p = platform(34);
  const r = await clientFor(p).loadSearch('bed');
  assert.equal(r.feed.ProductsView.length, 34);
  assert.equal(r.productCount, 34);
  assert.deepEqual(p.stats.byQuery, { total: 1, plain: 1 });
});

test('over two pages: loaded in parallel price ranges, every product once', async () => {
  const p = platform(420);
  const r = await clientFor(p).loadSearch('sofa');
  assert.equal(r.feed.ProductsView.length, 420);
  assert.equal(new Set(r.feed.ProductsView.map((x) => x.ID)).size, 420);
  assert.ok((p.stats.byQuery.range ?? 0) > 1, 'ranges were used');
  assert.ok(p.stats.maxActive <= 11, `at most 10 ranges (plus the total) at once, saw ${p.stats.maxActive}`);
});

test('a product the price filter cannot see: falls back to the sequential listing and keeps it', async () => {
  const p = platform(300, { dropPrice: (id) => id === 7 });
  const r = await clientFor(p).loadSearch('sofa');
  assert.equal(r.feed.ProductsView.length, 300);
  assert.ok(r.feed.ProductsView.some((x) => x.ID === 7));
  assert.ok((p.stats.byQuery.plain ?? 0) >= 1, 'sequential fallback ran');
});

test('the trimmed phrase reaches every query', async () => {
  const p = platform(300);
  await clientFor(p).loadSearch('  king bed ');
  assert.deepEqual([...p.stats.terms], ['king bed']);
});

test('over the limit: not downloaded, count reported', async () => {
  const p = platform(DEFAULT_MAX_SEARCH_PRODUCTS + 1);
  const r = await clientFor(p).loadSearch('a');
  assert.deepEqual(r, { tooLarge: true, productCount: DEFAULT_MAX_SEARCH_PRODUCTS + 1 });
  assert.deepEqual(p.stats.byQuery, { total: 1 });
  assert.equal(DEFAULT_MAX_SEARCH_PRODUCTS, 2000);
});

test('exactly at the limit is loaded', async () => {
  const p = platform(600);
  const r = await clientFor(p).loadSearch('a', {}, { maxProducts: 600 });
  assert.equal(r.feed.ProductsView.length, 600);
});

test('empty phrase: empty feed, no request', async () => {
  const p = platform(10);
  const r = await clientFor(p).loadSearch('   ');
  assert.equal(r.feed.ProductsView.length, 0);
  assert.deepEqual(p.stats.byQuery, {});
});

test('platform refusal is thrown, not returned as a short result', async () => {
  await assert.rejects(clientFor(platform(10, { failTotal: true })).loadSearch('x'), (e) => e instanceof GraphqlError && e.status === 401);
  await assert.rejects(clientFor(platform(400, { failRange: true })).loadSearch('x'), (e) => /too complex/.test(e.message));
});

test('Category facet and CategoryUrl come from the first category of each product', async () => {
  const p = platform(6);
  const { feed } = await clientFor(p).loadSearch('x');
  const byId = new Map(feed.ProductsView.map((x) => [x.ID, x]));
  assert.equal(byId.get(2).CategoryUrl, '/bedroom/beds/', 'even ids list Beds first');
  assert.equal(byId.get(1).CategoryUrl, '/living-room/sofas/', 'odd ids list Sofas first');
  const facet = feed.CustomFilds.find((f) => f.CustomFieldName === 'Category');
  assert.deepEqual(facet.CastomFields.map((v) => v.Name), ['Beds', 'Sofas']);
  const beds = facet.CastomFields.find((v) => v.Name === 'Beds');
  assert.deepEqual(beds.ProductIds.map((i) => feed.ProductsView[i].ID).sort(), [2, 4, 6]);
});

test('every ProductIds entry points inside ProductsView', async () => {
  const { feed } = await clientFor(platform(130)).loadSearch('x');
  for (const facet of feed.CustomFilds) {
    for (const v of facet.CastomFields) {
      for (const i of v.ProductIds) assert.ok(Number.isInteger(i) && i >= 0 && i < feed.ProductsView.length);
    }
  }
});

test('feed has the category-feed shape the client reads, with no category of its own', () => {
  const feed = buildSearch('king bed', [node(2, 99)], {}, new Date(2026, 10, 10, 9, 0, 0));
  assert.deepEqual(Object.keys(feed), ['Updated', 'CategoryName', 'CategoryUrl', 'CustomFilds', 'Products', 'ProductsView', 'Filters']);
  assert.equal(feed.CategoryName, 'king bed');
  assert.equal(feed.CategoryUrl, '');
  assert.deepEqual([feed.Products, feed.Filters], [[], []]);
});

test('product without categories: empty category, no facet value, nothing breaks', () => {
  const lonely = node(3, 5, { categories: { pageInfo: { hasNextPage: false }, edges: [] } });
  assert.deepEqual(firstCategoryOf(lonely), { name: '', url: '' });
  const feed = buildSearch('x', [lonely]);
  assert.equal(feed.ProductsView.length, 1);
  assert.equal(feed.CustomFilds.find((f) => f.CustomFieldName === 'Category').CastomFields.length, 0);
});

test('category loading is unchanged by the search additions', async () => {
  const calls = [];
  const empty = { data: { site: { search: { searchProducts: { products: { pageInfo: { hasNextPage: false }, edges: [] } } } } } };
  const c = createClient({
    token: 't',
    fetchImpl: async (u, i) => { calls.push(JSON.parse(i.body).variables); return { ok: true, status: 200, json: async () => empty }; },
  });
  await c.loadCategoryProducts(9);
  assert.deepEqual(calls[0], { categoryId: 9, sort: 'FEATURED', cursor: null });
});
