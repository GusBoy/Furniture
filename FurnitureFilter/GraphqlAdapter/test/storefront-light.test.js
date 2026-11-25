import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { CATEGORY_FIELD, FACET_FIELD, lightProducts } from '../../Scripts/storefront/src/search/lightproducts.js';
import { buildSearchIndex, fieldOf } from '../../Scripts/storefront/src/search/index.js';
import { findProducts } from '../../Scripts/storefront/src/search/page.js';
import { buildVocabulary } from '../../Scripts/storefront/src/search/suggest.js';
import { suggestionsHtml } from '../../Scripts/storefront/src/view/suggestions.js';

const fixture = (name) => JSON.parse(readFileSync(new URL(`./fixtures/${name}`, import.meta.url), 'utf8'));
const FIELDS = ['id', 'name', 'sku', 'brand', 'category', 'categoryUrl', 'categories', 'facets', 'image', 'salePrice', 'price', 'url'];
const file = (products, fields = FIELDS) => ({ format: 1, generatedAt: 1, signature: 'rest-1', fields, products });
const row = (id, extra = {}) => {
  const values = { id, name: `Sofa ${id}`, sku: `S-${id}`, brand: 'Ashley', category: 'Living Room', categoryUrl: '/living-room',
    categories: ['Living Room', 'Sofas'], facets: ['Gray', 'Modern'], image: `https://cdn/x/${id}.jpg`, salePrice: '99.00', price: '$99.00', url: `/sofa-${id}/`, ...extra };
  return FIELDS.map((f) => values[f]);
};

test('light: every field comes back under the member the search and the panel read', () => {
  const [p] = lightProducts(file([row(7)]));
  assert.deepEqual(p, {
    ID: 7, Name: 'Sofa 7', Sku: 'S-7', BrandName: 'Ashley', Category: 'Living Room', CategoryUrl: '/living-room',
    CustomField: [
      { Name: CATEGORY_FIELD, Value: 'Living Room' }, { Name: CATEGORY_FIELD, Value: 'Sofas' },
      { Name: FACET_FIELD, Value: 'Gray' }, { Name: FACET_FIELD, Value: 'Modern' },
    ],
    Image: 'https://cdn/x/7.jpg', SalePriceStr: '99.00', PriceStr: '$99.00', DetailsUrl: '/sofa-7/',
  });
});

test('light: the products keep the file\'s order', () => {
  assert.deepEqual(lightProducts(file([row(3), row(1), row(2)])).map((p) => p.ID), [3, 1, 2]);
});

test('light: categories and facets are what the index reads as category and facets', () => {
  const [p] = lightProducts(file([row(7)]));
  assert.equal(fieldOf(p, 'category'), 'Living Room /living-room Living Room Sofas');
  assert.equal(fieldOf(p, 'facets'), 'Gray Modern');
});

test('light: an unknown field is skipped, the order of fields comes from the file', () => {
  const fields = ['url', 'extra', 'id', 'name', 'facets'];
  const [p] = lightProducts(file([['/a/', { any: 1 }, 5, 'Chair', ['Red']]], fields));
  assert.deepEqual(p, { DetailsUrl: '/a/', ID: 5, Name: 'Chair', CustomField: [{ Name: FACET_FIELD, Value: 'Red' }] });
});

test('light: empty lists and missing texts stay empty', () => {
  const [p] = lightProducts(file([row(7, { categories: [], facets: null, image: null })]));
  assert.deepEqual(p.CustomField, []);
  assert.equal(p.Image, null);
  assert.equal(fieldOf(p, 'facets'), '');
});

test('light: a file of another shape throws', () => {
  for (const bad of [null, 'text', {}, file([row(1)], 'id'), file([row(1)], ['name']), { fields: FIELDS, products: {} },
    file([{ id: 1 }]), file([row(1, { facets: 'Gray' })]), file([row(1)], [1, 2])]) {
    assert.throws(() => lightProducts(bad), /light file/, JSON.stringify(bad)?.slice(0, 80));
  }
});

test('light: the sample of orange5 comes back as the full products\' fields', () => {
  const full = fixture('orange5-products.feed.json');
  const light = lightProducts(fixture('orange5-suggest.sample.json'));
  assert.equal(light.length, full.length);
  light.forEach((p, i) => {
    const f = full[i];
    assert.equal(p.ID, f.ID);
    for (const m of ['Name', 'Sku', 'BrandName', 'Category', 'CategoryUrl', 'Image', 'SalePriceStr', 'PriceStr', 'DetailsUrl']) assert.equal(p[m], f[m], `${f.ID} ${m}`);
    for (const field of ['name', 'sku', 'brand', 'category', 'facets']) assert.equal(fieldOf(p, field), fieldOf(f, field), `${f.ID} ${field}`);
  });
});

// ---- the light file gives the same suggestions as the full file (spec storefront-search-suggestions)

test('light: on orange5 the light products give the same suggestions as the full ones', () => {
  const full = fixture('orange5-products.feed.json');
  const light = lightProducts(fixture('orange5-suggest.sample.json'));
  const fullIndex = buildSearchIndex(full);
  const lightIndex = buildSearchIndex(light);
  const fullWords = buildVocabulary(full);
  const lightWords = buildVocabulary(light);
  assert.deepEqual([...lightWords].sort(), [...fullWords].sort(), 'the same dictionary for "Did you mean"');
  const synonyms = [['couch', 'sofa']];
  const categories = [{ path: '/living-room', file: 'living-room.json', products: 80, name: 'Living Room' }];
  const phrases = ['sof', 'sofa', 'gray sofa', 'couch', 'gray couch', 'B742', 'rr1394', 'RR139495YY', 'drser', 'dinin table', 'table dining lync',
    'recliner', 'sectional gray', 'ashley', 'blue', 'living room', 'the dining chair', 'zzqx', 'sofa zzqx'];
  for (const phrase of phrases) {
    const a = findProducts(fullIndex, full, phrase, { synonyms, vocabulary: fullWords });
    const b = findProducts(lightIndex, light, phrase, { synonyms, vocabulary: lightWords });
    assert.deepEqual(b.found.products.map((p) => p.ID), a.found.products.map((p) => p.ID), phrase);
    assert.equal(b.found.partial, a.found.partial, phrase);
    assert.equal(b.corrected, a.corrected, phrase);
    const panel = (r) => suggestionsHtml({ phrase, products: r.found.products, total: r.found.products.length, categories, corrected: r.corrected }).html;
    assert.equal(panel(b), panel(a), `${phrase}: the same panel (links, pictures, names, prices, All results (N))`);
  }
  const found = (phrase) => findProducts(lightIndex, light, phrase, { synonyms, vocabulary: lightWords });
  assert.ok(found('sof').found.products.length > 0 && found('couch').found.products.length > 0 && found('rr1394').found.products.length > 0, 'the phrases do find something');
  assert.equal(found('drser').corrected, 'dresser');
  assert.equal(found('zzqx').found.products.length, 0);
});
