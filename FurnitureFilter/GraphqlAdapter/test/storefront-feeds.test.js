import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { gzipSync } from 'node:zlib';
import { ALL_PRODUCTS_FILE, SUGGEST_FILE, loadAllProducts, loadFeeds, loadSuggestProducts, searchProducts } from '../../Scripts/storefront/src/feeds.js';
import { feedFileName } from '../src/feedfile.js';

const names = JSON.parse(readFileSync(new URL('./fixtures/feed-file-names.json', import.meta.url), 'utf8'));
const BASE = 'https://shop.example.com/content/OrangeFilters/feeds';
const SIGNATURE = 'rest-1';
const NOW = Date.parse('2026-11-12T12:00:00Z');

const product = (ID, Name, extra = {}) => ({ ID, Sku: `SKU-${ID}`, Name, CategoryUrl: '/bedroom/beds', BrandName: 'Acme', CustomField: [], ...extra });
const categoryFile = (products, generatedAt = NOW - 3600_000) => ({
  format: 1, generatedAt, signature: SIGNATURE, category: { id: 7, name: 'Beds', path: '/bedroom/beds', productCount: products.length },
  feed: { CategoryName: 'Beds', CategoryUrl: '/bedroom/beds', ProductsView: products, CustomFilds: [] },
});
const allFile = (products) => ({ format: 1, generatedAt: NOW - 3600_000, signature: SIGNATURE, products });

/** A folder of published files behind a fetch: records every request and can be changed between page visits. */
function server({ build = '20261112010000', categories = ['bedroom__beds.json'], files = {}, indexStatus = 200 } = {}) {
  const state = { build, categories, files, indexStatus, requests: [] };
  state.fetch = async (url, init = {}) => {
    state.requests.push({ url, init });
    const rest = url.slice(BASE.length + 1);
    // a file given as bytes (the light file) is answered as bytes; arrayBuffer of any other file is its JSON text
    const bytes = (body) => (body instanceof Uint8Array ? body : new TextEncoder().encode(JSON.stringify(body)));
    const reply = (status, body) => ({ ok: status >= 200 && status < 300, status, json: async () => body, arrayBuffer: async () => bytes(body).slice().buffer });
    if (rest === 'index.json') {
      if (state.indexStatus !== 200) return reply(state.indexStatus, null);
      return reply(200, { format: 1, generatedAt: NOW, build: state.build, signature: SIGNATURE, categories: state.categories.map((file) => ({ path: `/${file}`, file, products: 1 })) });
    }
    const [folder, file] = rest.split('/');
    if (folder !== state.build || !(file in state.files)) return reply(404, null);
    return reply(200, state.files[file]);
  };
  state.fileRequests = () => state.requests.filter((r) => !r.url.endsWith('/index.json')).map((r) => r.url.slice(BASE.length + 1));
  return state;
}

const memoryCache = () => {
  const map = new Map();
  return { map, get: async (k) => map.get(k) ?? null, set: async (k, v) => { map.set(k, structuredClone(v)); return true; } };
};
const page = (extra = {}) => ({ feedsUrl: BASE, pathname: '/bedroom/beds', ...extra });
const deps = (s, cache = memoryCache(), more = {}) => ({ fetchImpl: s.fetch, cache, now: () => NOW, ...more });

test('file names: the client names files as the server generator does (shared list)', () => {
  for (const { address, file } of names.cases) assert.equal(feedFileName(address), file, JSON.stringify(address));
});

test('category: the page reads the one file of its address', async () => {
  const s = server({ files: { 'bedroom__beds.json': categoryFile([product(1, 'Bed A'), product(2, 'Bed B')]) } });
  const result = await loadFeeds(page({ pathname: '/Bedroom/Beds' }), deps(s));
  assert.equal(result.kind, 'category');
  assert.deepEqual(result.feed.ProductsView.map((p) => p.ID), [1, 2]);
  assert.equal(result.category.name, 'Beds');
  assert.equal(result.build, '20261112010000');
  assert.equal(result.fromCache, false);
  assert.deepEqual(s.fileRequests(), ['20261112010000/bedroom__beds.json'], 'the index and exactly one category file');
});

test('category: the index is never taken from the browser cache, no credentials are sent', async () => {
  const s = server({ files: { 'bedroom__beds.json': categoryFile([product(1, 'Bed A')]) } });
  await loadFeeds(page(), deps(s));
  const index = s.requests.find((r) => r.url.endsWith('/index.json'));
  assert.equal(index.init.cache, 'no-store');
  assert.ok(s.requests.every((r) => r.init.credentials === 'omit'));
});

test('category: a trailing slash or a query string makes no difference', async () => {
  const s = server({ files: { 'bedroom__beds.json': categoryFile([product(1, 'Bed A')]) } });
  const result = await loadFeeds(page({ pathname: '/bedroom/beds/?page=2' }), deps(s));
  assert.equal(result.kind, 'category');
});

test('repeat visit: the file is not loaded again while the build is the same', async () => {
  const s = server({ files: { 'bedroom__beds.json': categoryFile([product(1, 'Bed A')]) } });
  const cache = memoryCache();
  const first = await loadFeeds(page(), deps(s, cache));
  const second = await loadFeeds(page(), deps(s, cache));
  assert.equal(first.fromCache, false);
  assert.equal(second.fromCache, true);
  assert.equal(second.kind, 'category');
  assert.equal(s.fileRequests().length, 1, 'one download in two visits');
  assert.equal(s.requests.filter((r) => r.url.endsWith('/index.json')).length, 2, 'the index is asked on every visit');
});

test('new build: the index says so and the file is loaded again', async () => {
  const s = server({ files: { 'bedroom__beds.json': categoryFile([product(1, 'Bed A')]) } });
  const cache = memoryCache();
  await loadFeeds(page(), deps(s, cache));
  s.build = '20261113010000';
  s.files = { 'bedroom__beds.json': categoryFile([product(1, 'Bed A'), product(2, 'Bed new')]) };
  const result = await loadFeeds(page(), deps(s, cache));
  assert.equal(result.fromCache, false);
  assert.equal(result.feed.ProductsView.length, 2);
  assert.deepEqual(s.fileRequests(), ['20261112010000/bedroom__beds.json', '20261113010000/bedroom__beds.json']);
});

test('old data is used: a file two days old still builds the filters, its age is reported', async () => {
  const s = server({ files: { 'bedroom__beds.json': categoryFile([product(1, 'Bed A')], NOW - 48 * 3600_000) } });
  const result = await loadFeeds(page(), deps(s));
  assert.equal(result.kind, 'category');
  assert.equal(result.ageMs, 48 * 3600_000);
});

test('without data the page stays as it is: every failure is a skip, never a throw', async () => {
  const good = categoryFile([product(1, 'Bed A')]);
  const cases = [
    ['no folder in the config', server({ files: { 'bedroom__beds.json': good } }), { feedsUrl: '' }, 'no-url'],
    ['no index (404)', server({ indexStatus: 404 }), {}, 'no-index'],
    ['index server error', server({ indexStatus: 500 }), {}, 'no-index'],
    ['category not in the index', server({ categories: ['other.json'], files: { 'other.json': good } }), {}, 'no-file'],
    ['listed but the file is gone', server({ files: {} }), {}, 'no-file'],
    ['not a category page', server({ files: { 'bedroom__beds.json': good } }), { pathname: '/' }, 'not-category'],
    ['file in another format', server({ files: { 'bedroom__beds.json': { ...good, format: 2 } } }), {}, 'bad-file'],
    ['file of another build (signature)', server({ files: { 'bedroom__beds.json': { ...good, signature: 'other' } } }), {}, 'bad-file'],
    ['file without products', server({ files: { 'bedroom__beds.json': { ...good, feed: {} } } }), {}, 'bad-file'],
  ];
  for (const [label, s, extra, reason] of cases) {
    const result = await loadFeeds(page(extra), deps(s));
    assert.deepEqual([result.kind, result.reason], ['skip', reason], label);
  }

  const broken = await loadFeeds(page(), { fetchImpl: async () => { throw new TypeError('Failed to fetch'); }, cache: memoryCache(), now: () => NOW });
  assert.deepEqual([broken.kind, broken.reason], ['skip', 'error'], 'network error');
  const notJson = await loadFeeds(page(), { fetchImpl: async () => ({ ok: true, status: 200, json: async () => { throw new SyntaxError('bad json'); } }), cache: memoryCache(), now: () => NOW });
  assert.equal(notJson.kind, 'skip', 'an answer that is not JSON');
});

test('a cache that fails is a cache that is not there', async () => {
  const s = server({ files: { 'bedroom__beds.json': categoryFile([product(1, 'Bed A')]) } });
  const cache = { get: async () => { throw new Error('indexedDB did not answer'); }, set: async () => { throw new Error('quota'); } };
  const result = await loadFeeds(page(), deps(s, cache));
  assert.equal(result.kind, 'category');
});

test('slow server: no answer in time is a skip, and a late answer changes nothing', async () => {
  let release;
  const gate = new Promise((resolve) => { release = resolve; });
  const slow = async (url) => {
    await gate; // never answers within the deadline, and ignores the abort signal like a hanging connection
    return { ok: true, status: 200, json: async () => ({ format: 1, build: 'b', signature: SIGNATURE, categories: [{ file: 'bedroom__beds.json' }] }) };
  };
  const cache = memoryCache();
  const started = Date.now();
  const result = await loadFeeds(page(), { fetchImpl: slow, cache, now: Date.now, timeoutMs: 60 });
  assert.deepEqual([result.kind, result.reason], ['skip', 'timeout']);
  assert.ok(Date.now() - started < 1000, 'returned at the deadline, not when the server answered');
  release();
  await new Promise((r) => setTimeout(r, 30));
  assert.equal(result.kind, 'skip', 'the late answer does not turn the result into data');
});

test('the deadline aborts the requests it started', async () => {
  let signal;
  const hanging = (url, init) => { signal = init.signal; return new Promise(() => {}); };
  const result = await loadFeeds(page(), { fetchImpl: hanging, cache: memoryCache(), now: Date.now, timeoutMs: 40 });
  assert.equal(result.reason, 'timeout');
  assert.equal(signal.aborted, true);
});

// ---- search page ----
const catalog = [
  product(1, 'King Bed Frame', { Sku: 'KB-1', BrandName: 'Acme', CategoryUrl: '/bedroom/beds' }),
  product(2, 'Corner Sofa', { Sku: 'SF-2', BrandName: 'Ashley', CategoryUrl: '/living-room/sofas' }),
  product(3, 'Loveseat', { Sku: 'LS-3', BrandName: 'Sofa Works', CategoryUrl: '/living-room/loveseats' }),
  product(4, 'Armchair', { Sku: 'SOFA-4', BrandName: 'Ashley', CategoryUrl: '/living-room/chairs' }),
  product(5, 'Dresser', { Sku: 'D-5', BrandName: 'Acme', CategoryUrl: '/bedroom/dressers' }),
  product(0, 'Placeholder sofa', { Sku: 'X', BrandName: 'X', CategoryUrl: '/x' }),
  { ID: 6, Name: 'No other fields' },
];

test('search: the phrase is part of the name, category address, brand or SKU, in any letter case', () => {
  assert.deepEqual(searchProducts(catalog, 'sofa').map((p) => p.ID), [2, 3, 4], 'name (2), brand (3), SKU (4); the ID 0 entry is not a product');
  assert.deepEqual(searchProducts(catalog, 'SOFA').map((p) => p.ID), [2, 3, 4], 'letter case');
  assert.deepEqual(searchProducts(catalog, 'living-room/sofas').map((p) => p.ID), [2], 'category address');
  assert.deepEqual(searchProducts(catalog, 'ashley').map((p) => p.ID), [2, 4], 'brand');
  assert.deepEqual(searchProducts(catalog, 'kb-1').map((p) => p.ID), [1], 'SKU');
  assert.deepEqual(searchProducts(catalog, 'king bed').map((p) => p.ID), [1], 'the whole phrase, not its words');
  assert.deepEqual(searchProducts(catalog, 'bed king'), [], 'words in another order are not a match');
  assert.deepEqual(searchProducts(catalog, 'nothing like this'), []);
});

test('search: an empty phrase matches every product, missing fields do not throw', () => {
  assert.deepEqual(searchProducts(catalog, '').map((p) => p.ID), [1, 2, 3, 4, 5, 6]);
  assert.deepEqual(searchProducts(null, 'sofa'), []);
  assert.deepEqual(searchProducts([null, undefined, { ID: 9 }], 'x'), []);
});

test('search page: the file of all products is loaded once and handed over whole, with the phrase (src/search picks)', async () => {
  const s = server({ files: { [ALL_PRODUCTS_FILE]: allFile(catalog) } });
  const cache = memoryCache();
  const first = await loadFeeds({ feedsUrl: BASE, pathname: '/search.php', searchTerm: '  Sofa ' }, deps(s, cache));
  assert.equal(first.kind, 'search');
  assert.equal(first.searchTerm, 'Sofa');
  assert.equal(first.build, '20261112010000');
  assert.deepEqual(first.feed.ProductsView.map((p) => p.ID), catalog.map((p) => p.ID), 'every entry of the file, unpicked');
  const second = await loadFeeds({ feedsUrl: BASE, pathname: '/search.php', searchTerm: 'bed' }, deps(s, cache));
  assert.equal(second.fromCache, true);
  assert.equal(second.searchTerm, 'bed');
  assert.deepEqual(second.feed.ProductsView.map((p) => p.ID), catalog.map((p) => p.ID));
  assert.deepEqual(s.fileRequests(), ['20261112010000/all-products.json'], 'one download serves both searches');
});

test('loadAllProducts: the same file and cache entry as the search page, the second call is from the cache', async () => {
  const s = server({ files: { [ALL_PRODUCTS_FILE]: allFile(catalog) } });
  const cache = memoryCache();
  const viaPage = await loadFeeds({ feedsUrl: BASE, pathname: '/search.php', searchTerm: 'sofa' }, deps(s, cache));
  const first = await loadAllProducts({ feedsUrl: BASE }, deps(s, cache));
  assert.equal(first.kind, 'products');
  assert.equal(first.fromCache, true, 'the search page already paid for the download');
  assert.deepEqual(first.products.map((p) => p.ID), viaPage.feed.ProductsView.map((p) => p.ID), 'the products of the search page');
  assert.equal(first.build, '20261112010000');
  const second = await loadAllProducts({ feedsUrl: BASE }, deps(s, cache));
  assert.equal(second.fromCache, true);
  assert.deepEqual(s.fileRequests(), ['20261112010000/all-products.json'], 'one download');
  assert.equal(s.requests.filter((r) => r.url.endsWith('/index.json') && r.init.cache === 'no-store').length, 3, 'the index is asked each time');
});

test('loadAllProducts: the entries of the index come with it, names where the generator wrote them', async () => {
  const s = server({ files: { [ALL_PRODUCTS_FILE]: allFile(catalog) } });
  const result = await loadAllProducts({ feedsUrl: BASE }, deps(s));
  assert.equal(result.fromCache, false);
  assert.ok(Array.isArray(result.categories) && result.categories.length === 1);
  assert.equal(result.categories[0].file, 'bedroom__beds.json');
});

test('loadAllProducts: every failure is a skip, never a throw', async () => {
  assert.equal((await loadAllProducts({ feedsUrl: '' }, deps(server()))).reason, 'no-url');
  assert.equal((await loadAllProducts({ feedsUrl: BASE }, deps(server({ indexStatus: 500 })))).reason, 'no-index');
  assert.equal((await loadAllProducts({ feedsUrl: BASE }, deps(server({ files: {} })))).reason, 'no-file');
  assert.equal((await loadAllProducts({ feedsUrl: BASE }, { ...deps(server()), fetchImpl: async () => { throw new Error('offline'); } })).reason, 'error');
});

test('search page: an empty phrase is not a search, the page stays as it is', async () => {
  const s = server({ files: { [ALL_PRODUCTS_FILE]: allFile(catalog) } });
  const result = await loadFeeds({ feedsUrl: BASE, pathname: '/search.php', searchTerm: '   ' }, deps(s));
  assert.equal(result.kind, 'skip');
  assert.deepEqual(s.fileRequests(), [], 'the file of all products is not loaded');
});

test('search page: without the file the page stays as it is', async () => {
  const s = server({ files: {} });
  const result = await loadFeeds({ feedsUrl: BASE, pathname: '/search.php', searchTerm: 'sofa' }, deps(s));
  assert.deepEqual([result.kind, result.reason], ['skip', 'no-file']);
});

test('the client reads no API: no request goes anywhere but the folder of the files', async () => {
  const s = server({ files: { 'bedroom__beds.json': categoryFile([product(1, 'Bed A')]) } });
  await loadFeeds(page(), deps(s));
  assert.ok(s.requests.every((r) => r.url.startsWith(`${BASE}/`) && !/graphql/i.test(r.url)));
});

// ---- the suggestions' light file (spec storefront-search-suggestions, "Suggestions read a light file of the catalog") ----
const LIGHT_FIELDS = ['id', 'name', 'sku', 'brand', 'category', 'categoryUrl', 'categories', 'facets', 'image', 'salePrice', 'price', 'url'];
const lightJson = (products, extra = {}) => ({
  format: 1, generatedAt: NOW - 3600_000, signature: SIGNATURE, fields: LIGHT_FIELDS,
  products: products.map((p) => [p.ID, p.Name, p.Sku, p.BrandName, null, p.CategoryUrl, [], [], null, null, null, `/p/${p.ID}/`]), ...extra,
});
const gz = (json) => new Uint8Array(gzipSync(Buffer.from(JSON.stringify(json))));
const BUILD = '20261112010000';
const suggestServer = (files) => server({ categories: [], files });
const indexRequests = (s) => s.requests.filter((r) => r.url.endsWith('/index.json')).length;

test('suggest: cold start reads the light file and never asks for the file of all products', async () => {
  const s = suggestServer({ [SUGGEST_FILE]: gz(lightJson([product(1, 'Gray Sofa'), product(2, 'Bed')])), [ALL_PRODUCTS_FILE]: allFile([product(1, 'Gray Sofa')]) });
  const cache = memoryCache();
  const result = await loadSuggestProducts({ feedsUrl: BASE }, deps(s, cache));
  assert.equal(result.kind, 'products');
  assert.equal(result.source, 'light');
  assert.equal(result.fromCache, false);
  assert.equal(result.build, BUILD);
  assert.deepEqual(result.products.map((p) => [p.ID, p.Name, p.DetailsUrl]), [[1, 'Gray Sofa', '/p/1/'], [2, 'Bed', '/p/2/']]);
  assert.deepEqual(s.fileRequests(), [`${BUILD}/${SUGGEST_FILE}`]);
  assert.ok(s.requests.every((r) => r.init.credentials === 'omit'));
  assert.equal(s.requests.find((r) => r.url.endsWith('/index.json')).init.cache, 'no-store');
  assert.deepEqual(cache.map.get(`feed:${BUILD}:${SUGGEST_FILE}`).products.map((p) => p.ID), [1, 2], 'stored restored, under its own key');
  assert.equal(cache.map.has(`feed:${BUILD}:${ALL_PRODUCTS_FILE}`), false);
});

test('suggest: the second call is from the cache, nothing but the index is asked', async () => {
  const s = suggestServer({ [SUGGEST_FILE]: gz(lightJson([product(1, 'Sofa')])) });
  const cache = memoryCache();
  await loadSuggestProducts({ feedsUrl: BASE }, deps(s, cache));
  s.requests.length = 0;
  const again = await loadSuggestProducts({ feedsUrl: BASE }, deps(s, cache));
  assert.equal(again.source, 'light');
  assert.equal(again.fromCache, true);
  assert.deepEqual(again.products.map((p) => p.ID), [1]);
  assert.deepEqual(s.fileRequests(), []);
});

test('suggest: a build without the light file gives the file of all products, the index asked once', async () => {
  const s = suggestServer({ [ALL_PRODUCTS_FILE]: allFile([product(1, 'Sofa'), product(2, 'Bed')]) });
  const result = await loadSuggestProducts({ feedsUrl: BASE }, deps(s));
  assert.equal(result.kind, 'products');
  assert.equal(result.source, 'all');
  assert.deepEqual(result.products.map((p) => p.ID), [1, 2]);
  assert.deepEqual(s.fileRequests(), [`${BUILD}/${SUGGEST_FILE}`, `${BUILD}/${ALL_PRODUCTS_FILE}`]);
  assert.equal(indexRequests(s), 1);
});

test('suggest: a browser that cannot unpack gzip takes the file of all products without asking for the light one', async () => {
  const s = suggestServer({ [SUGGEST_FILE]: gz(lightJson([product(1, 'Sofa')])), [ALL_PRODUCTS_FILE]: allFile([product(1, 'Sofa')]) });
  const result = await loadSuggestProducts({ feedsUrl: BASE }, deps(s, memoryCache(), { DecompressionStream: undefined }));
  assert.equal(result.source, 'all');
  assert.deepEqual(s.fileRequests(), [`${BUILD}/${ALL_PRODUCTS_FILE}`]);
});

test('suggest: the file of all products already in the cache is used, the light file is not asked', async () => {
  const s = suggestServer({ [SUGGEST_FILE]: gz(lightJson([product(1, 'Sofa')])), [ALL_PRODUCTS_FILE]: allFile([product(1, 'Sofa'), product(2, 'Bed')]) });
  const cache = memoryCache();
  await loadFeeds(page({ searchTerm: 'sofa' }), deps(s, cache)); // the shopper was on the search page
  s.requests.length = 0;
  const result = await loadSuggestProducts({ feedsUrl: BASE }, deps(s, cache));
  assert.equal(result.source, 'all');
  assert.equal(result.fromCache, true);
  assert.deepEqual(result.products.map((p) => p.ID), [1, 2]);
  assert.deepEqual(s.fileRequests(), []);
});

test('suggest: an answer the host already unpacked is read as it is', async () => {
  const plain = new TextEncoder().encode(JSON.stringify(lightJson([product(4, 'Chair')])));
  const s = suggestServer({ [SUGGEST_FILE]: plain, [ALL_PRODUCTS_FILE]: allFile([product(4, 'Chair')]) });
  const result = await loadSuggestProducts({ feedsUrl: BASE }, deps(s));
  assert.equal(result.source, 'light');
  assert.deepEqual(result.products.map((p) => p.Name), ['Chair']);
  assert.deepEqual(s.fileRequests(), [`${BUILD}/${SUGGEST_FILE}`]);
});

test('suggest: a light file that does not read, or of another build, gives the file of all products', async () => {
  const broken = [new Uint8Array([0x1f, 0x8b, 1, 2, 3]), new TextEncoder().encode('{not json'), gz(lightJson([product(1, 'Sofa')], { signature: 'other' })),
    gz(lightJson([product(1, 'Sofa')], { fields: ['name'] })), gz({ format: 1, signature: SIGNATURE })];
  for (const body of broken) {
    const s = suggestServer({ [SUGGEST_FILE]: body, [ALL_PRODUCTS_FILE]: allFile([product(9, 'Full')]) });
    const cache = memoryCache();
    const result = await loadSuggestProducts({ feedsUrl: BASE }, deps(s, cache));
    assert.equal(result.source, 'all');
    assert.deepEqual(result.products.map((p) => p.ID), [9]);
    assert.equal(cache.map.has(`feed:${BUILD}:${SUGGEST_FILE}`), false, 'nothing unreadable is stored');
  }
});

test('suggest: the search page after the suggestions still loads the full products, not the light ones', async () => {
  const s = suggestServer({ [SUGGEST_FILE]: gz(lightJson([product(1, 'Sofa')])), [ALL_PRODUCTS_FILE]: allFile([product(1, 'Sofa', { Weight: 5 })]) });
  const cache = memoryCache();
  await loadSuggestProducts({ feedsUrl: BASE }, deps(s, cache));
  const search = await loadFeeds(page({ searchTerm: 'sofa' }), deps(s, cache));
  assert.equal(search.fromCache, false);
  assert.equal(search.feed.ProductsView[0].Weight, 5);
});

test('suggest: without an index, without a url, or with a cache that fails, nothing throws', async () => {
  const noIndex = suggestServer({});
  noIndex.indexStatus = 404;
  assert.deepEqual((await loadSuggestProducts({ feedsUrl: BASE }, deps(noIndex))).reason, 'no-index');
  assert.equal((await loadSuggestProducts({ feedsUrl: '' }, deps(noIndex))).reason, 'no-url');
  const s = suggestServer({ [SUGGEST_FILE]: gz(lightJson([product(1, 'Sofa')])) });
  const failing = { get: async () => { throw new Error('blocked'); }, set: async () => { throw new Error('blocked'); } };
  const result = await loadSuggestProducts({ feedsUrl: BASE }, deps(s, failing));
  assert.equal(result.source, 'light');
});

test('suggest: no answer in time is a skip, and the request is aborted', async () => {
  const signals = [];
  const fetchImpl = (url, init) => { signals.push(init.signal); return new Promise(() => {}); };
  const result = await loadSuggestProducts({ feedsUrl: BASE }, { fetchImpl, cache: memoryCache(), timeoutMs: 20 });
  assert.equal(result.kind, 'skip');
  assert.equal(result.reason, 'timeout');
  assert.ok(signals[0].aborted);
});

test('search page: the categories of the table of contents come with the products (a search may open a category)', async () => {
  const s = server({ files: { [ALL_PRODUCTS_FILE]: allFile(catalog) } });
  const result = await loadFeeds({ feedsUrl: BASE, pathname: '/search.php', searchTerm: 'sofa' }, deps(s));
  assert.equal(result.kind, 'search');
  assert.ok(Array.isArray(result.categories));
  assert.ok(result.categories.length > 0);
});
