// The merchant's rules file (rules.json, design arch-epic-freshclick-parity: AD-20, AD-21): parsing with limits, never throwing.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { EMPTY_RULES, parseRules, rulesUrl, safeUrl, RULES_LIMITS } from '../../Scripts/storefront/src/rules.js';

test('parseRules: anything that is not an object of format 1 gives the empty rules', () => {
  for (const bad of [null, undefined, 42, 'x', [], { format: 2 }, { search: {} }]) {
    assert.deepEqual(parseRules(bad), EMPTY_RULES);
  }
});

test('parseRules: the empty rules switch nothing on', () => {
  const r = EMPTY_RULES;
  assert.deepEqual(r.search.redirects, []);
  assert.equal(r.search.skuRedirect, false);
  assert.equal(r.search.categoryRedirect, false);
  assert.equal(r.search.emptyPage, null);
  assert.deepEqual(r.facets.order, []);
  assert.equal(r.facets.onSale, false);
  assert.equal(r.facets.inStock, false);
  assert.equal(r.grid.perPage, null);
  assert.equal(r.texts.size, 0);
});

test('parseRules: words and terms are trimmed, lower-cased, spaces collapsed; a bad entry is dropped, the rest stays', () => {
  const r = parseRules({
    format: 1,
    search: {
      ignoreWords: ['  Cheap ', 'BEST', 7, ''],
      oneWaySynonyms: [{ from: 'Sofa', to: ['Couch', ' sectional  sofa '] }, { from: 'x' }, { from: 'tv', to: 'television' }],
      pins: [{ term: ' Red  Sofa ', products: [101, '102', -1, 1.5, 102] }, { term: '', products: [1] }],
      hides: [{ term: 'sofa', products: [205] }, 'nope'],
    },
  });
  assert.deepEqual(r.search.ignoreWords, ['cheap', 'best']);
  assert.deepEqual(r.search.oneWaySynonyms, [{ from: 'sofa', to: ['couch', 'sectional sofa'] }]);
  assert.deepEqual(r.search.pins, [{ term: 'red sofa', products: [101, 102] }]);
  assert.deepEqual(r.search.hides, [{ term: 'sofa', products: [205] }]);
});

test('safeUrl: a path from the store root or an https address; nothing else', () => {
  assert.equal(safeUrl('/returns/'), '/returns/');
  assert.equal(safeUrl(' https://example.com/a?b=1 '), 'https://example.com/a?b=1');
  for (const bad of ['//evil.com', 'javascript:alert(1)', 'http://x.com', 'returns', '', null, 5, '/\\evil.com', 'https://', ' /a b']) {
    assert.equal(safeUrl(bad), null, String(bad));
  }
});

test('parseRules: redirects keep only safe addresses and non-empty terms', () => {
  const r = parseRules({ format: 1, search: { redirects: [
    { terms: ['Returns', ' return  policy '], url: '/returns/' },
    { terms: ['x'], url: 'javascript:alert(1)' },
    { terms: [], url: '/a' },
    { terms: 'shipping', url: '/shipping/' },
  ] } });
  assert.deepEqual(r.search.redirects, [{ terms: ['returns', 'return policy'], url: '/returns/' }]);
});

test('parseRules: switches are on only when exactly true; emptyPage must be safe; emptyPopular and excludes are product ids', () => {
  const r = parseRules({ format: 1, search: {
    skuRedirect: true, categoryRedirect: 'true', emptyPage: '//x', emptyPopular: [3, 'a', 4], excludeProducts: [9, 9, 0], excludeCategories: ['/clearance/', 'bad', 3],
  } });
  assert.equal(r.search.skuRedirect, true);
  assert.equal(r.search.categoryRedirect, false);
  assert.equal(r.search.emptyPage, null);
  assert.deepEqual(r.search.emptyPopular, [3, 4]);
  assert.deepEqual(r.search.excludeProducts, [9]);
  assert.deepEqual(r.search.excludeCategories, ['/clearance/']);
});

test('parseRules: limits cut long lists', () => {
  const many = Array.from({ length: RULES_LIMITS.redirects + 10 }, (_, i) => ({ terms: [`t${i}`], url: `/p${i}/` }));
  const r = parseRules({ format: 1, search: { redirects: many } });
  assert.equal(r.search.redirects.length, RULES_LIMITS.redirects);
});

test('parseRules: facet options, order, merge map, virtual facets', () => {
  const r = parseRules({ format: 1, facets: {
    order: ['Category', 'Brand', 3, 'Brand'],
    options: {
      Color: { match: 'any', select: 'multi', collapsed: false, collapsedMobile: true, sort: 'count', tooltip: ' Pick a colour ' },
      Size: { match: 'all', select: 'single', sort: 'custom', values: ['S', 'M', 'L', 4] },
      Bad: 'x',
      Odd: { match: 'maybe', sort: 'random' },
    },
    merge: { Color: { Grey: 'Gray', gray: 'Gray', bad: 3 }, Nope: 'x' },
    onSale: true,
    inStock: 1,
  } });
  assert.deepEqual(r.facets.order, ['Category', 'Brand']);
  assert.deepEqual(r.facets.options.get('Color'), { match: 'any', select: 'multi', collapsed: false, collapsedMobile: true, sort: 'count', values: [], tooltip: 'Pick a colour', capitalize: false });
  assert.deepEqual(r.facets.options.get('Size'), { match: 'all', select: 'single', collapsed: false, collapsedMobile: false, sort: 'custom', values: ['S', 'M', 'L'], tooltip: '', capitalize: false });
  assert.deepEqual(r.facets.options.get('Odd'), { match: 'any', select: 'multi', collapsed: false, collapsedMobile: false, sort: 'default', values: [], tooltip: '', capitalize: false });
  assert.equal(r.facets.options.has('Bad'), false);
  assert.deepEqual([...r.facets.merge.get('Color')], [['Grey', 'Gray'], ['gray', 'Gray']]);
  assert.equal(r.facets.merge.has('Nope'), false);
  assert.equal(r.facets.onSale, true);
  assert.equal(r.facets.inStock, false);
});

test('parseRules: perPage between 4 and 100, otherwise none; texts are strings up to 200 characters', () => {
  assert.equal(parseRules({ format: 1, grid: { perPage: 24 } }).grid.perPage, 24);
  assert.equal(parseRules({ format: 1, grid: { perPage: 2 } }).grid.perPage, null);
  assert.equal(parseRules({ format: 1, grid: { perPage: 101 } }).grid.perPage, null);
  assert.equal(parseRules({ format: 1, grid: { perPage: 12.5 } }).grid.perPage, null);
  const t = parseRules({ format: 1, texts: { 'Show More': 'Показать ещё', 'Clear All': 5, Long: 'x'.repeat(300) } }).texts;
  assert.equal(t.get('Show More'), 'Показать ещё');
  assert.equal(t.has('Clear All'), false);
  assert.equal(t.get('Long').length, 200);
});

test('rulesUrl: only with a version of 12 hex characters', () => {
  assert.equal(rulesUrl('/content/OrangeFilters/feeds/', 'a1b2c3d4e5f6'), '/content/OrangeFilters/feeds/rules.json?v=a1b2c3d4e5f6');
  assert.equal(rulesUrl('/content/OrangeFilters/feeds', 'a1b2c3d4e5f6'), '/content/OrangeFilters/feeds/rules.json?v=a1b2c3d4e5f6');
  assert.equal(rulesUrl('/f', 'xyz'), null);
  assert.equal(rulesUrl('/f', undefined), null);
});

test('parseRules wave 2: popular searches, suggestion links, recent searches, exact SKU first', () => {
  const r = parseRules({ format: 1, search: {
    popularSearches: [' Sofa ', 'sofa', '', 5, 'Bed Frame'],
    links: [{ terms: ['returns'], title: ' Returns policy ', url: '/returns/' }, { terms: ['x'], title: 'Bad', url: 'javascript:alert(1)' }, { terms: [], title: 'No terms', url: '/a/' }],
    recentSearches: true, exactSkuFirst: true,
  } });
  assert.deepEqual(r.search.popularSearches, ['sofa', 'bed frame']);
  assert.deepEqual(r.search.links, [{ terms: ['returns'], title: 'Returns policy', url: '/returns/' }]);
  assert.equal(r.search.recentSearches, true);
  assert.equal(r.search.exactSkuFirst, true);
  const none = parseRules({ format: 1 });
  assert.deepEqual([none.search.popularSearches, none.search.links, none.search.recentSearches, none.search.exactSkuFirst], [[], [], false, false]);
});

test('parseRules wave 2: hidden counts, swatch colours (hex only), facets hidden per category, capitalise, excluded products, custom CSS', () => {
  const r = parseRules({ format: 1,
    facets: {
      hideCounts: true,
      swatches: { 'Sea Mist': '#9fd3c7', Sand: '#C2B280', Bad: 'url(x)', Short: '#abc', Evil: 'red;background:url(x)' },
      hideIn: { Size: ['/rugs', '/rugs/', 'javascript:x'], Bad: 'nope' },
      excludeProducts: [5, '6', -1],
      options: { Color: { capitalize: true } },
    },
    css: '#filterDiv .of-name { color: red; }</style><script>',
  });
  assert.equal(r.facets.hideCounts, true);
  assert.deepEqual([...r.facets.swatches], [['Sea Mist', '#9fd3c7'], ['Sand', '#c2b280'], ['Short', '#abc']]);
  assert.deepEqual([...r.facets.hideIn], [['Size', ['/rugs/']]]);
  assert.deepEqual(r.facets.excludeProducts, [5, 6]);
  assert.equal(r.facets.options.get('Color').capitalize, true);
  assert.ok(!r.css.includes('<'), 'no tag can be opened or closed from the CSS');
  assert.ok(r.css.startsWith('#filterDiv .of-name'));
  const none = parseRules(null);
  assert.deepEqual([none.facets.hideCounts, none.facets.swatches.size, none.facets.hideIn.size, none.facets.excludeProducts, none.css], [false, 0, 0, [], '']);
});
