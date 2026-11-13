import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { startMockStore } from '../tools/mock-store/server.mjs';
import { PRODUCTS, productsOfCategory } from '../tools/mock-store/catalog.mjs';
import { GraphqlError, createClient } from '../src/client.js';
import { loadForPage } from '../src/page.js';
import { resolveCategory } from '../src/route.js';
import { buildCategory } from '../src/category.js';

let mock;
before(async () => { mock = await startMockStore(); });
after(async () => { await mock.close(); });

const clientWith = (token = 'test-token') => createClient({ endpoint: `${mock.url}/graphql`, token });
const ops = () => ({ ...mock.counters.byOperation });
const diff = (before, after) => Object.fromEntries(Object.entries(after).map(([k, v]) => [k, v - (before[k] ?? 0)]).filter(([, v]) => v));

async function management(hash, method, rest, { token = 'test-access-token', body } = {}) {
  const response = await fetch(`${mock.url}/stores/${hash}/${rest}`, {
    method,
    headers: { 'X-Auth-Token': token, 'content-type': 'application/json' },
    body: body ? JSON.stringify(body) : undefined,
  });
  const text = await response.text();
  return { status: response.status, body: text ? JSON.parse(text) : null };
}

// ---------------------------------------------------------------- the adapter over real HTTP

test('category lookup: the platform knows the address with a trailing slash, both spellings resolve', async () => {
  const { request } = clientWith();
  for (const address of ['/bedroom/beds', '/bedroom/beds/']) {
    const found = await resolveCategory(request, address);
    assert.deepEqual(found, { id: 2, name: 'Beds', productCount: 34, fromCache: false }, address);
  }
  assert.equal(await resolveCategory(request, '/about-us/'), null);
  assert.equal(await resolveCategory(request, '/oak-bed-1/'), null, 'a product page is not a category');
});

test('a parent category counts the products of its subcategories', async () => {
  const found = await resolveCategory(clientWith().request, '/living-room/');
  assert.equal(found.productCount, 829);
  assert.equal(productsOfCategory(4).length, 829);
});

test('small category: one product request', async () => {
  const before = ops();
  const { feed } = await clientWith().loadCategory({ id: 2, name: 'Beds', path: '/bedroom/beds/', productCount: 34 }, {}, { ranks: 'featured' });
  assert.equal(feed.ProductsView.length, 34);
  assert.deepEqual(diff(before, ops()), { CategoryProducts: 1 });
});

test('medium category: two pages of 50 at most', async () => {
  const before = ops();
  const { feed } = await clientWith().loadCategory({ id: 3, name: 'Dressers', path: '/bedroom/dressers/', productCount: 60 }, {}, { ranks: 'featured' });
  assert.equal(feed.ProductsView.length, 60);
  assert.deepEqual(diff(before, ops()), { CategoryProducts: 2 });
});

test('big category: parallel price ranges give exactly the sequential result', async () => {
  const category = { id: 4, name: 'Living Room', path: '/living-room/', productCount: 829 };
  const parallel = await clientWith().loadCategory(category, {}, { parallel: true, ranks: 'featured', maxProducts: 5000 });
  const sequential = await clientWith().loadCategory(category, {}, { parallel: false, ranks: 'featured', maxProducts: 5000 });
  const ids = (r) => r.nodes.map((n) => n.entityId).sort((a, b) => a - b);
  assert.equal(parallel.nodes.length, 829);
  assert.deepEqual(ids(parallel), ids(sequential));
  assert.equal(new Set(ids(parallel)).size, 829, 'no product twice');
});

test('big category in parallel really uses ranges, and the range total is checked', async () => {
  const before = ops();
  await clientWith().loadCategory({ id: 4, name: 'Living Room', path: '/living-room/', productCount: 829 }, {}, { parallel: true, ranks: 'featured', maxProducts: 5000 });
  const used = diff(before, ops());
  assert.ok(used.CategoryPriceRange > 1, 'price ranges were used');
  assert.equal(used.CategoryTotal, 1, 'one total request to verify completeness');
  assert.equal(used.CategoryProducts, undefined, 'no sequential fallback was needed');
});

test('a feed is consistent: every ProductIds entry points inside ProductsView', async () => {
  for (const [id, name, path, count] of [[2, 'Beds', '/bedroom/beds/', 34], [4, 'Living Room', '/living-room/', 829], [1, 'Bedroom', '/bedroom/', 94]]) {
    const { feed } = await clientWith().loadCategory({ id, name, path, productCount: count }, {}, { parallel: true, ranks: 'featured', maxProducts: 5000 });
    assert.equal(feed.ProductsView.length, count, name);
    for (const facet of feed.CustomFilds) {
      for (const value of facet.CastomFields) {
        for (const i of value.ProductIds) assert.ok(i >= 0 && i < feed.ProductsView.length, `${name}/${facet.CustomFieldName}`);
      }
    }
  }
});

test('product fields come through: dimensions from the custom field, colors as a facet, sizes from options', async () => {
  const { feed } = await clientWith().loadCategory({ id: 2, name: 'Beds', path: '/bedroom/beds/', productCount: 34 }, { includeOptions: true }, { ranks: 'featured' });
  const product = feed.ProductsView.find((p) => p.ID === 3); // id 3 has Dimensions 33"W x 20"D x 40"H
  assert.deepEqual([product.Width, product.Depth, product.Height], [33, 20, 40]);
  const names = feed.CustomFilds.map((f) => f.CustomFieldName);
  assert.ok(['Category', 'Brand', 'Color', 'Size'].every((n) => names.includes(n)), names.join(','));
  const colors = feed.CustomFilds.find((f) => f.CustomFieldName === 'Color').CastomFields.map((v) => v.Name).sort();
  assert.deepEqual(colors, ['Blue', 'Green', 'Red']);
});

test('search: loads every match, parallel over two pages, and the Category facet comes from the product', async () => {
  const expected = PRODUCTS.filter((p) => p.name.includes('Sofa')).length;
  const before = ops();
  const result = await clientWith().loadSearch('sofa');
  assert.equal(result.feed.ProductsView.length, expected);
  assert.equal(result.productCount, expected);
  assert.ok(diff(before, ops()).SearchPriceRange > 1, 'ranges used for a result over two pages');
  assert.ok(result.feed.ProductsView.every((p) => p.CategoryUrl === '/living-room/sofas/'));
});

test('search: a phrase with several words must match all of them', async () => {
  const expected = PRODUCTS.filter((p) => /oak/i.test(p.name) && /bed/i.test(p.name)).length;
  const result = await clientWith().loadSearch('oak bed');
  assert.equal(result.feed.ProductsView.length, expected);
});

test('search above the limit is reported, not downloaded', async () => {
  const before = ops();
  const result = await clientWith().loadSearch('a', {}, { maxProducts: 100 });
  assert.equal(result.tooLarge, true);
  assert.ok(result.productCount > 100);
  assert.deepEqual(diff(before, ops()), { SearchTotal: 1 });
});

test('the platform limit of 50 per list is enforced like the real one', async () => {
  const { request } = clientWith();
  await assert.rejects(request('query CategoryProducts { site { x(first: 100) } }'), (e) => e instanceof GraphqlError && e.status === 400 && /cannot exceed 50/.test(e.message));
});

test('tokens: a bad or expired token is 401, an issued one works until it expires', async () => {
  for (const token of ['nope', 'expired-token']) {
    await assert.rejects(resolveCategory(clientWith(token).request, '/bedroom/beds/'), (e) => e instanceof GraphqlError && e.status === 401, token);
  }
  const issued = await management('abc', 'POST', 'v3/storefront/api-token', {
    body: { channel_id: 1, expires_at: Math.floor(Date.now() / 1000) + 3600, allowed_cors_origins: ['https://shop-abc.example.test'] },
  });
  assert.equal(issued.status, 200);
  const found = await resolveCategory(clientWith(issued.body.data.token).request, '/bedroom/beds/');
  assert.equal(found.id, 2);

  const past = await management('abc', 'POST', 'v3/storefront/api-token', {
    body: { channel_id: 1, expires_at: Math.floor(Date.now() / 1000) - 10, allowed_cors_origins: ['https://x'] },
  });
  await assert.rejects(resolveCategory(clientWith(past.body.data.token).request, '/bedroom/beds/'), (e) => e.status === 401, 'an already expired token');
});

test('loadForPage over HTTP: built once, the return visit makes no request', async () => {
  const memory = new Map();
  const cache = { get: async (k) => memory.get(k) ?? null, set: async (k, v) => { memory.set(k, structuredClone(v)); return true; } };
  const storage = { m: new Map(), getItem(k) { return this.m.get(k) ?? null; }, setItem(k, v) { this.m.set(k, v); }, removeItem(k) { this.m.delete(k); } };
  const config = { token: 'test-token', endpoint: `${mock.url}/graphql`, page: { pathname: '/living-room/' } };

  const first = await loadForPage(config, { cache, storage });
  assert.equal(first.kind, 'category');
  assert.equal(first.feed.ProductsView.length, 829);
  const requests = mock.counters.graphql;

  const again = await loadForPage(config, { cache, storage });
  assert.equal(again.fromCache, true);
  assert.equal(mock.counters.graphql, requests, 'no request at all');
});

test('loadForPage over HTTP: an expired token is an error result and a report, nothing thrown', async () => {
  const reports = [];
  const result = await loadForPage(
    { token: 'expired-token', endpoint: `${mock.url}/graphql`, page: { pathname: '/bedroom/beds/' } },
    { cache: { get: async () => null, set: async () => false }, report: (e, c) => reports.push({ message: e.message, ...c }) },
  );
  assert.equal(result.kind, 'error');
  assert.match(result.error.message, /Unauthorized/);
  assert.equal(reports.length, 1);
});

test('loadForPage over HTTP: a page that is not a category costs one lookup and changes nothing', async () => {
  const before = ops();
  const result = await loadForPage(
    { token: 'test-token', endpoint: `${mock.url}/graphql`, page: { pathname: '/about-us/' } },
    { cache: { get: async () => null, set: async () => false } },
  );
  assert.deepEqual([result.kind, result.reason], ['skip', 'not-category']);
  assert.deepEqual(diff(before, ops()), { CategoryByPath: 1 });
});

test('the adapter output is what buildCategory makes of the same nodes', async () => {
  const category = { id: 2, name: 'Beds', path: '/bedroom/beds/', productCount: 34 };
  const loaded = await clientWith().loadCategory(category, {}, { ranks: 'featured' });
  const rebuilt = buildCategory(category, loaded.nodes, {}, new Date(0), { sortOrder: new Map(loaded.nodes.map((n, i) => [n.entityId, i + 1])) });
  assert.deepEqual(loaded.feed.ProductsView.map((p) => p.ID), rebuilt.ProductsView.map((p) => p.ID));
});

// ---------------------------------------------------------------- the stub's management API (what the C# side relies on)

test('Script Manager: create, list, partial update, delete', async () => {
  const created = await management('t1', 'POST', 'v3/content/scripts', {
    body: { name: 'OrangeFilterConfig', kind: 'script_tag', html: '<script>1</script>', location: 'head', visibility: 'storefront', consent_category: 'essential', auto_uninstall: true },
  });
  assert.equal(created.status, 200);
  const uuid = created.body.data.uuid;

  const listed = await management('t1', 'GET', 'v3/content/scripts?limit=250');
  assert.deepEqual(listed.body.data.map((s) => s.name), ['OrangeFilterConfig']);
  assert.equal(listed.body.data[0].owner, undefined, 'internals are not exposed');

  const updated = await management('t1', 'PUT', `v3/content/scripts/${uuid}`, { body: { name: 'OrangeFilterConfig', html: '<script>2</script>' } });
  assert.equal(updated.status, 200);
  assert.equal(updated.body.data.html, '<script>2</script>');
  assert.equal(updated.body.data.location, 'head', 'a partial update keeps the other fields');
  assert.equal(updated.body.data.kind, 'script_tag');

  assert.equal((await management('t1', 'DELETE', `v3/content/scripts/${uuid}`)).status, 204);
  assert.deepEqual((await management('t1', 'GET', 'v3/content/scripts')).body.data, []);
  assert.equal((await management('t1', 'DELETE', `v3/content/scripts/${uuid}`)).status, 404);
});

test('Script Manager: a client sees only its own tags (the generator\'s tag is invisible to the app)', async () => {
  const app = await management('orange5', 'GET', 'v3/content/scripts');
  assert.deepEqual(app.body.data, [], 'the app sees nothing on orange5');
  const legacy = await management('orange5', 'GET', 'v3/content/scripts', { token: 'legacy-access-token' });
  assert.deepEqual(legacy.body.data.map((s) => s.name), ['OrangeFilter']);
  const page = await (await fetch(`${mock.url}/bedroom/beds/?store=orange5`)).text();
  assert.match(page, /filterOrangeAppCat5\.js/, 'but the page loads it');
  assert.equal((await management('orange5', 'PUT', 'v3/content/scripts/legacy-1', { body: { src: 'https://x/y.js' } })).status, 404, 'and the app cannot change it');
});

test('Script Manager: invalid values are refused like the platform does', async () => {
  const bad = await management('t2', 'POST', 'v3/content/scripts', { body: { name: 'x', kind: 'script_tag', html: '<script></script>', location: 'HEAD' } });
  assert.equal(bad.status, 422);
  assert.ok(bad.body.errors.location);
  assert.equal((await management('t2', 'POST', 'v3/content/scripts', { body: { name: 'x', kind: 'src' } })).status, 422, 'src without an address');
});

test('management API: wrong token 401, missing scope 403, unavailable store 503', async () => {
  assert.equal((await management('abc', 'GET', 'v2/store', { token: 'bad' })).status, 401);
  assert.equal((await management('noscope', 'GET', 'v2/store')).status, 403);
  assert.equal((await management('noscope', 'POST', 'v3/storefront/api-token', { body: { expires_at: 1, allowed_cors_origins: [] } })).status, 403);
  assert.equal((await management('down', 'GET', 'v3/content/scripts')).status, 503);
  const info = await management('abc', 'GET', 'v2/store');
  assert.equal(info.status, 200);
  assert.equal(info.body.domain, 'shop-abc.example.test');
});

test('loadForPage: product options become facets by default (Size), and a whitelist still turns them off', async () => {
  const cache = { get: async () => null, set: async () => false };
  const base = { token: 'test-token', endpoint: `${mock.url}/graphql`, page: { pathname: '/bedroom/beds/' } };

  const byDefault = await loadForPage(base, { cache });
  assert.ok(byDefault.feed.CustomFilds.some((f) => f.CustomFieldName === 'Size'), 'Size facet from the product options');
  const sizes = byDefault.feed.CustomFilds.find((f) => f.CustomFieldName === 'Size').CastomFields.map((v) => v.Name).sort();
  assert.deepEqual(sizes, ['Full', 'Queen', 'Twin']);

  const withWhitelist = await loadForPage({ ...base, adapterSettings: { filterList: ['Color'] } }, { cache });
  assert.ok(!withWhitelist.feed.CustomFilds.some((f) => f.CustomFieldName === 'Size'), 'with a whitelist options are not added, like the generator');
});
