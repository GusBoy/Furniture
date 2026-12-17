import { test } from 'node:test';
import assert from 'node:assert/strict';
import { facetHtml } from '../../Scripts/storefront/src/view/facets.js';
import { PANEL_CSS } from '../../Scripts/storefront/src/view/style.js';
import { sliderHtml } from '../../Scripts/storefront/src/view/slider.js';
import { keywordBoxHtml, keywordEmptyHtml, KEYWORD_PLACEHOLDER } from '../../Scripts/storefront/src/view/keyword.js';
import { panelHtml } from '../../Scripts/storefront/src/view/sidebar.js';
import { RANGES } from '../../Scripts/storefront/src/config.js';
import { buildTree } from '../../Scripts/storefront/src/engine/tree.js';
import { computeView } from '../../Scripts/storefront/src/engine/facets.js';
import { treeFacetHtml } from '../../Scripts/storefront/src/view/tree.js';

const facet = (name, names, checked = []) => ({ name, values: names.map((n, i) => ({ name: n, count: i + 1, checked: checked.includes(n) })) });
const many = (n) => Array.from({ length: n }, (_, i) => `Brand ${i + 1}`);
const supports = (_p, v) => ['white', 'gray', 'blue'].includes(v);
const count = (html, text) => html.split(text).length - 1;

test('markup: a value is a checkbox with its name and a count badge', () => {
  const html = facetHtml(facet('Brand', ['Acme', 'Ashley']));
  assert.equal(count(html, 'data-facet="Brand"'), 3); // two checkboxes and the collapse button
  assert.match(html, /<span class="of-name">Acme<\/span><span class="of-count">1<\/span>/);
  assert.match(html, /data-action="collapse"/);
  assert.equal(html.includes('Show More'), false);
});

test('markup: a short text facet gets a search box but no scrolling', () => {
  const html = facetHtml(facet('Brand', ['Acme', 'Ashley']));
  assert.match(html, /<input type="search" class="of-search" data-of-search="Brand" placeholder="Refine Search..."/);
  assert.match(html, /class="of-list">/);
  assert.equal(html.includes('of-scroll'), false);
  assert.equal(count(facetHtml(facet('Brand', ['Acme', 'Ashley', 'Bassett']), { search: 'ash' }), 'type="checkbox"'), 1);
});

test('markup: size buttons get a search box that narrows them, selection kept', () => {
  const html = facetHtml(facet('Size', ['Twin', 'Full', 'Queen', 'King'], ['King']), { search: 'qu' });
  assert.match(html, /data-of-search="Size"/);
  assert.equal(count(html, 'class="of-size"'), 1);
  assert.match(html, /name="Queen"/);
  assert.equal(html.includes('name="King"'), false, 'a checked value outside the search text is hidden from the list, still selected in the state');
});

test('markup: a Color facet of circles only has no search box; one plain row brings it back', () => {
  assert.equal(facetHtml(facet('Color', ['White', 'Gray', 'Blue']), { supports }).includes('of-search'), false);
  assert.match(facetHtml(facet('Color', ['White', 'Two-tone']), { supports }), /data-of-search="Color"/);
});

test('markup: more than ten values get a search box and a scrolling list, not Show More', () => {
  const html = facetHtml(facet('Brand', many(40)));
  assert.match(html, /<input type="search" class="of-search" data-of-search="Brand"/);
  assert.match(html, /class="of-list of-scroll"/);
  assert.equal(html.includes('Show More'), false);
  assert.equal(count(html, 'type="checkbox"'), 40);
});

test('markup: the search text filters the list, case ignored, and stays in the box', () => {
  const html = facetHtml(facet('Brand', [...many(12), 'Ashley']), { search: 'ASH' });
  assert.equal(count(html, 'type="checkbox"'), 1);
  assert.match(html, /value="ASH"/);
  assert.match(facetHtml(facet('Brand', many(12)), { search: 'zzz' }), /No matches/);
});

test('markup: over 200 values Show More returns; a checked value is always drawn', () => {
  const names = many(230);
  const html = facetHtml(facet('Brand', names, ['Brand 230']));
  assert.equal(count(html, 'type="checkbox"'), 201);
  assert.match(html, /data-action="more"/);
});

test('markup: Color gets circles for known colors and a plain row for the rest', () => {
  const html = facetHtml(facet('Color', ['White', 'Gray', 'Two-tone'], ['Gray']), { supports });
  assert.equal(count(html, 'class="of-swatch"'), 2);
  assert.match(html, /of-swatch" title="White \(1\)"/);
  assert.match(html, /<label class="of-row"><input type="checkbox" class="Color" name="Two-tone"/);
  assert.match(html, /checked class="Color" name="Gray"/);
  assert.match(facetHtml(facet('Color', ['Light Brown/White']), { supports }), /linear-gradient|background:white/);
});

test('markup: short Size values are buttons; a long value keeps the facet as a list', () => {
  const buttons = facetHtml(facet('Size', ['S', 'M', 'L', 'XL']));
  assert.equal(count(buttons, 'class="of-size"'), 4);
  const list = facetHtml(facet('Size', ['S', 'M', 'King size bed']));
  assert.equal(list.includes('of-size'), false);
});

test('markup: collapsed facet is hidden, empty facet gives nothing, values are escaped', () => {
  assert.match(facetHtml(facet('Brand', ['A']), { collapsed: true }), /aria-expanded="false" style="display:none;"/);
  assert.equal(facetHtml({ name: 'Brand', values: [{ name: 'A', count: 0, checked: false }] }), '');
  assert.equal(facetHtml(facet('Brand', ['<b>x</b>'])).includes('<b>x</b>'), false);
});

test('styles: every rule is scoped to the panel', () => {
  // rules inside @media are found too: a selector is whatever stands before a "{" that holds no other "{"
  const selectors = [...PANEL_CSS.matchAll(/([^{}]+)\{[^{}]*\}/g)].flatMap((m) => m[1].split(','));
  assert.ok(selectors.length > 40);
  for (const sel of selectors) assert.match(sel.trim(), /^(#filterDiv|#activeFilters|#search-results-heading|\.of-range|\.of-keyword|\.of-oos)\b/, sel);
});

test('slider markup: number fields keep their ids, two handles, bounds labels, no Go button', () => {
  const html = sliderHtml(RANGES[0]);
  assert.match(html, /id="minvalprice" class="minval"/);
  assert.match(html, /id="maxvalprice" class="maxval"/);
  assert.equal(count(html, 'type="range"'), 2);
  assert.match(html, /id="rsloprice" class="rs-lo" data-range="price"/);
  assert.match(html, /class="of-r-bmin"/);
  assert.equal(html.includes('data-action="range"'), false);
  assert.equal(html.includes('Go'), false);
  assert.match(html, />Price</);
});

test('keyword box: above the Clear link and the facets, outside #filterDiv, holding the keyword', () => {
  const box = keywordBoxHtml('sleeper');
  assert.match(box, /<input type="search" id="of-keyword" placeholder="Search in this category…"/);
  assert.equal(KEYWORD_PLACEHOLDER, 'Search in this category…');
  assert.match(box, /value="sleeper"/);
  assert.match(keywordBoxHtml(), /value=""/);
  const panel = panelHtml(box);
  assert.ok(panel.indexOf('id="of-keyword"') >= 0 && panel.indexOf('id="of-keyword"') < panel.indexOf('id="clearDiv"'), 'before the Clear link');
  assert.ok(panel.indexOf('id="of-keyword"') < panel.indexOf('id="filterDiv"'), 'before the facets, so outside #filterDiv, which is redrawn on every change');
  assert.equal(panel.split('id="of-keyword"').length, 2, 'once');
});

test('keyword box: no box without a keyword box (the search page), the panel is the one it always was', () => {
  const plain = panelHtml();
  assert.equal(plain.includes('of-keyword'), false);
  assert.ok(plain.startsWith('<div style="height:20px;"><div id="clearDiv"'));
  assert.equal(panelHtml(''), plain);
});

test('keyword box: the keyword is escaped', () => {
  const box = keywordBoxHtml('"><b onmouseover=x>');
  assert.equal(box.includes('<b'), false);
  assert.match(box, /value="&quot;&gt;&lt;b onmouseover=x&gt;"/);
});

test('keyword empty answer: the message, the keyword escaped, and a link that clears the search', () => {
  assert.equal(keywordEmptyHtml('hammock'), '<p class="of-keyword-empty">No products in this category match "hammock". <a href="#" data-action="chip-keyword">Clear search</a></p>');
  const html = keywordEmptyHtml('<img src=x onerror=alert(1)>');
  assert.equal(html.includes('<img'), false);
  assert.match(html, /&lt;img src=x onerror=alert\(1\)&gt;/);
});

// ---- the Category facet as a tree (filter-panel-search-and-tree, groups 6.1 and 6.2)
const TREE_SUBS = [
  { Id: 2, ParentId: 1, Name: 'Bedroom', Path: '/f/bedroom/', SortOrder: 0 },
  { Id: 3, ParentId: 2, Name: 'Beds', Path: '/f/bedroom/beds/', SortOrder: 0 },
  { Id: 8, ParentId: 3, Name: 'King Beds', Path: '/f/bedroom/beds/king/', SortOrder: 0 },
  { Id: 9, ParentId: 3, Name: 'Queen Beds', Path: '/f/bedroom/beds/queen/', SortOrder: 0 },
  { Id: 5, ParentId: 1, Name: 'Dining', Path: '/f/dining/', SortOrder: 1 },
  { Id: 14, ParentId: 5, Name: 'Chairs', Path: '/f/dining/chairs/', SortOrder: 0 },
  { Id: 15, ParentId: 5, Name: 'Empty', Path: '/f/dining/empty/', SortOrder: 1 },
];
const treeProducts = [[8], [8], [9], [9], [9], [3], [14], [1]].map((CategoryIds, i) => ({ ID: i + 1, CategoryIds, CustomField: [{ Name: 'Category', Value: 'flat' }] }));
const furnitureTree = buildTree({ rootId: 1, rootName: 'Furniture', subcategories: TREE_SUBS }, treeProducts);
const categoryFacet = computeView(treeProducts, { selection: new Map(), ranges: {}, hiddenFacets: new Set(), tree: furnitureTree }).facets.find((f) => f.name === 'Category');
const drawTree = (picked = [], search = '', expanded = [], closed = []) => treeFacetHtml(categoryFacet,
  { tree: furnitureTree, picked: new Set(picked), expanded: new Set(expanded), closed: new Set(closed) }, { search });
const nodeNames = (html) => [...html.matchAll(/<span class="of-name">([^<]+)<\/span>/g)].map((m) => m[1]);

test('tree markup: by default the first level, the category itself last; branches closed with a + button; empty nodes hidden', () => {
  const html = drawTree();
  assert.deepEqual(nodeNames(html), ['Bedroom', 'Dining', 'Furniture']);
  assert.match(html, /data-action="tree-toggle" data-node="2" aria-expanded="false"[^>]*>\+<\/button>/);
  assert.match(html, /<span class="of-name">Bedroom<\/span><span class="of-count">6<\/span>/);
  assert.match(html, /<input type="checkbox" class="Category" name="Furniture" data-tree-node="1">/);
  assert.equal(html.includes('Empty'), false);
  assert.equal(html.includes('data-facet="Category" data-value'), false, 'tree boxes are not flat facet values');
  assert.match(html, /data-of-search="Category" placeholder="Refine Search..."/);
});

test('tree markup: a picked node opens its branch; its ancestors show a dash; its children are checked', () => {
  const queen = drawTree(['9']);
  assert.deepEqual(nodeNames(queen), ['Bedroom', 'Beds', 'King Beds', 'Queen Beds', 'Dining', 'Furniture']);
  assert.match(queen, /checked class="Category" name="Queen Beds"/);
  assert.match(queen, /data-partial="1" class="Category" name="Beds"/);
  assert.match(queen, /data-partial="1" class="Category" name="Bedroom"/);
  const beds = drawTree(['3'], '', ['3']);
  assert.match(beds, /checked class="Category" name="King Beds"/, 'a child of a picked parent is checked');
  assert.match(beds, /data-partial="1" class="Category" name="Bedroom"/);
  assert.deepEqual(nodeNames(drawTree(['9'], '', [], ['2'])), ['Bedroom', 'Dining', 'Furniture'], 'a branch the shopper shut stays shut');
  assert.deepEqual(nodeNames(drawTree([], '', ['5'])), ['Bedroom', 'Dining', 'Chairs', 'Furniture'], 'a branch the shopper opened');
});

test('tree markup: a picked node with no products left stays drawn', () => {
  const facet = { name: 'Category', values: categoryFacet.values.map((v) => ({ ...v, count: v.name === '14' ? 0 : v.count })) };
  const html = treeFacetHtml(facet, { tree: furnitureTree, picked: new Set(['14']), expanded: new Set(), closed: new Set() });
  assert.match(html, /checked class="Category" name="Chairs"[^>]*><span class="of-name">Chairs<\/span><span class="of-count">0<\/span>/);
});

test('tree markup: the search keeps the matches with their ancestors, opened; nothing found says so', () => {
  assert.deepEqual(nodeNames(drawTree([], 'que')), ['Bedroom', 'Beds', 'Queen Beds']);
  assert.match(drawTree([], 'que'), /value="que"/);
  assert.deepEqual(nodeNames(drawTree([], 'FURN')), ['Furniture']);
  assert.match(drawTree([], 'zzz'), /No matches/);
});

// ---- the merchant's facet options (rules.json, AD-24)

test('single-choice facet: radio buttons grouped by facet; a multi facet keeps check boxes', async () => {
  const { facetHtml: html } = await import('../../Scripts/storefront/src/view/facets.js');
  const facet = { name: 'Material', select: 'single', values: [{ name: 'Oak', count: 2, checked: true }, { name: 'Pine', count: 1, checked: false }] };
  const out = html(facet);
  assert.equal((out.match(/type="radio"/g) || []).length, 2);
  assert.ok(out.includes('name="of-Material"'));
  assert.ok(!html({ ...facet, select: 'multi' }).includes('type="radio"'));
});

test('facet heading: a virtual facet shows its label, a tooltip is a title and a marker, both escaped', async () => {
  const { facetHtml: html } = await import('../../Scripts/storefront/src/view/facets.js');
  const { ON_SALE_FACET } = await import('../../Scripts/storefront/src/engine/facetrules.js');
  const sale = html({ name: ON_SALE_FACET, values: [{ name: 'On Sale', count: 3, checked: false }] });
  assert.ok(sale.includes('>Sale<span class="of-chevron"'));
  assert.ok(sale.includes(`data-facet="${ON_SALE_FACET}"`), 'the value keeps the field name');
  const tip = html({ name: 'Color', tooltip: 'Pick "one" <b>colour</b>', values: [{ name: 'Red', count: 1, checked: false }] });
  assert.ok(tip.includes('class="of-tip" title="Pick &quot;one&quot; &lt;b&gt;colour&lt;/b&gt;"'));
  assert.ok(!html({ name: 'Color', values: [{ name: 'Red', count: 1, checked: false }] }).includes('of-tip'));
});

test('display options: counts hidden, values capitalised, the merchant swatch colour before the guessed one', async () => {
  const { facetHtml: html } = await import('../../Scripts/storefront/src/view/facets.js');
  const brand = { name: 'Brand', capitalize: true, values: [{ name: 'acme home', count: 3, checked: false }] };
  assert.ok(!html(brand, { hideCounts: true }).includes('of-count'));
  assert.ok(html(brand).includes('<span class="of-count">3</span>'));
  assert.ok(html(brand).includes('>Acme Home</span>'));
  assert.ok(html(brand).includes('data-value="acme home"'), 'the value itself is unchanged');
  const color = { name: 'Color', values: [{ name: 'Sea Mist', count: 1, checked: false }] };
  const out = html(color, { swatches: new Map([['Sea Mist', '#9fd3c7']]), supports: () => false });
  assert.ok(out.includes('of-swatch') && out.includes('#9fd3c7'));
  assert.ok(!html(color, { supports: () => false }).includes('of-swatch'), 'without the merchant colour an unknown name is a row');
});
