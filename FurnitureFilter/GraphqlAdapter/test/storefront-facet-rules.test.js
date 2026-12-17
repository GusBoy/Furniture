// The merchant's facet options (design arch-epic-freshclick-parity, "Фильтры: опции фасета", AD-24): merged values, the virtual
// On Sale / In Stock facets, the facet order, the value order, "match all" and the facet frame defaults.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { parseRules } from '../../Scripts/storefront/src/rules.js';
import {
  IN_STOCK_FACET, ON_SALE_FACET, facetLabel, isOnSale, mergeValues, orderFacetNames, prepareProducts, sortFacetValues, virtualFacets,
} from '../../Scripts/storefront/src/engine/facetrules.js';
import { computeView } from '../../Scripts/storefront/src/engine/facets.js';

const cf = (pairs) => pairs.map(([Name, Value]) => ({ Name, Value }));
const p = (ID, fields, extra = {}) => ({ ID, Name: `P${ID}`, SalePrice: 100, PriceStr: '$100.00', CustomField: cf(fields), ...extra });
const facets = (raw) => parseRules({ format: 1, facets: raw }).facets;
const view = (products, selection = new Map(), options = new Map()) => computeView(products, { selection, ranges: {}, hiddenFacets: new Set(), options });

test('mergeValues: the merchant map renames values of one facet, other facets and the products given stay untouched', () => {
  const products = [p(1, [['Color', 'Grey'], ['Material', 'Grey']]), p(2, [['Color', 'gray']]), p(3, [['Color', 'Gray']])];
  const merged = mergeValues(products, facets({ merge: { Color: { Grey: 'Gray', gray: 'Gray' } } }).merge);
  assert.deepEqual(merged.map((x) => x.CustomField.find((f) => f.Name === 'Color').Value), ['Gray', 'Gray', 'Gray']);
  assert.equal(merged[0].CustomField.find((f) => f.Name === 'Material').Value, 'Grey');
  assert.equal(products[0].CustomField[0].Value, 'Grey', 'copies, not the loaded products');
  assert.equal(mergeValues(products, new Map()), products, 'no map: the same list');
});

test('mergeValues: two merged values on one product count it once', () => {
  const merged = mergeValues([p(1, [['Color', 'Grey'], ['Color', 'Gray']])], facets({ merge: { Color: { Grey: 'Gray' } } }).merge);
  const color = view(merged).facets.find((f) => f.name === 'Color');
  assert.deepEqual(color.values.map((v) => [v.name, v.count]), [['Gray', 1]]);
});

test('isOnSale: the sale price below the base price; no base price or equal prices is not a sale', () => {
  assert.equal(isOnSale({ SalePrice: 80, PriceStr: '$100.00' }), true);
  assert.equal(isOnSale({ SalePrice: 100, PriceStr: '$100.00' }), false);
  assert.equal(isOnSale({ SalePrice: 80, PriceStr: '' }), false);
  assert.equal(isOnSale({ SalePrice: 1200, PriceStr: '$1,500.00' }), true, 'thousands separators');
});

test('virtualFacets: On Sale and In Stock are added only when switched on, with one value each, worded by the texts', () => {
  const products = [p(1, [], { SalePrice: 80 }), p(2, [], { Inventory_tracking: 'product', Inventory_level: 0 }), p(3, [])];
  assert.equal(virtualFacets(products, facets({})), products);
  const added = virtualFacets(products, facets({ onSale: true, inStock: true }));
  const valuesOf = (x, name) => x.CustomField.filter((f) => f.Name === name).map((f) => f.Value);
  assert.deepEqual(added.map((x) => valuesOf(x, ON_SALE_FACET)), [['On Sale'], [], []]);
  assert.deepEqual(added.map((x) => valuesOf(x, IN_STOCK_FACET)), [['In Stock'], [], ['In Stock']]);
  assert.equal(facetLabel(ON_SALE_FACET), 'Sale');
  assert.equal(facetLabel(IN_STOCK_FACET), 'Availability');
  assert.equal(facetLabel('Color'), 'Color');
});

test('orderFacetNames: the merchant order first, then the default order (Category, Size, then as they come)', () => {
  assert.deepEqual(orderFacetNames(['Color', 'Brand', 'Size', 'Category'], []), ['Category', 'Size', 'Color', 'Brand']);
  assert.deepEqual(orderFacetNames(['Color', 'Brand', 'Size', 'Category'], ['Brand', 'Nope', 'Color']), ['Brand', 'Color', 'Category', 'Size']);
});

test('sortFacetValues: default keeps the given order; alpha, count, custom (listed first, the rest after in default order)', () => {
  const values = [{ name: 'M', count: 1 }, { name: 'XL', count: 9 }, { name: 'S', count: 4 }, { name: 'Huge', count: 4 }];
  const names = (sort, extra = {}) => sortFacetValues(values, { sort, values: [], ...extra }).map((v) => v.name);
  assert.deepEqual(names('default'), ['M', 'XL', 'S', 'Huge']);
  assert.deepEqual(names('alpha'), ['Huge', 'M', 'S', 'XL']);
  assert.deepEqual(names('count'), ['XL', 'Huge', 'S', 'M'], 'most first, ties by name');
  assert.deepEqual(names('custom', { values: ['XL', 'S'] }), ['XL', 'S', 'M', 'Huge']);
});

test('computeView: the merchant order and value sort apply; no options behaves as 1.11.0', () => {
  const products = [p(1, [['Color', 'Red'], ['Brand', 'A']]), p(2, [['Color', 'Blue'], ['Brand', 'A']]), p(3, [['Color', 'Blue'], ['Brand', 'B']])];
  const plain = view(products);
  assert.deepEqual(plain.facets.map((f) => f.name), ['Color', 'Brand']);
  assert.deepEqual(plain.facets[0].values.map((v) => v.name), ['Blue', 'Red']);
  const f = facets({ order: ['Brand'], options: { Color: { sort: 'custom', values: ['Red'] } } });
  const ruled = computeView(products, { selection: new Map(), ranges: {}, hiddenFacets: new Set(), options: f.options, order: f.order });
  assert.deepEqual(ruled.facets.map((x) => x.name), ['Brand', 'Color']);
  assert.deepEqual(ruled.facets[1].values.map((v) => v.name), ['Red', 'Blue']);
});

test('computeView: match "all" keeps only products with every picked value, and its counts narrow with its own picks', () => {
  const products = [p(1, [['Feature', 'USB'], ['Feature', 'Recline']]), p(2, [['Feature', 'USB']]), p(3, [['Feature', 'Recline']])];
  const selection = new Map([['Feature', new Set(['USB', 'Recline'])]]);
  const any = view(products, selection);
  assert.deepEqual(any.products.map((x) => x.ID), [1, 2, 3]);
  const all = view(products, selection, facets({ options: { Feature: { match: 'all' } } }).options);
  assert.deepEqual(all.products.map((x) => x.ID), [1]);
  const one = view(products, new Map([['Feature', new Set(['USB'])]]), facets({ options: { Feature: { match: 'all' } } }).options);
  assert.deepEqual(one.facets[0].values.map((v) => [v.name, v.count]), [['Recline', 1], ['USB', 2]], 'Recline: how many of the USB products also have it');
});

test('computeView: each facet carries its frame options (single, collapsed, collapsedMobile, tooltip)', () => {
  const products = [p(1, [['Color', 'Red']])];
  const plain = view(products).facets[0];
  assert.deepEqual([plain.select, plain.collapsed, plain.collapsedMobile, plain.tooltip], ['multi', false, false, '']);
  const f = facets({ options: { Color: { select: 'single', collapsed: true, collapsedMobile: true, tooltip: 'Pick one <b>colour</b>' } } });
  const ruled = view(products, new Map(), f.options).facets[0];
  assert.deepEqual([ruled.select, ruled.collapsed, ruled.collapsedMobile], ['single', true, true]);
  assert.equal(ruled.tooltip, f.options.get('Color').tooltip);
});

test('prepareProducts: merge then virtual facets, once, from the parsed rules', () => {
  const products = [p(1, [['Color', 'Grey']], { SalePrice: 50 })];
  const out = prepareProducts(products, parseRules({ format: 1, facets: { merge: { Color: { Grey: 'Gray' } }, onSale: true } }));
  assert.deepEqual(out[0].CustomField.map((x) => [x.Name, x.Value]), [['Color', 'Gray'], [ON_SALE_FACET, 'On Sale']]);
  assert.equal(prepareProducts(products, parseRules(null)), products);
});

test('hiddenFacetsFor: the store hidden facets plus those the merchant hides in this category and below', async () => {
  const { hiddenFacetsFor } = await import('../../Scripts/storefront/src/engine/facetrules.js');
  const f = facets({ hideIn: { Size: ['/rugs/'], Brand: ['/sale/'] } });
  const base = new Set(['Material']);
  assert.deepEqual([...hiddenFacetsFor('/rugs/round/', f.hideIn, base)].sort(), ['Material', 'Size']);
  assert.deepEqual([...hiddenFacetsFor('/Rugs', f.hideIn, base)].sort(), ['Material', 'Size'], 'case and the missing slash do not matter');
  assert.deepEqual([...hiddenFacetsFor('/rugsandmore/', f.hideIn, base)], ['Material']);
  assert.equal(hiddenFacetsFor('/x/', new Map(), base), base, 'nothing to hide: the same set');
});

test('excludeFromCategory: the merchant excluded products leave a category page; none excluded is the same list', async () => {
  const { excludeFromCategory } = await import('../../Scripts/storefront/src/engine/facetrules.js');
  const products = [p(1, []), p(2, []), p(3, [])];
  assert.deepEqual(excludeFromCategory(products, [2]).map((x) => x.ID), [1, 3]);
  assert.equal(excludeFromCategory(products, []), products);
});

test('computeView: a facet carries capitalize from its option', () => {
  const f = facets({ options: { Color: { capitalize: true } } });
  assert.equal(view([p(1, [['Color', 'sea mist']])], new Map(), f.options).facets[0].capitalize, true);
  assert.equal(view([p(1, [['Color', 'sea mist']])]).facets[0].capitalize, false);
});
