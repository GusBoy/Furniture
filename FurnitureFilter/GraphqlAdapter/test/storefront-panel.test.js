import { test } from 'node:test';
import assert from 'node:assert/strict';
import { computeView } from '../../Scripts/storefront/src/engine/facets.js';
import { compareValues } from '../../Scripts/storefront/src/engine/order.js';
import { activeChips } from '../../Scripts/storefront/src/engine/chips.js';
import { colorOf } from '../../Scripts/storefront/src/view/swatch.js';
import { rangeBounds, rangeFromInputs } from '../../Scripts/storefront/src/engine/ranges.js';
import { productsWithout } from '../../Scripts/storefront/src/engine/facets.js';
import { RANGES } from '../../Scripts/storefront/src/config.js';
import { sortHtml } from '../../Scripts/storefront/src/view/sidebar.js';
import { writeUrlState } from '../../Scripts/storefront/src/urlstate.js';
import { PARTIAL_NOTE, searchHeadingHtml } from '../../Scripts/storefront/src/view/heading.js';

const sorted = (facet, values) => [...values].sort((a, b) => compareValues(facet, a, b));
const CSS_COLORS = new Set(['white', 'gray', 'brown', 'blue', 'red', 'antiquewhite', 'black']);
const supports = (_prop, value) => CSS_COLORS.has(value);

test('order: sizes go by size, unknown sizes after the known ones', () => {
  assert.deepEqual(sorted('Size', ['XL', 'S', 'M', 'L', 'XS']), ['XS', 'S', 'M', 'L', 'XL']);
  assert.deepEqual(sorted('Size', ['XXXL', 'XXL', 'XL', 'XXS', 'xs']), ['XXS', 'xs', 'XL', 'XXL', 'XXXL']);
  assert.deepEqual(sorted('Size', ['Queen', 'M', 'King', 'S']), ['S', 'M', 'King', 'Queen']);
});

test('order: numbers compare as numbers, case is ignored, ties are decided by code', () => {
  assert.deepEqual(sorted('Width', ['10 in', '2 in', '5 in']), ['2 in', '5 in', '10 in']);
  assert.deepEqual(sorted('Brand', ['beta', 'Alpha', 'Gamma']), ['Alpha', 'beta', 'Gamma']);
  assert.notEqual(compareValues('Brand', 'abc', 'ABC'), 0);
  assert.equal(compareValues('Brand', 'abc', 'ABC'), -compareValues('Brand', 'ABC', 'abc'));
  assert.deepEqual(sorted('Category', ['1Sofas', '1Chairs', '1Beds']), ['1Beds', '1Chairs', '1Sofas']);
});

test('order: computeView uses it and keeps products and counts', () => {
  const product = (ID, fields) => ({ ID, Name: `P${ID}`, CustomField: Object.entries(fields).map(([Name, Value]) => ({ Name, Value })) });
  const products = [product(1, { Size: 'XL' }), product(2, { Size: 'S' }), product(3, { Size: 'XL' }), product(4, { Size: 'M' })];
  const view = computeView(products, { selection: new Map(), ranges: {}, hiddenFacets: new Set() });
  assert.deepEqual(view.facets[0].values.map((v) => [v.name, v.count]), [['S', 1], ['M', 1], ['XL', 2]]);
  assert.deepEqual(view.products.map((p) => p.ID), [1, 2, 3, 4]);
});

test('colorOf: CSS names, furniture names, compound names, unknown', () => {
  assert.deepEqual(colorOf('White', supports), ['white']);
  assert.deepEqual(colorOf('Antique White', supports), ['#faebd7']);
  assert.deepEqual(colorOf('Warm Gray', supports), ['#a8a29e']);
  assert.deepEqual(colorOf('Light Brown/White', supports), ['#b5835a', 'white']);
  assert.deepEqual(colorOf('Dark Blue', supports), ['blue']); // last word
  assert.deepEqual(colorOf('White & White', supports), ['white']);
  assert.equal(colorOf('Two-tone', supports), null);
  assert.equal(colorOf('', supports), null);
  assert.equal(colorOf('White', undefined), null); // no browser CSS in node: nothing is guessed
});

test('chips: empty, values, ranges with one or two ends', () => {
  assert.deepEqual(activeChips(new Map(), {}), []);
  const chips = activeChips(new Map([['Color', new Set(['Blue', 'Red'])], ['Category', new Set(['1Sofas'])]]), {});
  assert.deepEqual(chips, [
    { type: 'value', facet: 'Color', value: 'Blue', label: 'Blue' },
    { type: 'value', facet: 'Color', value: 'Red', label: 'Red' },
    { type: 'value', facet: 'Category', value: '1Sofas', label: 'Sofas' },
  ]);
  const ranges = activeChips(new Map(), { price: { min: '100', max: '300' }, width: { min: '', max: '40' }, depth: { min: '5', max: '' }, height: { min: '', max: '' } });
  assert.deepEqual(ranges.map((c) => [c.name, c.label]), [
    ['price', 'Price: $100 - $300'], ['width', 'Width: up to 40'], ['depth', 'Depth: from 5'],
  ]);
});

test('rangeFromInputs: an end on its bound limits nothing, ends are clamped, the lower end never passes the upper', () => {
  const b = { min: 100, max: 1000 };
  assert.deepEqual(rangeFromInputs(b, '200', '800'), { min: '200', max: '800' });
  assert.equal(rangeFromInputs(b, '100', '1000'), null);
  assert.equal(rangeFromInputs(b, '', ''), null);
  assert.equal(rangeFromInputs(b, 'abc', undefined), null);
  assert.deepEqual(rangeFromInputs(b, '300', '1000'), { min: '300', max: '' });
  assert.deepEqual(rangeFromInputs(b, '100', '400'), { min: '', max: '400' });
  assert.equal(rangeFromInputs(b, '50', '5000'), null);
  assert.deepEqual(rangeFromInputs(b, '900', '300'), { min: '300', max: '300' });
  assert.deepEqual(rangeFromInputs(b, '2000', ''), { min: '1000', max: '' });
});

test('range bounds: text of the lowest and highest value for the labels under the slider', () => {
  const rows = [{ SalePrice: 109.99, SalePriceStr: '$109.99' }, { SalePrice: 4029.99, SalePriceStr: '$4029.99' }, { SalePrice: 500, SalePriceStr: '$500.00' }];
  const b = rangeBounds(rows, RANGES[0]);
  assert.deepEqual([b.min, b.max, b.minText, b.maxText], [109, 4030, '$109.99', '$4029.99']);
});

test('productsWithout: the bounds of a range ignore that range but follow facets and other ranges', () => {
  const product = (ID, price, width, color) => ({ ID, SalePrice: price, SalePriceStr: `$${price}`, Width: width, WidthStr: String(width), CustomField: [{ Name: 'Color', Value: color }] });
  const all = [product(1, 100, 10, 'Red'), product(2, 500, 20, 'Red'), product(3, 900, 30, 'Blue'), product(4, 300, 40, 'Red')];
  const filters = { selection: new Map([['Color', new Set(['Red'])]]), ranges: { price: { min: '400', max: '' }, width: { min: '', max: '25' } }, hiddenFacets: new Set() };
  assert.deepEqual(productsWithout(all, filters, 'price').map((p) => p.ID), [1, 2]);
  assert.deepEqual(productsWithout(all, filters, 'width').map((p) => p.ID), [2]);
});

// ---- "Relevance" on the search page

test('sort select: the search page offers Relevance first and selected, a category page does not offer it', () => {
  const search = sortHtml('relevance', true);
  assert.match(search, /<option value="relevance" selected>Relevance<\/option>/);
  assert.ok(search.indexOf('value="relevance"') < search.indexOf('value="bestselling"'), 'Relevance first');
  const category = sortHtml('featured');
  assert.equal(category.includes('relevance'), false);
  assert.match(category, /<option value="featured" selected>/);
  assert.match(sortHtml('priceasc', true), /<option value="priceasc" selected>/);
});

test('address: Relevance as the default of the search page is not written, another sort is', () => {
  const saved = globalThis.window;
  let written = null;
  globalThis.window = {
    location: { href: 'https://shop.example.com/search.php?search_query=sofa&arg=relevance' },
    history: { replaceState: (_s, _t, url) => { written = new URL(url); } },
  };
  try {
    const state = { selection: new Map(), ranges: {}, page: 1 };
    writeUrlState({ ...state, sort: 'relevance' }, { facetNames: [], defaultSort: 'relevance' });
    assert.equal(written.searchParams.has('arg'), false);
    assert.equal(written.searchParams.get('search_query'), 'sofa');
    writeUrlState({ ...state, sort: 'priceasc' }, { facetNames: [], defaultSort: 'relevance' });
    assert.equal(written.searchParams.get('arg'), 'priceasc');
  } finally {
    globalThis.window = saved;
  }
});

test('search heading: the partial-matches note only when the search fell back to any word', () => {
  const partial = searchHeadingHtml(12, 'gray hammock', true);
  assert.match(partial, /12 results for 'gray hammock'/);
  assert.ok(partial.includes(`<p class="of-partial">${PARTIAL_NOTE}</p>`));
  assert.equal(PARTIAL_NOTE, 'Showing partial matches');

  const full = searchHeadingHtml(3, 'gray sofa', false);
  assert.match(full, /3 results for 'gray sofa'/);
  assert.ok(!full.includes(PARTIAL_NOTE));
  assert.ok(!searchHeadingHtml(3, 'sofa').includes(PARTIAL_NOTE));
  assert.ok(searchHeadingHtml(0, `<b>"x"</b>`).includes('&lt;b&gt;&quot;x&quot;&lt;/b&gt;'));
});
