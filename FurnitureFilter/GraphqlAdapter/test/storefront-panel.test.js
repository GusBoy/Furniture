import { test } from 'node:test';
import assert from 'node:assert/strict';
import { computeView } from '../../Scripts/storefront/src/engine/facets.js';
import { compareValues } from '../../Scripts/storefront/src/engine/order.js';
import { activeChips } from '../../Scripts/storefront/src/engine/chips.js';
import { colorOf } from '../../Scripts/storefront/src/view/swatch.js';
import { rangeBounds, rangeFromInputs } from '../../Scripts/storefront/src/engine/ranges.js';
import { productsWithout } from '../../Scripts/storefront/src/engine/facets.js';
import { PAGE_SIZE, RANGES } from '../../Scripts/storefront/src/config.js';
import { sortHtml } from '../../Scripts/storefront/src/view/sidebar.js';
import { chipHtml } from '../../Scripts/storefront/src/view/chips.js';
import { readUrlState, writeUrlState } from '../../Scripts/storefront/src/urlstate.js';
import { PARTIAL_NOTE, searchHeadingHtml } from '../../Scripts/storefront/src/view/heading.js';
import { countText, ensureCountContainer } from '../../Scripts/storefront/src/view/count.js';
import { renderPagination } from '../../Scripts/storefront/src/view/pagination.js';
import { shownSlice } from '../../Scripts/storefront/src/engine/paginate.js';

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

test('chips: the keyword has a chip, first, and only when there is a keyword', () => {
  const selection = new Map([['Color', new Set(['Taupe'])]]);
  const chips = activeChips(selection, { [RANGES[0].name]: { min: '100', max: '500' } }, '  sleeper taupe ');
  assert.deepEqual(chips.map((c) => c.type), ['keyword', 'value', 'range']);
  assert.equal(chips[0].label, '"sleeper taupe"');
  for (const none of [undefined, '', '   ']) assert.equal(activeChips(selection, {}, none).some((c) => c.type === 'keyword'), false, JSON.stringify(none));
  assert.equal(activeChips(new Map(), {}, 'sofa').length, 1, 'a keyword alone is a chip, so "Clear all" shows');
});

test('chips: the keyword chip removes the keyword and its label is escaped', () => {
  const html = chipHtml({ type: 'keyword', label: '"<b>x</b>"' });
  assert.match(html, /data-action="chip-keyword"/);
  assert.equal(html.includes('<b>'), false);
  assert.match(html, /&lt;b&gt;x&lt;\/b&gt;/);
  assert.match(chipHtml({ type: 'value', facet: 'Color', value: 'Taupe', label: 'Taupe' }), /data-action="chip" data-facet="Color" data-value="Taupe"/, 'value chips are as before');
});

test('address: the keyword of the category box is read as q and is not a facet', () => {
  const range = RANGES[0].name;
  const state = readUrlState(`?q=sleeper&Color=Taupe&arg=priceasc&pageCount=2&${range}=100-500`);
  assert.equal(state.keyword, 'sleeper');
  assert.deepEqual([...state.facetParams.keys()], ['Color'], 'q is not a facet');
  assert.equal(state.sort, 'priceasc');
  assert.equal(state.page, 2);
  assert.deepEqual(state.ranges, { [range]: { min: '100', max: '500' } }, 'ranges are read as before');
  assert.equal(readUrlState('?Color=Taupe').keyword, '', 'no q: no keyword');
  assert.equal(readUrlState('?q=%20%20').keyword, '', 'blanks are no keyword');
  assert.equal(readUrlState('?q=%D0%B4%D0%B8%D0%B2%D0%B0%D0%BD+%D0%BA%D1%80%D0%B0%D1%81%D0%BD%D1%8B%D0%B9').keyword, 'диван красный');
});

test('address: the keyword is written when there is one, removed when there is none, and nothing else is touched', () => {
  const saved = globalThis.window;
  let written = null;
  globalThis.window = {
    location: { href: 'https://shop.example.com/living-room/?search_query=sofa&arg=priceasc&pageCount=3&q=old&utm_source=mail' },
    history: { replaceState: (_s, _t, url) => { written = new URL(url); } },
  };
  try {
    const state = { selection: new Map([['Color', new Set(['Taupe'])]]), ranges: {}, sort: 'priceasc', page: 3 };
    const options = { facetNames: ['Color'], defaultSort: 'featured' };
    writeUrlState({ ...state, keyword: 'sleeper taupe' }, options);
    assert.equal(written.searchParams.get('q'), 'sleeper taupe');
    assert.equal(written.searchParams.get('Color'), 'Taupe');
    assert.equal(written.searchParams.get('arg'), 'priceasc');
    assert.equal(written.searchParams.get('pageCount'), '3');
    assert.equal(written.searchParams.get('search_query'), 'sofa', 'foreign parameters stay');
    assert.equal(written.searchParams.get('utm_source'), 'mail');
    writeUrlState({ ...state, keyword: 'диван' }, options);
    assert.equal(new URL(written).searchParams.get('q'), 'диван', 'non-ASCII survives a write and a read');
    assert.equal(readUrlState(written.search).keyword, 'диван');
    writeUrlState({ ...state, keyword: '' }, options);
    assert.equal(written.searchParams.has('q'), false);
    writeUrlState(state, options);
    assert.equal(written.searchParams.has('q'), false, 'a state without a keyword (the search page) removes q');
    assert.equal(written.searchParams.get('utm_source'), 'mail');
  } finally {
    globalThis.window = saved;
  }
});

test('search heading: the corrected-search line is there only when the phrase was corrected', () => {
  const fixed = searchHeadingHtml(3, 'drser', false, 'dresser');
  assert.match(fixed, /3 results for 'dresser'/);
  assert.ok(fixed.includes(`<p class="of-corrected">No results for 'drser'. Showing results for 'dresser'</p>`));
  assert.ok(!fixed.includes(PARTIAL_NOTE));
  const plain = searchHeadingHtml(3, 'dresser');
  assert.ok(!plain.includes('of-corrected') && !plain.includes('No results'));
  assert.ok(searchHeadingHtml(1, '<i>', false, '<b>').includes('&lt;i&gt;'), 'the typed phrase is escaped');
  assert.ok(!searchHeadingHtml(1, '<i>', false, '<b>').includes('<b>'));
});

// ---- product count line and "Load more" (spec storefront-product-grid)

test('count line: "N products" / "1 product", and "Showing M of N" while Load More has not shown everything', () => {
  assert.equal(countText(0), '0 products');
  assert.equal(countText(1), '1 product');
  assert.equal(countText(26), '26 products');
  assert.equal(countText(26, 12), 'Showing 12 of 26');
  assert.equal(countText(26, 26), '26 products', 'everything shown: plain count, no "Showing"');
});

test('ensureCountContainer: never created on the search page', () => {
  assert.equal(ensureCountContainer({ search: true, panel: {} }), null);
});

test('pagination: Load More shows a button until everything is shown, hides it when done; without it, page numbers as before', () => {
  const saved = globalThis.document;
  const root = { innerHTML: '' };
  globalThis.document = { querySelector: (sel) => (sel === '.pagination' ? root : null) };
  try {
    renderPagination(1, 1, { loadMore: true });
    assert.equal(root.innerHTML, '', 'a single page: nothing to show either way');
    renderPagination(1, 3, { loadMore: true });
    assert.match(root.innerHTML, /data-action="more-products"/);
    renderPagination(3, 3, { loadMore: true });
    assert.equal(root.innerHTML.includes('more-products'), false, 'everything shown: no button');
    renderPagination(2, 5);
    assert.match(root.innerHTML, /data-pageindex="1"/, 'without loadMore, numbered pagination is unchanged');
    assert.equal(root.innerHTML.includes('more-products'), false);
  } finally {
    globalThis.document = saved;
  }
});

test('Load More: a filter change goes back to showing just the first page', () => {
  const items = Array.from({ length: 40 }, (_, i) => i);
  assert.equal(shownSlice(items, 1).length, PAGE_SIZE);
  assert.deepEqual(shownSlice(items, 1), items.slice(0, PAGE_SIZE));
  assert.deepEqual(shownSlice(items, 3), items.slice(0, 3 * PAGE_SIZE));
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
