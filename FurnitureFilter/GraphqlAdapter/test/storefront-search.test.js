// The search page's search (Scripts/storefront/src/search): one test per scenario of spec storefront-search, on hand-made products,
// plus the index cache and a run on real orange5 products.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { buildSearchIndex, loadSearchIndex, searchIndexKey, SEARCH_INDEX_FORMAT } from '../../Scripts/storefront/src/search/index.js';
import { queryWords, searchCatalog, typosFor } from '../../Scripts/storefront/src/search/query.js';
import { runSearch } from '../../Scripts/storefront/src/search/page.js';
import { searchProducts } from '../../Scripts/storefront/src/feeds.js';
import { settingsFromConfig, synonymsFromConfig } from '../../Scripts/storefront/src/config.js';
import { reportSearch, searchTermForAnalytics } from '../../Scripts/storefront/src/search/analytics.js';

const product = (ID, Name, extra = {}, fields = {}) => ({
  ID, Name, Sku: `SKU-${ID}`, BrandName: 'Acme', Category: 'Living Room', CategoryUrl: '/living-room/',
  CustomField: Object.entries(fields).map(([n, Value]) => ({ Name: n, Value })), ...extra,
});

const catalog = [
  product(1, 'Bed, King, Gray', { Category: 'Beds', CategoryUrl: '/bedroom/beds/' }, { Color: 'Gray' }),
  product(2, 'Gray Sofa', {}, { Color: 'Gray', Material: 'Fabric' }),
  product(3, 'Oak Nightstand', { Category: 'Nightstands', CategoryUrl: '/bedroom/nightstands/' }, { Color: 'Brown' }),
  product(4, 'Gray Nightstand', { Category: 'Nightstands', CategoryUrl: '/bedroom/nightstands/' }, { Color: 'Gray' }),
  product(5, 'Redwood Sofa', {}, { Color: 'Brown' }),
  product(6, 'Leather Sofa', { Sku: 'B123-31' }, { Color: 'Black' }),
  product(7, 'Accent Chair', { Sku: 'XX23-3Q', Category: 'Sofas', CategoryUrl: '/living-room/sofas/' }, { Color: 'Blue' }),
  product(8, 'Modular Sectional', {}, { Color: 'Gray', Material: 'Leather' }),
  product(9, 'Bdx Lamp', { Category: 'Lighting', CategoryUrl: '/lighting/' }),
  product(10, 'Coffee Table', {}, { Color: 'Brown' }),
  product(0, 'Not a product'),
];

const index = buildSearchIndex(catalog);
const ids = (phrase, options) => searchCatalog(index, catalog, phrase, options).products.map((p) => p.ID);
const has = (phrase, id, options) => ids(phrase, options).includes(id);

// ---- Search matches words in any order

test('words in another order find the product', () => {
  assert.ok(has('king bed', 1));
  assert.ok(has('bed king', 1));
});

test('an empty query gives every product of the file, in file order, without entries that are not products', () => {
  assert.deepEqual(ids(''), [1, 2, 3, 4, 5, 6, 7, 8, 9, 10]);
  assert.deepEqual(ids('   '), [1, 2, 3, 4, 5, 6, 7, 8, 9, 10]);
});

test('letter case and punctuation of the query do not matter', () => {
  assert.deepEqual(queryWords(' "King",  BED. '), ['king', 'bed']);
  assert.ok(has('KING, BED', 1));
});

// ---- The last word matches word beginnings

test('an unfinished last word finds words that begin with it', () => {
  assert.deepEqual(ids('gray nightst'), [4]);
});

test('an earlier word is not a beginning: red does not find Redwood', () => {
  const sofas = [product(1, 'Redwood Sofa'), product(2, 'Red Sofa'), product(3, 'Gray Sofa')];
  const found = searchCatalog(buildSearchIndex(sofas), sofas, 'red sofa');
  assert.deepEqual(found.products.map((p) => p.ID), [2]);
  assert.equal(found.partial, false);
});

test('the last word alone may be a beginning: red finds Redwood', () => {
  assert.ok(has('red', 5));
});

// ---- Search tolerates typos in product names

test('one typo in a word of 4 letters or more', () => {
  assert.ok(has('sofs', 2));
  assert.ok(has('sectionl', 8));
});

test('two typos in a word of 8 letters or more', () => {
  assert.equal(typosFor('nightsatnd'), 2);
  assert.ok(has('nightsatnd', 3));
});

test('a word shorter than 4 letters is not fuzzy: bd finds only words beginning with bd', () => {
  assert.deepEqual(ids('bd'), [9]);
  assert.equal(typosFor('bed'), 0);
});

test('typos are forgiven in the name only, not in brand, category or facet values', () => {
  // `fabrik` is one edit from the Material value Fabric: not found through the facet
  assert.deepEqual(ids('fabrik'), []);
  assert.ok(has('fabric', 2));
});

// ---- SKU matches only exactly or by its beginning

test('a SKU typed in full finds the product, first', () => {
  assert.equal(ids('b123-31')[0], 6);
  assert.equal(ids('B123-31')[0], 6);
});

test('the beginning of a SKU finds the product, any word of the query', () => {
  assert.ok(has('b123', 6));
  assert.ok(has('b123 leather', 6));
});

test('a part from the middle of a SKU does not find the product', () => {
  assert.ok(!has('23-3', 7));
});

test('a typo in a SKU does not find the product', () => {
  assert.ok(!has('b124-31', 6));
});

// ---- All words first, any word as a fallback

test('every word found: only products with all words', () => {
  const found = searchCatalog(index, catalog, 'gray sofa');
  assert.deepEqual(found.products.map((p) => p.ID), [2]);
  assert.equal(found.partial, false);
});

test('no product has every word: products with any word, marked partial', () => {
  const found = searchCatalog(index, catalog, 'gray hammock');
  assert.equal(found.partial, true);
  assert.deepEqual(new Set(found.products.map((p) => p.ID)), new Set([1, 2, 4, 8]));
});

test('one word without results is not partial', () => {
  const found = searchCatalog(index, catalog, 'hammock');
  assert.deepEqual(found, { products: [], partial: false });
});

// ---- Facet values are searchable

test('words in different fields: name and the Color facet', () => {
  assert.ok(has('sectional gray', 8));
  // Leather is the Material of the sectional and the name of product 6
  assert.deepEqual(new Set(ids('leather')), new Set([6, 8]));
});

// ---- Name and SKU weigh more than brand and category

test('a word in the name ranks above the same word only in the category', () => {
  const order = ids('sofa');
  assert.ok(order.includes(7), 'the chair is in the Sofas category');
  for (const named of [2, 5, 6]) assert.ok(order.indexOf(named) < order.indexOf(7), `product ${named} above the chair`);
});

test('an exact word ranks above a typo', () => {
  const small = [product(1, 'Sofs Pillow'), product(2, 'Sofa Pillow')];
  const order = searchCatalog(buildSearchIndex(small), small, 'sofa').products.map((p) => p.ID);
  assert.deepEqual(order, [2, 1]);
});

test('equal scores keep the order of the file', () => {
  const twins = [product(5, 'Gray Chair'), product(3, 'Gray Chair'), product(9, 'Gray Chair')];
  assert.deepEqual(searchCatalog(buildSearchIndex(twins), twins, 'chair').products.map((p) => p.ID), [5, 3, 9]);
});

// ---- Merchant synonyms widen the query

test('a word of a synonym group finds products with another word of the group', () => {
  const synonyms = [['couch', 'sofa']];
  assert.deepEqual(ids('couch'), []);
  assert.ok(has('couch', 2, { synonyms }));
  assert.ok(has('gray couch', 2, { synonyms }));
  assert.deepEqual(ids('gray couch', { synonyms }), [2]);
});

test('synonyms follow the typo rule and a group entry of several words needs all of them', () => {
  assert.ok(has('couch', 2, { synonyms: [['couch', 'sofs']] }), 'sofs is one edit from Sofa');
  assert.deepEqual(new Set(ids('nightstand', { synonyms: [['nightstand', 'coffee table']] })), new Set([3, 4, 10]));
  assert.ok(!has('nightstand', 6, { synonyms: [['nightstand', 'coffee table']] }));
});

test('a config without synonyms or with junk in them searches as without synonyms', () => {
  assert.deepEqual(settingsFromConfig({ On: true }).synonyms, []);
  for (const junk of [null, 'couch,sofa', [['couch', 1]], ['couch', 'sofa'], { couch: 'sofa' }]) {
    assert.deepEqual(synonymsFromConfig(junk), [], JSON.stringify(junk));
  }
  assert.deepEqual(synonymsFromConfig([[' Couch ', 'SOFA', 'couch'], ['alone'], []]), [['couch', 'sofa']]);
  assert.deepEqual(ids('couch', { synonyms: synonymsFromConfig('junk') }), []);
});

// ---- Search index is reused within a build

function memoryCache() {
  const map = new Map();
  return { map, get: async (k) => (map.has(k) ? map.get(k) : null), set: async (k, v) => { map.set(k, v); return true; } };
}

test('the index is stored per build and the cached one finds the same as a fresh one', async () => {
  const cache = memoryCache();
  const first = await loadSearchIndex(catalog, 'b1', cache);
  assert.equal(first.fromCache, false);
  assert.equal(await first.stored, true);
  assert.ok(cache.map.has(searchIndexKey('b1')));
  assert.equal(searchIndexKey('b1'), `search:b1:v${SEARCH_INDEX_FORMAT}`);

  const second = await loadSearchIndex(catalog, 'b1', cache);
  assert.equal(second.fromCache, true);
  assert.equal(await second.stored, false, 'an index from the cache is not stored again');
  for (const phrase of ['gray sofa', 'sofs', 'b123', 'gray nightst', 'gray hammock', 'leather']) {
    assert.deepEqual(searchCatalog(second.index, catalog, phrase), searchCatalog(first.index, catalog, phrase), phrase);
  }

  const otherBuild = await loadSearchIndex(catalog, 'b2', cache);
  assert.equal(otherBuild.fromCache, false);
});

test('a broken, foreign or failing cache only means building again', async () => {
  const broken = memoryCache();
  broken.map.set(searchIndexKey('b1'), '{not json');
  assert.equal((await loadSearchIndex(catalog, 'b1', broken)).fromCache, false);

  const stale = memoryCache();
  await (await loadSearchIndex(catalog.slice(0, 3), 'b1', stale)).stored; // an index of other products under the same key
  const rebuilt = await loadSearchIndex(catalog, 'b1', stale);
  assert.equal(rebuilt.fromCache, false);
  assert.equal(rebuilt.index.documentCount, 10);

  const failing = { get: async () => { throw new Error('boom'); }, set: async () => { throw new Error('boom'); } };
  const found = await loadSearchIndex(catalog, 'b1', failing);
  assert.deepEqual(searchCatalog(found.index, catalog, 'gray sofa').products.map((p) => p.ID), [2]);
  assert.equal(await found.stored, false);

  const none = await loadSearchIndex(catalog, 'b1', undefined);
  assert.equal(none.fromCache, false);
});

test('a built index is stored only after the answer, not before it', async () => {
  const cache = memoryCache();
  const later = [];
  const { index, stored } = await loadSearchIndex(catalog, 'b1', cache, { defer: (task) => later.push(task) });
  assert.equal(index.documentCount, 10);
  assert.equal(cache.map.size, 0, 'nothing stored while the page still waits for its results');
  later.forEach((task) => task());
  assert.equal(await stored, true);
  assert.ok(cache.map.has(searchIndexKey('b1')));
});

// ---- the search step of the page (main.js -> runSearch)

test('runSearch: products picked and ordered by the new search, with the time and the source of the index', async () => {
  const cache = memoryCache();
  const first = await runSearch({ products: catalog, searchTerm: 'gray sofa', build: 'b1' }, { cache });
  assert.deepEqual(first.products.map((p) => p.ID), [2]);
  assert.deepEqual([first.partial, first.fallback, first.indexFromCache], [false, false, false]);
  assert.ok(Number.isInteger(first.searchMs) && first.searchMs >= 0);
  const partial = await runSearch({ products: catalog, searchTerm: 'gray hammock', build: 'b1', synonyms: [] }, { cache });
  assert.equal(partial.partial, true);
  const withSynonyms = await runSearch({ products: catalog, searchTerm: 'couch', build: 'b1', synonyms: [['couch', 'sofa']] }, { cache });
  assert.ok(withSynonyms.products.some((p) => p.ID === 2));
});

test('runSearch: when the new search throws, the old search picks the products and the error is reported', async () => {
  const reported = [];
  const report = (error, context) => reported.push([error.message, context.stage]);
  const broken = await runSearch({ products: catalog, searchTerm: 'Gray Sofa', build: 'b1' },
    { search: () => { throw new Error('query failed'); }, report });
  assert.equal(broken.fallback, true);
  assert.deepEqual(broken.products.map((p) => p.ID), searchProducts(catalog, 'Gray Sofa').map((p) => p.ID));
  assert.deepEqual(reported, [['query failed', 'search']]);

  const noIndex = await runSearch({ products: catalog, searchTerm: 'sofa', build: 'b1' },
    { loadIndex: async () => { throw new Error('no index'); }, report: () => { throw new Error('the log is down too'); } });
  assert.equal(noIndex.fallback, true);
  assert.deepEqual(noIndex.products.map((p) => p.ID), searchProducts(catalog, 'sofa').map((p) => p.ID));
});

// ---- real data

test('orange5 products: SKU, words in any order, typo, unfinished last word', () => {
  const real = JSON.parse(readFileSync(new URL('./fixtures/orange5-products.feed.json', import.meta.url), 'utf8'));
  const realIndex = buildSearchIndex(real);
  const find = (phrase) => searchCatalog(realIndex, real, phrase).products;
  const table = real.find((p) => p.Sku === 'RR139495YY');
  assert.equal(find('rr139495yy')[0].ID, table.ID);
  assert.equal(find('rr1394')[0].ID, table.ID);
  assert.ok(find('table dining').some((p) => p.ID === table.ID));
  assert.ok(find('dinin table lync').some((p) => p.ID === table.ID), 'dinin is one edit from dining; lync is the unfinished last word');
  assert.ok(find('sofa').length > 0 && find('sofa').every((p) => /sofa/i.test(`${p.Name} ${p.Category} ${p.CategoryUrl}`) || p.CustomField.some((f) => /sofa/i.test(f.Value))));
});

// ---- analytics: spec "Each search is reported to the store analytics", "Search is also sent through gtag when the page has it"

test('analytics: one search event in a new dataLayer, phrase tidied and cut to 100 characters', () => {
  const win = {};
  assert.equal(reportSearch({ searchTerm: 'hammock', resultsCount: 0 }, win), true);
  assert.deepEqual(win.dataLayer, [{ event: 'search', search_term: 'hammock', results_count: 0 }]);
  assert.equal(searchTermForAnalytics('  gray \n  sofa '), 'gray sofa');
  assert.equal(searchTermForAnalytics('x'.repeat(150)).length, 100);
});

test('analytics: an existing dataLayer keeps its entries; a second report on the same page adds nothing', () => {
  const win = { dataLayer: [{ event: 'gtm.js' }] };
  reportSearch({ searchTerm: 'sofa', resultsCount: 12 }, win);
  assert.equal(reportSearch({ searchTerm: 'sofa', resultsCount: 3 }, win), false);
  assert.deepEqual(win.dataLayer, [{ event: 'gtm.js' }, { event: 'search', search_term: 'sofa', results_count: 12 }]);
});

test('analytics: facets, sorts and pages send no event (the controller never reports)', () => {
  const app = readFileSync(new URL('../../Scripts/storefront/src/app.js', import.meta.url), 'utf8');
  assert.doesNotMatch(app, /analytics|reportSearch|dataLayer|gtag/);
  const main = readFileSync(new URL('../../Scripts/storefront/src/main.js', import.meta.url), 'utf8');
  assert.equal(main.match(/reportSearch\(/g).length, 1);
});

test('analytics: gtag gets the same values; without gtag or with it switched off only dataLayer', () => {
  const calls = [];
  const win = { gtag: (...args) => calls.push(args) };
  reportSearch({ searchTerm: ' sofa ', resultsCount: 7 }, win);
  assert.deepEqual(calls, [['event', 'search', { search_term: 'sofa', results_count: 7 }]]);

  const off = { gtag: (...args) => calls.push(args) };
  reportSearch({ searchTerm: 'sofa', resultsCount: 7 }, off, { sendGtag: false });
  assert.equal(calls.length, 1);
  assert.equal(off.dataLayer.length, 1);

  const none = { gtag: 'not a function' };
  assert.doesNotThrow(() => reportSearch({ searchTerm: 'sofa', resultsCount: 7 }, none));
  assert.equal(none.dataLayer.length, 1);
});

test('analytics: a gtag or dataLayer that throws does not throw out of the report', () => {
  const win = { gtag: () => { throw new Error('gtag broke'); } };
  assert.doesNotThrow(() => reportSearch({ searchTerm: 'sofa', resultsCount: 1 }, win));
  assert.equal(win.dataLayer.length, 1);

  const calls = [];
  const frozen = { dataLayer: Object.freeze([]), gtag: (...args) => calls.push(args) };
  assert.doesNotThrow(() => reportSearch({ searchTerm: 'sofa', resultsCount: 1 }, frozen));
  assert.equal(calls.length, 1);
  assert.doesNotThrow(() => reportSearch({ searchTerm: 'sofa', resultsCount: 1 }, undefined));
});
