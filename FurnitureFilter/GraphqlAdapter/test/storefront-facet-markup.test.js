import { test } from 'node:test';
import assert from 'node:assert/strict';
import { facetHtml } from '../../Scripts/storefront/src/view/facets.js';
import { PANEL_CSS } from '../../Scripts/storefront/src/view/style.js';
import { sliderHtml } from '../../Scripts/storefront/src/view/slider.js';
import { RANGES } from '../../Scripts/storefront/src/config.js';

const facet = (name, names, checked = []) => ({ name, values: names.map((n, i) => ({ name: n, count: i + 1, checked: checked.includes(n) })) });
const many = (n) => Array.from({ length: n }, (_, i) => `Brand ${i + 1}`);
const supports = (_p, v) => ['white', 'gray', 'blue'].includes(v);
const count = (html, text) => html.split(text).length - 1;

test('markup: a value is a checkbox with its name and a count badge', () => {
  const html = facetHtml(facet('Brand', ['Acme', 'Ashley']));
  assert.equal(count(html, 'data-facet="Brand"'), 3); // two checkboxes and the collapse button
  assert.match(html, /<span class="of-name">Acme<\/span><span class="of-count">1<\/span>/);
  assert.match(html, /data-action="collapse"/);
  assert.equal(html.includes('of-search'), false, 'ten values or fewer: no search box');
  assert.equal(html.includes('Show More'), false);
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
  for (const sel of selectors) assert.match(sel.trim(), /^(#filterDiv|#activeFilters|#search-results-heading|\.of-range)\b/, sel);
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
