import { test } from 'node:test';
import assert from 'node:assert/strict';
import { computeView, displayName, knownValues } from '../../Scripts/storefront/src/engine/facets.js';
import { inRanges, rangeBounds, parseRange } from '../../Scripts/storefront/src/engine/ranges.js';
import { defaultSortFor, pickSort, sortProducts } from '../../Scripts/storefront/src/engine/sort.js';
import { clampPage, pageSlice, pageWindow } from '../../Scripts/storefront/src/engine/paginate.js';
import { RANGES, settingsFromConfig, sortsFor } from '../../Scripts/storefront/src/config.js';

const product = (ID, fields, extra = {}) => ({
  ID, Name: `P${ID}`, SalePrice: 100 * ID, SalePriceStr: `$${100 * ID}.00`, Width: 10 * ID, WidthStr: `${10 * ID}`, Depth: 5, Height: 20 + ID,
  CustomField: Object.entries(fields).map(([Name, Value]) => ({ Name, Value })), ...extra,
});

const PRODUCTS = [
  product(1, { Brand: 'A', Color: 'Red', Category: '1Sofas' }),
  product(2, { Brand: 'A', Color: 'Blue', Category: '1Sofas' }),
  product(3, { Brand: 'B', Color: 'Red', Category: '1Chairs', Size: 'L' }),
  product(4, { Brand: 'B', Color: 'Blue', Category: '1Chairs', Dimensions: '1x1' }),
];
const base = { selection: new Map(), ranges: {}, hiddenFacets: new Set() };
const ids = (view) => view.products.map((p) => p.ID);
const counts = (view, facet) => Object.fromEntries(view.facets.find((f) => f.name === facet).values.map((v) => [v.name, v.count]));

test('no selection: every product, facets ordered Category, Size, then by appearance, dimensions are not facets', () => {
  const view = computeView(PRODUCTS, base);
  assert.deepEqual(ids(view), [1, 2, 3, 4]);
  assert.deepEqual(view.facets.map((f) => f.name), ['Category', 'Size', 'Brand', 'Color']);
  assert.deepEqual(counts(view, 'Brand'), { A: 2, B: 2 });
});

test('values inside one facet are ORed, different facets are ANDed', () => {
  const both = computeView(PRODUCTS, { ...base, selection: new Map([['Brand', new Set(['A', 'B'])]]) });
  assert.deepEqual(ids(both), [1, 2, 3, 4]);
  const narrowed = computeView(PRODUCTS, { ...base, selection: new Map([['Brand', new Set(['A', 'B'])], ['Color', new Set(['Red'])]]) });
  assert.deepEqual(ids(narrowed), [1, 3]);
});

test('sibling values of a selected facet keep their counts; other facets narrow', () => {
  const view = computeView(PRODUCTS, { ...base, selection: new Map([['Brand', new Set(['A'])]]) });
  assert.deepEqual(ids(view), [1, 2]);
  assert.deepEqual(counts(view, 'Brand'), { A: 2, B: 2 });
  assert.deepEqual(counts(view, 'Color'), { Blue: 1, Red: 1 });
  assert.deepEqual(counts(view, 'Category'), { '1Sofas': 2 }); // unselected values with no products are not returned
});

test('a selected value stays listed with zero count; checked flag is set', () => {
  const view = computeView(PRODUCTS, { ...base, selection: new Map([['Brand', new Set(['A'])], ['Category', new Set(['1Chairs'])]]) });
  assert.deepEqual(ids(view), []);
  const brand = view.facets.find((f) => f.name === 'Brand').values;
  assert.deepEqual(brand.map((v) => [v.name, v.checked]), [['A', true], ['B', false]]);
});

test('hidden facets are neither listed nor filtered on', () => {
  const view = computeView(PRODUCTS, { ...base, hiddenFacets: new Set(['Color']) });
  assert.ok(!view.facets.some((f) => f.name === 'Color'));
  assert.ok(!knownValues(PRODUCTS, new Set(['Color'])).has('Color'));
});

test('ranges narrow both the products and the facet counts, from the right field', () => {
  assert.equal(inRanges(PRODUCTS[1], { price: { min: '150', max: '' } }), true);
  assert.equal(inRanges(PRODUCTS[0], { price: { min: '150', max: '' } }), false);
  assert.equal(inRanges(PRODUCTS[0], { height: { min: '', max: '21' } }), true); // Height, not Width
  assert.equal(inRanges(PRODUCTS[3], { depth: { min: '6', max: '' } }), false);   // Depth, not Width
  const view = computeView(PRODUCTS, { ...base, ranges: { price: { min: '150', max: '350' } } });
  assert.deepEqual(ids(view), [2, 3]);
  assert.deepEqual(counts(view, 'Brand'), { A: 1, B: 1 });
});

test('range bounds: labels from the text fields, empty when all zero', () => {
  const price = rangeBounds(PRODUCTS, RANGES[0]);
  assert.equal(price.label, 'Price Range: $100.00 - $400.00');
  assert.deepEqual([price.min, price.max, price.empty], [100, 400, false]);
  assert.equal(rangeBounds([], RANGES[0]), null);
  assert.equal(rangeBounds([product(0, {}, { Weight: 0, WeightStr: '0' })], RANGES[4]).empty, true);
  assert.deepEqual(parseRange('10-'), { min: '10', max: '' });
  assert.equal(parseRange('nonsense'), null);
});

test('sorting returns a copy and keeps the order for an unknown sort', () => {
  assert.deepEqual(sortProducts(PRODUCTS, 'pricedesc').map((p) => p.ID), [4, 3, 2, 1]);
  assert.deepEqual(sortProducts(PRODUCTS, 'alphaasc').map((p) => p.ID), [1, 2, 3, 4]);
  assert.deepEqual(sortProducts(PRODUCTS, 'nope').map((p) => p.ID), [1, 2, 3, 4]);
});

test('pagination: 12 per page, page clamped, link window', () => {
  const items = Array.from({ length: 30 }, (_, i) => i);
  assert.equal(pageSlice(items, 3).length, 6);
  assert.equal(clampPage(9, 30), 3);
  assert.equal(clampPage('x', 30), 1);
  assert.equal(clampPage(5, 0), 1);
  assert.deepEqual(pageWindow(1, 3), [1, 2, 3]);
  assert.deepEqual(pageWindow(20, 40).length, 18);
});

test('settings: sorting falls back, ranges and hidden facets', () => {
  const s = settingsFromConfig({ On: true, sorting: 'weird', ranges: ['Price ', 'Width'], hiddenFacets: ['Brand'] });
  assert.equal(s.sort, 'featured');
  assert.deepEqual([...s.tickedRanges], ['price', 'width']);
  assert.ok(s.hiddenFacets.has('Brand'));
  assert.equal(settingsFromConfig({}).on, false);
});

test('settings: the keyword box of a category is on unless the config says false', () => {
  assert.equal(settingsFromConfig({ On: true }).categorySearch, true, 'no field: on');
  assert.equal(settingsFromConfig({ On: true, categorySearch: true }).categorySearch, true);
  assert.equal(settingsFromConfig({ On: true, categorySearch: false }).categorySearch, false);
  for (const stray of ['false', 0, null, '', 'no']) assert.equal(settingsFromConfig({ On: true, categorySearch: stray }).categorySearch, true, `only a real false turns it off: ${JSON.stringify(stray)}`);
});

test('settings: loadMore only a real true turns it on', () => {
  assert.equal(settingsFromConfig({ On: true }).loadMore, false, 'no field: off');
  assert.equal(settingsFromConfig({ On: true, loadMore: false }).loadMore, false);
  assert.equal(settingsFromConfig({ On: true, loadMore: true }).loadMore, true);
  for (const stray of ['true', 1, null, '', 'yes']) assert.equal(settingsFromConfig({ On: true, loadMore: stray }).loadMore, false, `only a real true turns it on: ${JSON.stringify(stray)}`);
});

test('settings: outOfStock is end/hide/off, default and unknown values fall back to end', () => {
  assert.equal(settingsFromConfig({ On: true }).outOfStock, 'end', 'no field: end');
  for (const mode of ['end', 'hide', 'off']) assert.equal(settingsFromConfig({ On: true, outOfStock: mode }).outOfStock, mode);
  for (const junk of ['End', 'HIDE', 'nope', 1, null, '']) assert.equal(settingsFromConfig({ On: true, outOfStock: junk }).outOfStock, 'end', JSON.stringify(junk));
});

test('settings: outOfStockLabel defaults to "Out of stock", rejects garbage, is cut to 40 characters', () => {
  assert.equal(settingsFromConfig({ On: true }).outOfStockLabel, 'Out of stock');
  assert.equal(settingsFromConfig({ On: true, outOfStockLabel: 'Sold out' }).outOfStockLabel, 'Sold out');
  for (const junk of [123, null, '', '   ']) assert.equal(settingsFromConfig({ On: true, outOfStockLabel: junk }).outOfStockLabel, 'Out of stock', JSON.stringify(junk));
  const long = 'x'.repeat(60);
  const label = settingsFromConfig({ On: true, outOfStockLabel: long }).outOfStockLabel;
  assert.equal(label, long.slice(0, 40));
  assert.equal(label.length, 40);
});

test('settings: suggestions under the search box are off unless the config says true', () => {
  assert.equal(settingsFromConfig({ On: true }).searchSuggestions, false, 'no field: off');
  assert.equal(settingsFromConfig({ On: true, searchSuggestions: false }).searchSuggestions, false);
  assert.equal(settingsFromConfig({ On: true, searchSuggestions: true }).searchSuggestions, true);
  for (const stray of ['true', 1, null, '', 'yes']) assert.equal(settingsFromConfig({ On: true, searchSuggestions: stray }).searchSuggestions, false, `only a real true turns it on: ${JSON.stringify(stray)}`);
});

test('Category values lose their sort digit, other facets keep theirs', () => {
  assert.equal(displayName('Category', '1Sofas'), 'Sofas');
  assert.equal(displayName('Size', '10 Piece'), '10 Piece');
});

// ---- "Relevance" (search page)

test('sort: relevance keeps the order the products come in (the search order), like an unknown sort', () => {
  const list = [{ ID: 3, Name: 'C', SalePrice: 1 }, { ID: 1, Name: 'A', SalePrice: 3 }, { ID: 2, Name: 'B', SalePrice: 2 }];
  assert.deepEqual(sortProducts(list, 'relevance').map((p) => p.ID), [3, 1, 2]);
  assert.deepEqual(sortProducts(list, 'priceasc').map((p) => p.ID), [3, 2, 1]);
  assert.notEqual(sortProducts(list, 'relevance'), list, 'a copy');
});

test('pickSort: relevance by default on the search page, the merchant sort on a category, the address wins when offered', () => {
  assert.equal(defaultSortFor(true, 'featured'), 'relevance');
  assert.equal(defaultSortFor(false, 'featured'), 'featured');
  assert.equal(pickSort(null, { search: true, merchantSort: 'featured' }), 'relevance');
  assert.equal(pickSort('priceasc', { search: true, merchantSort: 'featured' }), 'priceasc');
  assert.equal(pickSort('relevance', { search: false, merchantSort: 'bestselling' }), 'bestselling', 'no Relevance on a category');
  assert.equal(pickSort('nonsense', { search: false, merchantSort: 'alphaasc' }), 'alphaasc');
  assert.deepEqual(sortsFor(true).map((s) => s.value)[0], 'relevance');
  assert.ok(!sortsFor(false).some((s) => s.value === 'relevance'));
});

test('pagination: the merchant page size (rules.json grid.perPage) replaces 12 everywhere', async () => {
  const { clampPage: clamp, pageCount, pageSlice: slice, shownSlice } = await import('../../Scripts/storefront/src/engine/paginate.js');
  const items = Array.from({ length: 50 }, (_, i) => i);
  assert.equal(pageCount(50, 24), 3);
  assert.deepEqual(slice(items, 2, 24), items.slice(24, 48));
  assert.equal(shownSlice(items, 2, 24).length, 48);
  assert.equal(clamp(9, 50, 24), 3);
  assert.equal(pageCount(50), 5, 'no size: 12 as before');
});
