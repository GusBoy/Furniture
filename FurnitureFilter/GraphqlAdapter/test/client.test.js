import { test } from 'node:test';
import assert from 'node:assert/strict';
import { GraphqlError, createClient, truncationWarnings } from '../src/client.js';
import { CATEGORY_PRODUCTS_QUERY, CATEGORY_TREE_DEPTH, CATEGORY_TREE_QUERY, PAGE_SIZE } from '../src/query.js';

const product = (id, extra = {}) => ({
  entityId: id, sku: `S${id}`, name: `P${id}`, path: `/p${id}/`, brand: null,
  defaultImage: { url: `https://cdn/${id}.jpg` },
  prices: { basePrice: { value: 5 }, salePrice: null, retailPrice: null },
  categories: { pageInfo: { hasNextPage: false }, edges: [] },
  customFields: { pageInfo: { hasNextPage: false }, edges: [] },
  productOptions: { pageInfo: { hasNextPage: false }, edges: [] },
  variants: { pageInfo: { hasNextPage: false }, edges: [] },
  ...extra,
});

const reply = (body, status = 200) => ({ ok: status < 400, status, json: async () => body });
const pageBody = (nodes, next) => reply({ data: { site: { search: { searchProducts: { products: {
  pageInfo: { hasNextPage: Boolean(next), endCursor: next ?? null },
  edges: nodes.map((node) => ({ node })),
} } } } } });

/** A fake platform: serves `total` products 50 at a time, remembers every request. */
function platform(total, { failOnPage = -1, status = 200 } = {}) {
  const calls = [];
  const fetchImpl = async (url, init) => {
    const body = JSON.parse(init.body);
    calls.push({ url, headers: init.headers, ...body });
    const start = body.variables.cursor ? Number(body.variables.cursor) : 0;
    if (calls.length - 1 === failOnPage) return reply({ errors: [{ message: 'Query is too complex' }] }, status);
    const end = Math.min(start + PAGE_SIZE, total);
    const nodes = Array.from({ length: end - start }, (_, i) => product(start + i + 1));
    return pageBody(nodes, end < total ? String(end) : null);
  };
  return { calls, fetchImpl };
}

const cat = { id: 7, name: 'Sofas', path: '/sofas/', productCount: 120 };

test('request: sends the token and the query to the endpoint', async () => {
  const p = platform(3);
  const client = createClient({ endpoint: '/graphql', token: 'tok', fetchImpl: p.fetchImpl });
  await client.loadCategoryProducts(7);
  assert.equal(p.calls[0].url, '/graphql');
  assert.equal(p.calls[0].headers.Authorization, 'Bearer tok');
  assert.equal(p.calls[0].query, CATEGORY_PRODUCTS_QUERY);
  assert.deepEqual(p.calls[0].variables, { categoryId: 7, cursor: null, sort: 'FEATURED' });
});

test('paging: every page is fetched with the cursor of the previous one, in page-size steps', async () => {
  const p = platform(120);
  const nodes = await createClient({ token: 't', fetchImpl: p.fetchImpl }).loadCategoryProducts(7);
  assert.equal(nodes.length, 120);
  assert.deepEqual(nodes.map((n) => n.entityId), Array.from({ length: 120 }, (_, i) => i + 1));
  assert.deepEqual(p.calls.map((c) => c.variables.cursor), [null, '50', '100']);
  assert.equal(PAGE_SIZE, 50);
  assert.match(CATEGORY_PRODUCTS_QUERY, /first: 50/);
  assert.doesNotMatch(CATEGORY_PRODUCTS_QUERY, /first: (?!50\b)\d+/, 'no list asks for more than the platform allows');
});

test('limit exceeded on a later page: error, not a partial category', async () => {
  const p = platform(120, { failOnPage: 1, status: 200 });
  const client = createClient({ token: 't', fetchImpl: p.fetchImpl });
  await assert.rejects(client.loadCategory(cat, {}), (e) => e instanceof GraphqlError && /too complex/.test(e.message));
});

test('HTTP 400 "cannot exceed 50" surfaces the platform message and status', async () => {
  const fetchImpl = async () => reply({ errors: [{ message: "Argument 'first' cannot exceed 50" }] }, 400);
  await assert.rejects(createClient({ token: 't', fetchImpl }).loadCategoryProducts(7),
    (e) => e instanceof GraphqlError && e.status === 400 && /cannot exceed 50/.test(e.message) && e.errors.length === 1);
});

test('network failure and non-JSON answers are GraphqlErrors too', async () => {
  await assert.rejects(createClient({ token: 't', fetchImpl: async () => { throw new Error('offline'); } }).request('{x}'),
    (e) => e instanceof GraphqlError && /offline/.test(e.message));
  await assert.rejects(createClient({ token: 't', fetchImpl: async () => ({ ok: false, status: 502, json: async () => { throw new Error('html'); } }) }).request('{x}'),
    (e) => e instanceof GraphqlError && e.status === 502);
});

test('paging that does not advance is an error, not an endless loop', async () => {
  const fetchImpl = async () => pageBody([product(1)], 'same');
  const client = createClient({ token: 't', fetchImpl });
  await assert.rejects(client.loadCategoryProducts(7), /did not advance/);
});

test('category over the threshold is not downloaded', async () => {
  const p = platform(5000);
  const client = createClient({ token: 't', fetchImpl: p.fetchImpl });
  const result = await client.loadCategory({ ...cat, productCount: 17004 }, {});
  assert.deepEqual(result, { tooLarge: true, productCount: 17004 });
  assert.equal(p.calls.length, 0, 'no request was made');
});

test('threshold is inclusive and configurable', async () => {
  const p = platform(10);
  const client = createClient({ token: 't', fetchImpl: p.fetchImpl });
  assert.ok((await client.loadCategory({ ...cat, productCount: 500 }, {})).feed, '500 is still loaded by default');
  assert.equal((await client.loadCategory({ ...cat, productCount: 501 }, {})).tooLarge, true);
  assert.equal((await client.loadCategory({ ...cat, productCount: 11 }, {}, { maxProducts: 10 })).tooLarge, true);
});

test('category under the threshold comes back as a feed', async () => {
  const p = platform(120);
  const { feed, warnings } = await createClient({ token: 't', fetchImpl: p.fetchImpl }).loadCategory(cat, {});
  assert.equal(feed.CategoryName, 'Sofas');
  assert.equal(feed.ProductsView.length, 120);
  assert.deepEqual(warnings, []);
});

test('products with a list cut at the limit are reported', () => {
  const cut = (name) => ({ [name]: { pageInfo: { hasNextPage: true }, edges: [] } });
  const nodes = [
    product(1),
    product(2, cut('customFields')),
    product(3, { productOptions: { pageInfo: { hasNextPage: false }, edges: [{ node: { displayName: 'Size', values: { pageInfo: { hasNextPage: true }, edges: [] } } }] } }),
  ];
  assert.deepEqual(truncationWarnings(nodes), [
    { productId: 2, fields: ['customFields'] },
    { productId: 3, fields: ['productOptions.Size.values'] },
  ]);
});

/** A platform that serves a category tree three levels per request, like the real one (a fourth is too complex). */
function treePlatform(full) {
  const calls = [];
  const find = (nodes, id) => {
    for (const n of nodes) {
      const hit = n.entityId === id ? n : find(n.children, id);
      if (hit) return hit;
    }
    return undefined;
  };
  const cut = (n, depth) => ({
    entityId: n.entityId, name: n.name, path: n.path, productCount: n.productCount,
    children: depth === CATEGORY_TREE_DEPTH ? n.children.map((c) => ({ entityId: c.entityId })) : n.children.map((c) => cut(c, depth + 1)),
  });
  const fetchImpl = async (url, init) => {
    const { variables } = JSON.parse(init.body);
    calls.push(variables.root ?? null);
    const nodes = variables.root === undefined ? full : [find(full, variables.root)];
    return reply({ data: { site: { categoryTree: nodes.map((n) => cut(n, 1)) } } });
  };
  return { calls, fetchImpl };
}

const chain = (levels) => {
  const node = (d) => ({ entityId: d, name: `L${d}`, path: `/l${d}/`, productCount: d, children: d < levels ? [node(d + 1)] : [] });
  return [node(1)];
};

test('category tree: flattened parents first, with product counts', async () => {
  const p = treePlatform(chain(3));
  const flat = await createClient({ token: 't', fetchImpl: p.fetchImpl }).loadCategoryTree();
  assert.deepEqual(flat, [
    { id: 1, name: 'L1', path: '/l1/', productCount: 1 },
    { id: 2, name: 'L2', path: '/l2/', productCount: 2 },
    { id: 3, name: 'L3', path: '/l3/', productCount: 3 },
  ]);
  assert.equal(p.calls.length, 1, 'a tree that fits in one request is fetched in one');
  assert.match(CATEGORY_TREE_QUERY, /productCount/);
});

test('category tree deeper than one request: the deeper branches are fetched, nothing is cut', async () => {
  const levels = CATEGORY_TREE_DEPTH * 2 + 1;
  const p = treePlatform(chain(levels));
  const flat = await createClient({ token: 't', fetchImpl: p.fetchImpl }).loadCategoryTree();
  assert.deepEqual(flat.map((c) => c.id), Array.from({ length: levels }, (_, i) => i + 1));
  assert.deepEqual(p.calls, [null, 3, 5], 'one request for the top, then one per branch that continued');
});

test('category tree with several deep branches fetches each', async () => {
  const leaf = (id) => ({ entityId: id, name: `N${id}`, path: `/n${id}/`, productCount: 1, children: [] });
  const withKid = (id, kid) => ({ ...leaf(id), children: [kid] });
  const deepBranch = (base) => withKid(base, withKid(base + 1, withKid(base + 2, withKid(base + 3, leaf(base + 4)))));
  const full = [deepBranch(10), deepBranch(20)];
  const p = treePlatform(full);
  const flat = await createClient({ token: 't', fetchImpl: p.fetchImpl }).loadCategoryTree();
  assert.equal(flat.length, 10);
  assert.deepEqual(flat.map((c) => c.id), [10, 11, 12, 13, 14, 20, 21, 22, 23, 24]);
});

test('category tree that keeps asking for branches is stopped', async () => {
  const fetchImpl = async () => reply({ data: { site: { categoryTree: [{ entityId: 1, name: 'L', path: '/l/', productCount: 0,
    children: [{ entityId: 2, name: 'L', path: '/l/', productCount: 0, children: [{ entityId: 3, name: 'L', path: '/l/', productCount: 0, children: [{ entityId: 4 }] }] }] }] } } });
  await assert.rejects(createClient({ token: 't', fetchImpl }).loadCategoryTree(5), /too many requests/);
});
