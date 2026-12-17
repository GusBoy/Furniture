// Suggestions under the theme's search box (spec storefront-search-suggestions): the panel's markup (view/suggestions.js)
// and the wiring to the field (src/suggestions.js).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  highlight, MAX_CATEGORIES, MAX_PRODUCTS, priceText, SEARCHING_TEXT, searchUrl, suggestCategories, suggestionsHtml,
} from '../../Scripts/storefront/src/view/suggestions.js';
import { gzipSync } from 'node:zlib';
import { linksFor as linksForPanel } from '../../Scripts/storefront/src/view/suggestextras.js';
import { attachSuggestions, findSearchInput, ON_CLASS, startSuggestions, SUGGEST_LOAD_TIMEOUT_MS } from '../../Scripts/storefront/src/suggestions.js';

const product = (ID, Name, extra = {}) => ({
  ID, Name, Image: `https://cdn.example.com/${ID}.jpg`, SalePriceStr: '879.99', PriceStr: '$999.99', DetailsUrl: `/p${ID}/`, ...extra,
});
const entry = (path, name, products, extra = {}) => ({ path, file: `${path.replace(/\//g, '_')}.json`, products, ...(name === undefined ? {} : { name }), ...extra });

const index = [
  entry('/living-room', 'Living Room', 90),
  entry('/living-room/sofas', 'Sofas', 40),
  entry('/living-room/sofa-beds', 'Sofa Beds', 12),
  entry('/bedroom', 'Bedroom', 80),
  entry('/bedroom/beds', 'Beds', 30),
  entry('/bedroom/beds/king', 'King', 9),
  entry('/bedroom/bedroom-sets/king', 'King', 5),
  entry('/bedroom/bedroom-sets', 'Bedroom Sets', 20),
];

// ---- categories

test('categories: a name with the typed beginning matches, most products first', () => {
  const found = suggestCategories(index, 'sof');
  assert.deepEqual(found.map((c) => c.name), ['Sofas', 'Sofa Beds']);
  assert.deepEqual(found.map((c) => c.path), ['/living-room/sofas/', '/living-room/sofa-beds/']);
});

test('categories: only the last word may be unfinished', () => {
  assert.deepEqual(suggestCategories(index, 'sof zz').map((c) => c.name), [], 'sof is typed out here and no name has it');
  assert.deepEqual(suggestCategories(index, 'sofa zz').map((c) => c.name), ['Sofa Beds']);
  // `sofa` is typed out (Sofa Beds), `be` is a beginning (Beds, Bedroom, Bedroom Sets, Sofa Beds); four at most, most products first
  assert.deepEqual(suggestCategories(index, 'sofa be').map((c) => c.name), ['Bedroom', 'Beds', 'Bedroom Sets', 'Sofa Beds']);
});

test('categories: at most four, and a shared name gets its parent', () => {
  const found = suggestCategories(index, 'king');
  assert.deepEqual(found.map((c) => c.label), ['Beds › King', 'Bedroom Sets › King']);
  assert.equal(suggestCategories(index, 'be').length, MAX_CATEGORIES);
  assert.ok(suggestCategories(index, 'be').every((c, i, all) => i === 0 || all[i - 1].products >= c.products), 'by the number of products, descending');
});

test('categories: an index without names gives none, stop words and an empty phrase match nothing', () => {
  assert.deepEqual(suggestCategories(index.map(({ name, ...rest }) => rest), 'sofa'), []);
  assert.deepEqual(suggestCategories(index, ''), []);
  assert.deepEqual(suggestCategories(null, 'sofa'), []);
  assert.deepEqual(suggestCategories([null, { path: '/x', name: '  ' }, { name: 'Sofas' }], 'sofa'), []);
});

// ---- products and the panel

test('panel: categories, at most five products with image, name and price, and the link to all results', () => {
  const found = Array.from({ length: 8 }, (_, i) => product(i + 1, `Gray Sofa ${i + 1}`));
  const { html, items } = suggestionsHtml({ phrase: 'sof', products: found, total: 8, categories: index });
  assert.match(html, /Categories/);
  assert.equal((html.match(/of-suggest-category/g) || []).length, 2);
  assert.equal((html.match(/of-suggest-product/g) || []).length, MAX_PRODUCTS);
  assert.ok(html.includes('src="https://cdn.example.com/1.jpg"'));
  assert.ok(html.includes('<span class="of-suggest-price">$879.99</span>'));
  assert.ok(html.includes('href="/p1/"'));
  assert.ok(html.includes('<a class="of-suggest-item of-suggest-all" role="option"'));
  assert.ok(html.includes('All results (8)'));
  assert.ok(html.includes(`href="${searchUrl('sof')}"`));
  assert.equal(items, 2 + MAX_PRODUCTS + 1);
  assert.ok(!html.includes('Gray Sofa 6'));
});

test('panel: every selectable entry has an id in order, for aria-activedescendant', () => {
  const { html, items } = suggestionsHtml({ phrase: 'sof', products: [product(1, 'Sofa')], total: 1, categories: index });
  const ids = [...html.matchAll(/role="option" id="([^"]+)"/g)].map((m) => m[1]);
  assert.deepEqual(ids, Array.from({ length: items }, (_, i) => `of-suggest-item-${i}`));
});

test('panel: the typed beginnings are marked in the name, the text is escaped', () => {
  assert.equal(highlight('Gray Sofa Bed', 'sof be'), 'Gray <mark>Sof</mark>a <mark>Be</mark>d');
  assert.equal(highlight('Tom & <b>Jerry</b>', 'tom'), '<mark>Tom</mark> &amp; &lt;b&gt;Jerry&lt;/b&gt;');
  assert.equal(highlight('Sofa', 'the'), 'Sofa', 'a stop word marks nothing');
  assert.equal(highlight('Sofa', ''), 'Sofa');
  const { html } = suggestionsHtml({ phrase: '<i>', products: [product(1, '<img src=x onerror=alert(1)>', { Image: '"><script>', DetailsUrl: '/a"b' })], total: 1 });
  assert.ok(!html.includes('<img src=x') && !html.includes('<script>') && !html.includes('"b"'));
  assert.ok(html.includes('&lt;img src=x onerror=alert(1)&gt;'));
  assert.ok(suggestionsHtml({ phrase: '<i>', products: [], categories: [] }).html.includes("No results for '&lt;i&gt;'"));
});

test('panel: the price is the sale price with a dollar sign, else the price as it is, else none', () => {
  assert.equal(priceText({ SalePriceStr: '879.99', PriceStr: '$999.99' }), '$879.99');
  assert.equal(priceText({ SalePriceStr: '$879.99' }), '$879.99');
  assert.equal(priceText({ SalePriceStr: '', PriceStr: '$999.99' }), '$999.99');
  assert.equal(priceText({}), '');
  assert.ok(!suggestionsHtml({ phrase: 'a b', products: [product(1, 'Sofa', { SalePriceStr: '', PriceStr: '' })] }).html.includes('of-suggest-price'));
});

test('panel: an index without names gives only products', () => {
  const { html } = suggestionsHtml({ phrase: 'sof', products: [product(1, 'Sofa')], total: 1, categories: index.map(({ name, ...rest }) => rest) });
  assert.ok(!html.includes('Categories') && !html.includes('of-suggest-category'));
  assert.ok(html.includes('of-suggest-product') && html.includes('All results (1)'));
});

test('panel: while the files load it says Searching…, and with nothing found it says so', () => {
  const loading = suggestionsHtml({ phrase: 'sof', loading: true });
  assert.ok(loading.html.includes(SEARCHING_TEXT) && loading.items === 0);
  const none = suggestionsHtml({ phrase: 'zzqx', products: [], categories: index });
  assert.ok(none.html.includes("No results for 'zzqx'") && none.items === 0);
});

test('panel: with a corrected phrase it asks "Did you mean" and shows what that phrase found', () => {
  const { html } = suggestionsHtml({ phrase: 'drser', corrected: 'dresser', products: [product(1, 'Oak Dresser')], total: 1, categories: [entry('/bedroom/dressers', 'Dressers', 7)] });
  assert.ok(html.includes('Did you mean <b>dresser</b>?'));
  assert.ok(html.includes('of-suggest-category') && html.includes('<mark>Dresser</mark>'));
  assert.ok(html.includes(`href="${searchUrl('drser')}"`), 'the results page is asked with what was typed; it corrects itself');
  assert.ok(!suggestionsHtml({ phrase: 'dresser', products: [product(1, 'Oak Dresser')], total: 1 }).html.includes('Did you mean'));
});

// ---- the wiring to the field (a hand-made field, document and window)

const catalog = [
  product(1, 'Gray Sofa'), product(2, 'Leather Sofa'), product(3, 'Oak Dresser'), product(4, 'Gray Recliner'),
].map((p) => ({ ...p, Sku: `SKU-${p.ID}`, BrandName: 'Acme', Category: 'Living Room', CategoryUrl: '/living-room/', CustomField: [] }));
const feedIndex = [entry('/living-room/sofas', 'Sofas', 2), entry('/bedroom/dressers', 'Dressers', 1)];
const loaded = () => ({ kind: 'products', products: catalog, categories: feedIndex, build: 'b1', fromCache: false });

function fakeField() {
  const handlers = new Map();
  const attrs = new Map();
  return {
    value: '', handlers, attrs,
    addEventListener: (type, fn) => handlers.set(type, [...(handlers.get(type) || []), fn]),
    removeEventListener: (type, fn) => handlers.set(type, (handlers.get(type) || []).filter((h) => h !== fn)),
    setAttribute: (k, v) => attrs.set(k, String(v)),
    removeAttribute: (k) => attrs.delete(k),
    getBoundingClientRect: () => ({ left: 100, bottom: 60, width: 200 }),
    listeners: (type) => (handlers.get(type) || []).length,
    fire(type, event = {}) {
      const e = { type, key: event.key, target: event.target ?? this, stopped: false, prevented: false, stopPropagation() { this.stopped = true; }, preventDefault() { this.prevented = true; } };
      for (const h of handlers.get(type) || []) h(e);
      return e;
    },
  };
}

function fakePanel() {
  const panel = {
    attrs: new Map(), hidden: true, style: {}, className: '', id: '', removed: false, options: [], _html: '',
    setAttribute(k, v) { this.attrs.set(k, String(v)); },
    remove() { this.removed = true; },
    contains: (el) => el === panel,
    querySelectorAll() { return this.options; },
    get innerHTML() { return this._html; },
    set innerHTML(html) {
      this._html = html;
      this.options = [...html.matchAll(/role="option" id="([^"]+)" href="([^"]*)"/g)].map((m) => {
        const o = { id: m[1], attrs: new Map(), getAttribute: (k) => (k === 'href' ? m[2] : o.attrs.get(k)), setAttribute: (k, v) => o.attrs.set(k, v) };
        return o;
      });
    },
  };
  return panel;
}

function fakePage({ withField = true } = {}) {
  const input = fakeField();
  const classes = new Set();
  const docHandlers = new Map();
  const panels = [];
  const assigned = [];
  const doc = {
    readyState: 'complete', activeElement: null,
    documentElement: { classList: { add: (c) => classes.add(c), remove: (c) => classes.delete(c), contains: (c) => classes.has(c) } },
    body: { appendChild: (el) => panels.push(el) },
    querySelector: (sel) => (withField && sel === 'input[data-search-quick]' ? input : null),
    createElement: () => fakePanel(),
    addEventListener: (type, fn) => docHandlers.set(type, fn),
    removeEventListener: (type) => docHandlers.delete(type),
  };
  const win = {
    innerWidth: 1000, scrollX: 0, scrollY: 0, setTimeout: (fn, ms) => setTimeout(fn, ms), clearTimeout: (t) => clearTimeout(t),
    location: { assign: (url) => assigned.push(url) },
  };
  return { input, classes, docHandlers, panels, assigned, doc, win };
}

const wait = (ms = 30) => new Promise((resolve) => setTimeout(resolve, ms));
const deps = (more = {}) => ({ delayMs: 5, addStyle: () => {}, loadProducts: async () => loaded(), ...more });
const type = (page, value) => { page.input.value = value; return page.input.fire('input'); };

test('field: the quick-search field is found, else the field of a form that goes to search.php, else none', () => {
  const quick = { name: 'quick' };
  const form = { name: 'form' };
  const doc = (map) => ({ querySelector: (sel) => map[sel] ?? null });
  assert.equal(findSearchInput(doc({ 'input[data-search-quick]': quick, 'form[action$="/search.php"] input[name="search_query"]': form })), quick);
  assert.equal(findSearchInput(doc({ 'form[action$="/search.php"] input[name="search_query"]': form })), form);
  assert.equal(findSearchInput(doc({})), null);
});

test('switch: without searchSuggestions the field is not touched', () => {
  const page = fakePage();
  const started = startSuggestions({ config: {}, settings: { searchSuggestions: false, synonyms: [] }, doc: page.doc, win: page.win }, deps());
  assert.equal(started, false);
  assert.deepEqual([page.input.attrs.size, page.input.listeners('input'), page.input.listeners('focus'), page.classes.size], [0, 0, 0, 0]);
  assert.equal(page.docHandlers.size, 0);
});

test('switch: with it, and a page without the field, nothing happens and nothing throws', () => {
  const page = fakePage({ withField: false });
  assert.equal(attachSuggestions({ doc: page.doc, win: page.win }, deps()), null);
  assert.equal(startSuggestions({ config: {}, settings: { searchSuggestions: true, synonyms: [] }, doc: page.doc, win: page.win }, deps()), true);
  assert.equal(page.classes.size, 0);
});

test('switch: while the page is still being read the suggestions wait for it', () => {
  const page = fakePage();
  page.doc.readyState = 'loading';
  startSuggestions({ config: {}, settings: { searchSuggestions: true, synonyms: [] }, doc: page.doc, win: page.win }, deps());
  assert.equal(page.input.listeners('input'), 0);
  page.docHandlers.get('DOMContentLoaded')();
  assert.equal(page.input.listeners('input'), 1);
});

test('files load at the first focus, once, and not before', async () => {
  let loads = 0;
  const page = fakePage();
  attachSuggestions({ doc: page.doc, win: page.win }, deps({ loadProducts: async () => { loads += 1; return loaded(); } }));
  await wait();
  assert.equal(loads, 0, 'page opened, search not touched');
  page.input.fire('focus');
  page.input.fire('focus');
  type(page, 'sof');
  await wait();
  assert.equal(loads, 1);
});

test("typing: the theme does not hear the keystroke, the panel shows the products, the class hides the theme's results", async () => {
  const page = fakePage();
  attachSuggestions({ doc: page.doc, win: page.win }, deps());
  assert.ok(page.classes.has(ON_CLASS));
  assert.equal(page.input.attrs.get('role'), 'combobox');
  page.input.fire('focus');
  const event = type(page, 'sof');
  assert.equal(event.stopped, true);
  await wait();
  const panel = page.panels[0];
  assert.equal(panel.attrs.get('role'), 'listbox');
  assert.equal(panel.hidden, false);
  assert.ok(panel.innerHTML.includes('<mark>Sof</mark>a'));
  assert.ok(panel.innerHTML.includes('of-suggest-category') && panel.innerHTML.includes('<mark>Sof</mark>as') && panel.innerHTML.includes('All results (2)'));
  assert.equal(page.input.attrs.get('aria-expanded'), 'true');
});

test('typing: one letter shows no panel, and fast typing runs one search', async () => {
  const page = fakePage();
  attachSuggestions({ doc: page.doc, win: page.win }, deps());
  page.input.fire('focus');
  type(page, 's');
  await wait();
  assert.ok(!page.panels[0] || page.panels[0].hidden === true);
  for (const value of ['so', 'sof', 'sofa']) type(page, value);
  await wait();
  assert.ok(page.panels[0].innerHTML.includes('All results (2)'));
});

test('typing: while the files load the panel says Searching…, then shows the products', async () => {
  const page = fakePage();
  let release;
  const gate = new Promise((resolve) => { release = resolve; });
  attachSuggestions({ doc: page.doc, win: page.win }, deps({ loadProducts: async () => { await gate; return loaded(); } }));
  page.input.fire('focus');
  type(page, 'sof');
  await wait();
  assert.ok(page.panels[0].innerHTML.includes(SEARCHING_TEXT));
  release();
  await wait();
  assert.ok(page.panels[0].innerHTML.includes('All results (2)'));
});

test('typing: a phrase nothing matches is put right and offered', async () => {
  const page = fakePage();
  attachSuggestions({ doc: page.doc, win: page.win }, deps());
  page.input.fire('focus');
  type(page, 'drser');
  await wait();
  assert.ok(page.panels[0].innerHTML.includes('Did you mean <b>dresser</b>?'));
  assert.ok(page.panels[0].innerHTML.includes('<mark>Dresser</mark>'));
});

test("keyboard: arrows move the selection, Enter opens it, Escape closes, Enter with nothing selected is the theme's", async () => {
  const page = fakePage();
  attachSuggestions({ doc: page.doc, win: page.win }, deps());
  page.input.fire('focus');
  type(page, 'sof');
  await wait();
  const options = page.panels[0].options;

  const enterAtOnce = page.input.fire('keydown', { key: 'Enter' });
  assert.equal(enterAtOnce.prevented, false, 'Enter without a selection is not taken');
  assert.deepEqual(page.assigned, []);

  const down = page.input.fire('keydown', { key: 'ArrowDown' });
  page.input.fire('keydown', { key: 'ArrowDown' });
  assert.equal(down.prevented, true);
  assert.equal(page.input.attrs.get('aria-activedescendant'), options[1].id);
  assert.equal(options[1].attrs.get('aria-selected'), 'true');
  assert.equal(options[0].attrs.get('aria-selected'), 'false');
  const enter = page.input.fire('keydown', { key: 'Enter' });
  assert.equal(enter.prevented, true);
  assert.deepEqual(page.assigned, [options[1].getAttribute('href')]);

  page.input.fire('keydown', { key: 'ArrowUp' });
  assert.equal(page.input.attrs.get('aria-activedescendant'), options[0].id);
  page.input.fire('keydown', { key: 'ArrowUp' });
  assert.equal(page.input.attrs.get('aria-activedescendant'), options[options.length - 1].id, 'up from the first goes to the last');

  page.input.fire('keydown', { key: 'Escape' });
  assert.equal(page.panels[0].hidden, true);
  assert.equal(page.input.attrs.get('aria-expanded'), 'false');
  assert.equal(page.input.fire('keydown', { key: 'ArrowDown' }).prevented, false, 'a closed panel leaves the arrows to the field');
});

test('a click outside the field and the panel closes it, a click in them does not', async () => {
  const page = fakePage();
  attachSuggestions({ doc: page.doc, win: page.win }, deps());
  page.input.fire('focus');
  type(page, 'sof');
  await wait();
  page.docHandlers.get('mousedown')({ target: page.input });
  page.docHandlers.get('mousedown')({ target: page.panels[0] });
  assert.equal(page.panels[0].hidden, false);
  page.docHandlers.get('mousedown')({ target: {} });
  assert.equal(page.panels[0].hidden, true);
});

function assertTakenDown(page) {
  assert.deepEqual(['focus', 'input', 'keydown'].map((t) => page.input.listeners(t)), [0, 0, 0]);
  assert.equal(page.classes.has(ON_CLASS), false, "the theme's quick results come back");
  assert.equal(page.input.attrs.size, 0, 'the field has no attributes of ours');
  assert.equal(page.docHandlers.size, 0);
  assert.ok(page.panels.every((p) => p.removed));
}

test('failure: files that do not load take the handlers down, the theme works as before, the error is logged once', async () => {
  const page = fakePage();
  const reported = [];
  attachSuggestions({ doc: page.doc, win: page.win }, deps({ loadProducts: async () => ({ kind: 'skip', reason: 'no-index' }), report: (e, c) => reported.push([e.message, c.stage]) }));
  page.input.fire('focus');
  type(page, 'sof');
  await wait();
  assertTakenDown(page);
  assert.equal(reported.length, 1);
  assert.equal(reported[0][1], 'suggestions');
  assert.match(reported[0][0], /no-index/);
  assert.equal(page.input.fire('input').stopped, false, 'the next keystroke reaches the theme');
});

test('failure: an error in the search takes them down too, and a log that fails changes nothing', async () => {
  const page = fakePage();
  attachSuggestions({ doc: page.doc, win: page.win }, deps({ loadIndex: async () => ({ index: { search: () => { throw new Error('query failed'); } } }), report: () => { throw new Error('the log is down'); } }));
  page.input.fire('focus');
  type(page, 'sof');
  await wait();
  assertTakenDown(page);
});

test('detach: everything of ours goes, and a late answer draws nothing', async () => {
  const page = fakePage();
  let release;
  const gate = new Promise((resolve) => { release = resolve; });
  const handle = attachSuggestions({ doc: page.doc, win: page.win }, deps({ loadProducts: async () => { await gate; return loaded(); } }));
  page.input.fire('focus');
  type(page, 'sof');
  await wait();
  handle.detach();
  release();
  await wait();
  assertTakenDown(page);
  assert.ok(!page.panels.some((p) => p.innerHTML.includes('All results')));
});

test('Escape while a keystroke waits for its answer: the panel stays closed', async () => {
  const page = fakePage();
  attachSuggestions({ doc: page.doc, win: page.win }, deps({ delayMs: 60 }));
  page.input.fire('focus');
  type(page, 'sof');
  await wait(150);
  assert.equal(page.panels[0].hidden, false);
  type(page, 'sofa'); // the answer to this one is 60 ms away
  page.input.fire('keydown', { key: 'Escape' });
  await wait(150);
  assert.equal(page.panels[0].hidden, true, 'the late answer does not open the panel again');
  assert.equal(page.input.attrs.get('aria-expanded'), 'false');
});

test('arrows and Enter while the panel is stale are the field\'s: no jump to a product of the earlier phrase', async () => {
  const page = fakePage();
  attachSuggestions({ doc: page.doc, win: page.win }, deps({ delayMs: 60 }));
  page.input.fire('focus');
  type(page, 'sof');
  await wait(150);
  page.input.fire('keydown', { key: 'ArrowDown' }); // fresh: selects the first entry
  assert.ok(page.input.attrs.get('aria-activedescendant'));
  type(page, 'sofax'); // stale from here until the answer
  const down = page.input.fire('keydown', { key: 'ArrowDown' });
  const enter = page.input.fire('keydown', { key: 'Enter' });
  assert.equal(down.prevented, false, 'the arrow is left to the field');
  assert.equal(enter.prevented, false, 'Enter sends the form with what is typed');
  assert.deepEqual(page.assigned, []);
  await wait(150);
  const after = page.input.fire('keydown', { key: 'ArrowDown' });
  assert.equal(after.prevented, true, 'fresh again after the answer is drawn');
});

// ---- where the products come from: the light file (spec storefront-search-suggestions, "Suggestions read a light file of the catalog")

test('source: the loader gets the files folder, the suggestions\' timeout and the cache', async () => {
  const page = fakePage();
  const calls = [];
  const cache = { get: async () => null, set: async () => true };
  attachSuggestions({ doc: page.doc, win: page.win, feedsUrl: 'https://shop.example.com/feeds' }, deps({ cache, loadProducts: async (p, d) => { calls.push([p, d]); return loaded(); } }));
  page.input.fire('focus');
  await wait();
  assert.deepEqual(calls.map(([p, d]) => [p.feedsUrl, d.timeoutMs, d.cache === cache]), [['https://shop.example.com/feeds', SUGGEST_LOAD_TIMEOUT_MS, true]]);
});

test('source: a loader that throws takes the handlers down like files that do not load', async () => {
  const page = fakePage();
  const reported = [];
  attachSuggestions({ doc: page.doc, win: page.win }, deps({ loadProducts: async () => { throw new Error('unpack failed'); }, report: (e) => reported.push(e.message) }));
  page.input.fire('focus');
  type(page, 'sof');
  await wait();
  assertTakenDown(page);
  assert.deepEqual(reported, ['unpack failed']);
});

test('source: by default the light file is read, the file of all products is not, and the index is stored under the search page\'s key', async () => {
  const BASE = 'https://shop.example.com/content/OrangeFilters/feeds';
  const build = '20261125010000';
  const fields = ['id', 'name', 'sku', 'brand', 'category', 'categoryUrl', 'categories', 'facets', 'image', 'salePrice', 'price', 'url'];
  const light = { format: 1, generatedAt: 1, signature: 'rest-1', fields,
    products: catalog.map((p) => [p.ID, p.Name, p.Sku, p.BrandName, p.Category, p.CategoryUrl, [], [], p.Image, p.SalePriceStr, p.PriceStr, p.DetailsUrl]) };
  const gzipped = new Uint8Array(gzipSync(Buffer.from(JSON.stringify(light))));
  const asked = [];
  const realFetch = globalThis.fetch;
  globalThis.fetch = async (url) => {
    asked.push(url.slice(BASE.length + 1));
    if (url.endsWith('/index.json')) return { ok: true, status: 200, json: async () => ({ format: 1, build, signature: 'rest-1', categories: feedIndex }) };
    if (url.endsWith(`/${build}/suggest.json.gz`)) return { ok: true, status: 200, arrayBuffer: async () => gzipped.slice().buffer };
    return { ok: false, status: 404, json: async () => null };
  };
  try {
    const map = new Map();
    const cache = { get: async (k) => map.get(k) ?? null, set: async (k, v) => { map.set(k, v); return true; } };
    const page = fakePage();
    const { loadProducts, ...rest } = deps({ cache });
    attachSuggestions({ doc: page.doc, win: page.win, feedsUrl: BASE }, rest);
    page.input.fire('focus');
    type(page, 'sof');
    await wait(80);
    assert.deepEqual(asked, ['index.json', `${build}/suggest.json.gz`]);
    const html = page.panels[0].innerHTML;
    assert.ok(html.includes('<mark>Sof</mark>a') && html.includes('All results (2)') && html.includes('href="/p1/"') && html.includes('1.jpg'));
    assert.ok(map.has(`feed:${build}:suggest.json.gz`));
    assert.equal(typeof map.get(`search:${build}:v1`), 'string', 'one index for the suggestions and the search page');
  } finally {
    globalThis.fetch = realFetch;
  }
});

test('merchant rules: loaded with the products at the first focus; hidden and excluded products leave the panel, no redirect while typing', async () => {
  const { parseRules } = await import('../../Scripts/storefront/src/rules.js');
  let rulesAsked = null;
  const page = fakePage();
  const hideId = catalog[0].ID;
  attachSuggestions({ doc: page.doc, win: page.win, rulesVersion: 'abcdef123456' }, deps({
    loadRules: async (where) => { rulesAsked = where; return parseRules({ format: 1, search: { excludeProducts: [hideId], redirects: [{ terms: ['sof'], url: '/promo/' }] } }); },
  }));
  page.input.fire('focus');
  type(page, 'sof');
  await wait();
  assert.deepEqual(rulesAsked, { feedsUrl: '/content/OrangeFilters/feeds', version: 'abcdef123456' });
  const html = page.panels[0].innerHTML;
  assert.ok(!html.includes(`/p${hideId}/`), 'the excluded product is not suggested');
  assert.equal(page.win.location?.replaced ?? null, null, 'typing never redirects');
});

// wave 2: the merchant's links in the panel (needs minisearch, like the rest of this file)
const links = [{ terms: ['gift card'], title: 'Gift Cards', url: '/gift-cards/' }, { terms: ['delivery'], title: 'Delivery & <Returns>', url: '/shipping/' }];
test('suggestionsHtml: the merchant links come first, escaped, and count as entries', () => {
  const { html, items } = suggestionsHtml({ phrase: 'deliv', links: linksForPanel('deliv', links) });
  assert.equal(items, 1);
  assert.ok(html.includes('href="/shipping/"'));
  assert.ok(html.includes('Delivery &amp; &lt;Returns&gt;'));
  assert.ok(!html.includes('No results'), 'a link alone is a result');
  const both = suggestionsHtml({ phrase: 'gift', links: linksForPanel('gift', links), products: [{ Name: 'Gift box', DetailsUrl: '/box/' }] }).html;
  assert.ok(both.indexOf('/gift-cards/') < both.indexOf('/box/'));
});

