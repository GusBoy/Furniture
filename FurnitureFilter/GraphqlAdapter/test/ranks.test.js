import { test } from 'node:test';
import assert from 'node:assert/strict';
import { bestSellingRanks, featuredRanks } from '../src/ranks.js';
import { createClient } from '../src/client.js';

const node = (id) => ({
  entityId: id, sku: `S${id}`, name: `P${id}`, path: `/p${id}/`, brand: null,
  defaultImage: { url: `https://cdn/${id}.jpg` },
  prices: { basePrice: { value: 5 }, salePrice: null, retailPrice: null },
  categories: { pageInfo: { hasNextPage: false }, edges: [] },
  customFields: { pageInfo: { hasNextPage: false }, edges: [] },
  productOptions: { pageInfo: { hasNextPage: false }, edges: [] },
  variants: { pageInfo: { hasNextPage: false }, edges: [] },
});

/** Serves the same products in a different order per sort value; remembers which queries ran. */
function platform(orders) {
  const calls = [];
  const fetchImpl = async (url, init) => {
    const { query, variables } = JSON.parse(init.body);
    calls.push({ sort: variables.sort, idsOnly: /CategoryOrder/.test(query) });
    const ids = orders[variables.sort];
    return {
      ok: true, status: 200,
      json: async () => ({ data: { site: { search: { searchProducts: { products: {
        pageInfo: { hasNextPage: false, endCursor: null },
        edges: ids.map((id) => ({ node: node(id) })),
      } } } } } }),
    };
  };
  return { calls, fetchImpl };
}

const cat = { id: 1, name: 'Chairs', path: '/chairs/', productCount: 3 };
const byId = (feed) => new Map(feed.ProductsView.map((p) => [p.ID, p]));

test('featured ranks: position in the platform order, smaller sorts first', () => {
  const ranks = featuredRanks([30, 10, 20]);
  assert.deepEqual([...ranks], [[30, 0], [10, 1], [20, 2]]);
});

test('best selling ranks: larger sells better, best seller gets the count, worst gets 1', () => {
  const ranks = bestSellingRanks([20, 30, 10]);
  assert.deepEqual([...ranks], [[20, 3], [30, 2], [10, 1]]);
});

test('feed SortOrder and TotalSold reproduce the two platform orders', async () => {
  const p = platform({ FEATURED: [3, 1, 2], BEST_SELLING: [2, 3, 1] });
  const { feed } = await createClient({ token: 't', fetchImpl: p.fetchImpl }).loadCategory(cat, {});

  const featured = [...feed.ProductsView].sort((a, b) => a.SortOrder - b.SortOrder).map((x) => x.ID);
  const bestSelling = [...feed.ProductsView].sort((a, b) => b.TotalSold - a.TotalSold).map((x) => x.ID);
  assert.deepEqual(featured, [3, 1, 2]);
  assert.deepEqual(bestSelling, [2, 3, 1]);

  const all = byId(feed);
  assert.equal(new Set(feed.ProductsView.map((x) => x.SortOrder)).size, 3, 'no ties');
  assert.equal(new Set(feed.ProductsView.map((x) => x.TotalSold)).size, 3, 'no ties');
  assert.ok(all.get(2).TotalSold > all.get(1).TotalSold);
});

test('the best-selling pass asks for ids only', async () => {
  const p = platform({ FEATURED: [1, 2, 3], BEST_SELLING: [3, 2, 1] });
  await createClient({ token: 't', fetchImpl: p.fetchImpl }).loadCategory(cat, {});
  assert.deepEqual(p.calls, [{ sort: 'FEATURED', idsOnly: false }, { sort: 'BEST_SELLING', idsOnly: true }]);
});

test('a product missing from the best-selling pass ranks last, not lost', async () => {
  const p = platform({ FEATURED: [1, 2, 3], BEST_SELLING: [3, 1] });
  const { feed } = await createClient({ token: 't', fetchImpl: p.fetchImpl }).loadCategory(cat, {});
  const all = byId(feed);
  assert.equal(all.get(2).TotalSold, 0);
  assert.ok(all.get(3).TotalSold > all.get(1).TotalSold && all.get(1).TotalSold > 0);
});

test('ranks can be switched off: one request, zeros', async () => {
  const p = platform({ FEATURED: [2, 1, 3] });
  const { feed } = await createClient({ token: 't', fetchImpl: p.fetchImpl }).loadCategory(cat, {}, { ranks: false });
  assert.equal(p.calls.length, 1);
  assert.ok(feed.ProductsView.every((x) => x.SortOrder === 0 && x.TotalSold === 0));
});

test("ranks: 'featured' gives SortOrder from the products pass and skips the slow best-selling pass", async () => {
  const p = platform({ FEATURED: [2, 1, 3] });
  const { feed } = await createClient({ token: 't', fetchImpl: p.fetchImpl }).loadCategory(cat, {}, { ranks: 'featured' });
  assert.equal(p.calls.length, 1, 'no BEST_SELLING request');
  assert.deepEqual([...feed.ProductsView].sort((a, b) => a.SortOrder - b.SortOrder).map((x) => x.ID), [2, 1, 3]);
  assert.ok(feed.ProductsView.every((x) => x.TotalSold === 0));
});
