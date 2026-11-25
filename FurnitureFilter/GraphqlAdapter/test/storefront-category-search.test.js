// The keyword box of a category page (spec storefront-category-search) on the real 829 products of orange5 /living-room.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { buildSearchIndex } from '../../Scripts/storefront/src/search/index.js';
import { createKeywordFilter } from '../../Scripts/storefront/src/search/category.js';

const products = JSON.parse(readFileSync(new URL('./fixtures/orange5-living-room.feed.json', import.meta.url), 'utf8'));
const filter = createKeywordFilter(products);
const ids = (list) => list.map((p) => p.ID);
const text = (p) => `${p.Name} ${p.Category} ${p.CategoryUrl} ${(p.CustomField || []).map((f) => f.Value).join(' ')}`.toLowerCase();

test('fixture: the whole category, 829 products', () => {
  assert.equal(products.length, 829);
});

test('two words in any order: only products with both words, the same either way', () => {
  const found = filter('sleeper taupe');
  assert.deepEqual(ids(found), ids(filter('taupe sleeper')));
  assert.equal(found.length, 1);
  assert.match(found[0].Name, /Stonemeade Taupe Queen Sofa Sleeper/);
  assert.ok(filter('sleeper').length > found.length, 'one word finds more');
  assert.ok(filter('sleeper').every((p) => /sleeper/.test(text(p))));
});

test('a typo and an unfinished word find Sleeper', () => {
  const sleepers = new Set(ids(filter('sleeper')));
  assert.ok(sleepers.size >= 10);
  assert.ok(ids(filter('sleper')).every((id) => sleepers.has(id)) && filter('sleper').length === sleepers.size, 'sleper is one edit away');
  assert.ok(ids(filter('sleepe')).every((id) => sleepers.has(id)) && filter('sleepe').length === sleepers.size, 'sleepe is the last word, unfinished');
});

test('strict: a word nothing has means nothing found, not "any word will do"', () => {
  assert.deepEqual(filter('hammock'), []);
  assert.deepEqual(filter('sleeper hammock'), [], 'sleepers exist, but not with a hammock');
});

test('a stop word does not change the answer', () => {
  assert.deepEqual(ids(filter('recliner for gray')), ids(filter('recliner gray')));
  assert.ok(filter('recliner gray').length > 0);
  assert.ok(filter('recliner gray').every((p) => /recliner/.test(text(p)) && /gray/.test(text(p))));
});

test('the answer keeps the order of the file, whatever the words are', () => {
  const position = new Map(products.map((p, i) => [p.ID, i]));
  for (const phrase of ['sleeper', 'gray recliner', 'sofa', 'slee']) {
    const order = ids(filter(phrase)).map((id) => position.get(id));
    assert.deepEqual(order, [...order].sort((a, b) => a - b), phrase);
  }
});

test('an empty keyword, or one of punctuation only, is the whole category, the very same array', () => {
  for (const keyword of ['', '   ', '...', ' , ']) assert.equal(filter(keyword), products, JSON.stringify(keyword));
});

test('synonyms of the merchant widen the keyword', () => {
  const withSynonyms = createKeywordFilter(products, { synonyms: [['couch', 'sofa']] });
  assert.equal(filter('couch').length, 0, 'no product is called couch');
  assert.deepEqual(ids(withSynonyms('couch')), ids(filter('sofa')));
});

test('the index is built on the first non-empty keyword only, and once', () => {
  let builds = 0;
  const lazy = createKeywordFilter(products, { buildIndex: (list) => { builds += 1; return buildSearchIndex(list); } });
  assert.equal(builds, 0, 'opening the page builds nothing');
  lazy('');
  lazy('...');
  assert.equal(builds, 0, 'an empty keyword needs no index');
  lazy('sleeper');
  lazy('gray');
  lazy('recliner gray');
  assert.equal(builds, 1, 'built once, kept');
});

test('speed on 829 products: the first index within 300 ms, every keyword after it within 50 ms', () => {
  const timed = createKeywordFilter(products);
  let started = performance.now();
  timed('sleeper');
  const first = performance.now() - started;
  assert.ok(first < 300, `first keyword (index included) took ${first.toFixed(1)} ms`);
  const slowest = ['sleeper taupe', 'gray recliner', 'sofa', 'sl', 'slee', 'recliner for gray', 'zzzz', 'hammock'].map((phrase) => {
    started = performance.now();
    timed(phrase);
    return performance.now() - started;
  });
  assert.ok(Math.max(...slowest) < 50, `slowest keyword took ${Math.max(...slowest).toFixed(1)} ms`);
});
