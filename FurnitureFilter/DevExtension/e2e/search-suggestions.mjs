// Browser check of the suggestions under the theme's search box (spec storefront-search-suggestions): the built client
// (dist/orange-filters-<version>.js) on a local stand-in for the orange5 theme, with the REAL products of orange5 (test fixture).
// No live store, nothing leaves the machine. The stand-in's header has the theme's field (`input[data-search-quick]` in a form to
// /search.php) and a theme handler on `document` that asks the store for quick results, as Cornerstone does: that is what the client must silence.
//
// From 1.10.0 the suggestions read the light file (feeds/<build>/suggest.json.gz, spec "Suggestions read a light file of the catalog"):
// the stand-in serves the C# sample of it (GraphqlAdapter/test/fixtures/orange5-suggest.sample.json, gzipped), and can answer it 404 or
// already unpacked, as a host that decodes it itself would.
//
//   cd FurnitureFilter/GraphqlAdapter && npm run storefront -- 1.10.0
//   PLAYWRIGHT_DIR=<dir with `npm i playwright`> node FurnitureFilter/DevExtension/e2e/search-suggestions.mjs [version]
// Uses the installed Chrome (channel "chrome"); set PLAYWRIGHT_CHANNEL=chromium to use Playwright's own.
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { gzipSync } from 'node:zlib';
import { fileURLToPath, pathToFileURL } from 'node:url';

const REPO = fileURLToPath(new URL('../..', import.meta.url)); // FurnitureFilter
const VERSION = process.argv[2] ?? '1.10.0';
// the client reads the light file from 1.10.0 on
const LIGHT = VERSION.split(/[.-]/).slice(0, 2).map(Number).reduce((major, minor) => major * 1000 + minor) >= 1010;
const CLIENT = path.join(REPO, 'GraphqlAdapter', 'dist', `orange-filters-${VERSION}.js`);
if (!process.env.PLAYWRIGHT_DIR) { console.error('set PLAYWRIGHT_DIR to a folder with `npm i playwright`'); process.exit(2); }
if (!fs.existsSync(CLIENT)) { console.error(`${CLIENT} not found: npm run storefront -- ${VERSION}`); process.exit(2); }
const { chromium, devices } = createRequire(path.join(path.resolve(process.env.PLAYWRIGHT_DIR), 'x.js'))('playwright');
const src = (file) => import(pathToFileURL(path.join(REPO, 'Scripts', 'storefront', 'src', file)).href);
const { buildSearchIndex } = await src('search/index.js');
const { searchCatalog } = await src('search/query.js');
const { buildVocabulary } = await src('search/suggest.js');

const products = JSON.parse(fs.readFileSync(path.join(REPO, 'GraphqlAdapter', 'test', 'fixtures', 'orange5-products.feed.json'), 'utf8'));
const index = buildSearchIndex(products);
const count = (phrase) => searchCatalog(index, products, phrase).products.length;
const results = [];
const check = (name, ok, detail = '') => { results.push({ name, ok: Boolean(ok), detail }); console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}${ok ? '' : `   -> ${detail}`}`); };
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

// a word the catalog has, and a misspelling of it two letters short that the catalog does not have
const vocabulary = buildVocabulary(products);
const real = [...vocabulary.entries()].filter(([w]) => /^[a-z]{7,9}$/.test(w)).sort((a, b) => b[1] - a[1])[0][0];
const typo = real.slice(0, 2) + real.slice(3, 4) + real.slice(5);
const SHORT = 'sof';

// ---- the stand-in store
const byCategory = new Map();
for (const p of products) if (p.CategoryUrl && p.Category) byCategory.set(p.CategoryUrl, { path: p.CategoryUrl.replace(/\/$/, ''), name: p.Category, products: (byCategory.get(p.CategoryUrl)?.products ?? 0) + 1 });
const entries = [...byCategory.values()].map((c, i) => ({ ...c, file: `c${i}.json` }));
const feedIndex = (withNames) => ({ format: 1, build: 'b1', signature: 's1', generatedAt: Date.now(), categories: entries.map(({ name, ...rest }) => (withNames ? { ...rest, name } : rest)) });
const allFile = { format: 1, generatedAt: Date.now(), signature: 's1', products };
const sample = JSON.parse(fs.readFileSync(path.join(REPO, 'GraphqlAdapter', 'test', 'fixtures', 'orange5-suggest.sample.json'), 'utf8'));
const lightText = JSON.stringify({ ...sample, signature: 's1', generatedAt: Date.now() });
const lightGz = gzipSync(Buffer.from(lightText));
const bySku = new Map(products.map((p) => [p.Sku, p]));
const byName = new Map(products.map((p) => [p.Name, p]));
const stats = { allProducts: 0, suggest: 0, theme: 0, quick: 0 };
let allProductsStatus = 200;
let suggestMode = 'gzip'; // 'gzip' | 'plain' (the host unpacked it) | 404
// the theme: a field in the header, and a handler on document that asks the store for quick results on every `input`
const themeScript = `document.addEventListener('input', function (e) { if (e.target && e.target.matches('[data-search-quick]')) { window.__themeHeard = (window.__themeHeard || 0) + 1; fetch('/search.php?search_query=' + encodeURIComponent(e.target.value) + '&section=quick'); } });`;
const page = (title, config, body) => `<!doctype html><html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>${title}</title><script>window.OrangeFiltersConfig=${JSON.stringify(config)};</script></head><body>
<header style="padding:16px"><div class="dropdown dropdown--quickSearch"><form action="/search.php" method="get"><input class="form-input" data-search-quick name="search_query" id="search_query" autocomplete="off" style="width:260px"></form><div class="quickSearchResults" style="display:block">theme quick results</div></div></header>
<script>${themeScript}</script>
<aside class="page-sidebar"><div class="sidebarBlock">theme facet</div></aside>
<main class="page-content"><div id="product-listing-container">${body}<ul class="productGrid"><li class="product"><article id="0">theme card</article></li></ul><nav class="pagination"></nav></div></main>
<script src="/content/OrangeFilters/js/orange-filters-${VERSION}.js"></script></body></html>`;
let withNames = true;
const server = http.createServer((req, res) => {
  const url = new URL(req.url, 'http://x');
  const send = (code, type, body) => { res.writeHead(code, { 'Content-Type': type, 'Cache-Control': 'no-store' }); res.end(body); };
  if (url.pathname === '/search.php') {
    const q = url.searchParams.get('search_query') ?? '';
    if (url.searchParams.get('section') === 'quick') { stats.quick += 1; return send(200, 'text/html', '<ul></ul>'); }
    if (url.searchParams.has('limit')) { // the cards the client asks for: li.product per quoted SKU or name
      const wanted = [...q.matchAll(/"([^"]+)"/g)].map((m) => bySku.get(m[1]) ?? byName.get(m[1])).filter(Boolean);
      return send(200, 'text/html', `<ul>${wanted.map((p) => `<li class="product"><article id="${p.ID}" class="card"><a href="/p/${p.ID}/">${p.Name}</a></article></li>`).join('')}</ul>`);
    }
    return send(200, 'text/html', page('Search', { On: true, version: VERSION, ...(url.searchParams.has('plain') ? {} : { searchSuggestions: true }) }, '<div id="search-results-heading"></div>'));
  }
  if (url.pathname === '/' || url.pathname === '/home/') {
    const config = { On: true, version: VERSION, ...(url.searchParams.has('off') ? {} : { searchSuggestions: true }) };
    return send(200, 'text/html', page('Home', config, ''));
  }
  if (url.pathname.startsWith('/content/OrangeFilters/js/')) return send(200, 'application/javascript', fs.readFileSync(CLIENT));
  if (url.pathname === '/content/OrangeFilters/feeds/index.json') return send(200, 'application/json', JSON.stringify(feedIndex(withNames)));
  if (url.pathname === '/content/OrangeFilters/feeds/b1/all-products.json') {
    stats.allProducts += 1;
    return allProductsStatus === 200 ? send(200, 'application/json', JSON.stringify(allFile)) : send(allProductsStatus, 'text/plain', 'down');
  }
  if (url.pathname === '/content/OrangeFilters/feeds/b1/suggest.json.gz') {
    stats.suggest += 1;
    if (suggestMode === 404) return send(404, 'text/plain', 'not found');
    return send(200, suggestMode === 'plain' ? 'application/json' : 'application/octet-stream', suggestMode === 'plain' ? lightText : lightGz);
  }
  if (url.pathname.endsWith('.css')) return send(200, 'text/css', '');
  if (url.pathname.startsWith('/p/')) return send(200, 'text/html', '<title>product</title>');
  send(404, 'text/plain', 'not found');
});
await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
const STORE = `http://localhost:${server.address().port}`;

const browser = await chromium.launch({ channel: process.env.PLAYWRIGHT_CHANNEL ?? 'chrome' });
const open = async (context, urlPath) => {
  const tab = await context.newPage();
  const errors = [];
  tab.on('pageerror', (e) => errors.push(e.message));
  tab.on('console', (m) => { if (m.type() === 'error' && !/Failed to load resource/.test(m.text())) errors.push(m.text()); });
  await tab.goto(`${STORE}${urlPath}`, { waitUntil: 'load' });
  tab.errors = errors;
  return tab;
};
const panelText = (tab) => tab.evaluate(() => document.querySelector('.of-suggest')?.innerText ?? '');
const panelVisible = (tab) => tab.evaluate(() => { const p = document.querySelector('.of-suggest'); return Boolean(p && !p.hidden && p.offsetParent !== null); });
const waitPanel = (tab, text) => tab.waitForFunction((t) => (document.querySelector('.of-suggest')?.innerText ?? '').includes(t), text, { timeout: 8000 }).then(() => true, () => false);
const type = async (tab, text) => { await tab.click('#search_query'); await tab.fill('#search_query', ''); await tab.type('#search_query', text, { delay: 30 }); };
const reset = () => { stats.allProducts = 0; stats.suggest = 0; stats.quick = 0; allProductsStatus = 200; suggestMode = 'gzip'; withNames = true; };
// requests of the file the suggestions read: the light one from 1.10.0, the file of all products before
const suggestionFileRequests = () => (LIGHT ? stats.suggest : stats.allProducts);

try {
  const desktop = await browser.newContext({ viewport: { width: 1400, height: 1000 } });

  // 1. the page opened, the box not touched: the file is not requested
  reset();
  let tab = await open(desktop, '/');
  await sleep(800);
  check('lazy: no file is requested before the first focus', stats.allProducts === 0 && stats.suggest === 0, `all-products ${stats.allProducts}, light ${stats.suggest}`);
  check('lazy: the field is a combobox once the suggestions are on', (await tab.getAttribute('#search_query', 'role')) === 'combobox');
  check('lazy: the theme\'s quick results are hidden by the class on <html>', await tab.evaluate(() => document.documentElement.classList.contains('of-suggest-on') && getComputedStyle(document.querySelector('.quickSearchResults')).display === 'none' && document.querySelector('#search_query').getBoundingClientRect().height > 0));

  // 2. typing a beginning, cold cache: time from focus to the first suggestions
  const t0 = Date.now();
  await tab.click('#search_query');
  await tab.keyboard.type(SHORT, { delay: 30 });
  const shown = await waitPanel(tab, 'All results');
  const coldMs = Date.now() - t0;
  const text = await panelText(tab);
  check('typing: the panel shows products and the link with the number the search page gives', shown && text.includes(`All results (${count(SHORT)})`), text.slice(0, 200));
  check('typing: at most 5 products and 4 categories', (await tab.$$('.of-suggest-product')).length <= 5 && (await tab.$$('.of-suggest-category')).length <= 4);
  check('typing: products have image, name and price', await tab.evaluate(() => { const p = document.querySelector('.of-suggest-product'); return Boolean(p && p.querySelector('img')?.src && p.querySelector('.of-suggest-name')?.textContent && p.querySelector('.of-suggest-price')?.textContent.startsWith('$')); }));
  // the fixture has one category, Living Room: a beginning of its name brings it, with the address of its page
  const cat = await open(desktop, '/');
  await type(cat, 'liv');
  await waitPanel(cat, 'All results');
  check('typing: a category comes from the index names, with its address', await cat.evaluate(() => { const c = document.querySelector('.of-suggest-category'); return Boolean(c && c.textContent === 'Living Room' && c.getAttribute('href') === '/living-room/'); }));
  check('typing: the file was requested once, at the focus', suggestionFileRequests() === 1, `all-products ${stats.allProducts}, light ${stats.suggest}`);
  if (LIGHT) check('light: a cold start reads the light file and never asks for all-products.json', stats.suggest === 1 && stats.allProducts === 0, `all-products ${stats.allProducts}, light ${stats.suggest}`);
  check('typing: the theme did not hear the keystrokes and asked the store for nothing', (await tab.evaluate(() => window.__themeHeard || 0)) === 0 && stats.quick === 0, `heard ${await tab.evaluate(() => window.__themeHeard || 0)}, quick requests ${stats.quick}`);
  const box = await tab.evaluate(() => { const r = document.querySelector('.of-suggest').getBoundingClientRect(); const f = document.querySelector('#search_query').getBoundingClientRect(); return { top: r.top, bottom: f.bottom, left: r.left, right: r.right, width: innerWidth }; });
  check('typing: the panel sits under the field and inside the window', Math.abs(box.top - box.bottom) < 4 && box.left >= 0 && box.right <= box.width, JSON.stringify(box));
  await tab.screenshot({ path: path.join(REPO, '..', 'openspec', 'changes', 'storefront-search-suggestions', 'screenshots', 'suggestions-desktop.png') }).catch(() => {});

  // 3. keyboard
  await tab.keyboard.press('ArrowDown');
  await tab.keyboard.press('ArrowDown');
  const second = await tab.evaluate(() => { const items = [...document.querySelectorAll('.of-suggest [role=option]')]; return { href: items[1]?.getAttribute('href'), active: document.activeElement.getAttribute('aria-activedescendant'), id: items[1]?.id, selected: items[1]?.getAttribute('aria-selected') }; });
  check('keyboard: two arrows select the second entry (aria-activedescendant, aria-selected)', second.active === second.id && second.selected === 'true', JSON.stringify(second));
  await Promise.all([tab.waitForURL(/\/p\/|\/[a-z-]+\/$/, { timeout: 5000 }).catch(() => {}), tab.keyboard.press('Enter')]);
  check('keyboard: Enter opens the page of the selected entry', new URL(tab.url()).pathname === new URL(second.href, STORE).pathname, tab.url());

  tab = await open(desktop, '/');
  await type(tab, 'sofa');
  await waitPanel(tab, 'All results');
  await Promise.all([tab.waitForURL(/search\.php/, { timeout: 5000 }).catch(() => {}), tab.keyboard.press('Enter')]);
  check('keyboard: Enter with nothing selected sends the theme\'s form to the search page', new URL(tab.url()).searchParams.get('search_query') === 'sofa', tab.url());

  tab = await open(desktop, '/');
  await type(tab, 'sof');
  await waitPanel(tab, 'All results');
  await tab.keyboard.press('Escape');
  check('keyboard: Escape closes the panel', !(await panelVisible(tab)));
  await tab.fill('#search_query', 's');
  await sleep(400);
  check('typing: one letter, no panel', !(await panelVisible(tab)));
  await type(tab, 'sof');
  await waitPanel(tab, 'All results');
  await tab.mouse.click(700, 900);
  check('click outside closes the panel', !(await panelVisible(tab)));

  // 4. a misspelt word
  tab = await open(desktop, '/');
  await type(tab, typo);
  const did = await waitPanel(tab, 'Did you mean');
  check(`did you mean: '${typo}' offers '${real}' with its products`, did && (await panelText(tab)).toLowerCase().includes(`did you mean ${real}`) && (await tab.$$('.of-suggest-product')).length > 0, (await panelText(tab)).slice(0, 160));
  tab = await open(desktop, '/');
  await type(tab, 'zzqx');
  check('did you mean: nothing near, the panel says so', await waitPanel(tab, 'No results'));

  // 5. the search page with a misspelt phrase
  tab = await open(desktop, `/search.php?search_query=${typo}&plain=1`);
  await tab.waitForFunction(() => window.OrangeFiltersResult !== undefined, null, { timeout: 15000 });
  await sleep(500);
  const heading = await tab.evaluate(() => document.querySelector('#search-results-heading')?.innerText ?? '');
  check('search page: a misspelt phrase shows the corrected results and says so', heading.includes(`No results for '${typo}'. Showing results for '${real}'`) && heading.includes(`results for '${real}'`), heading);
  check('search page: the analytics event has the typed phrase, 0 results and corrected_term', await tab.evaluate((t) => (window.dataLayer || []).some((e) => e.event === 'search' && e.search_term === t.typo && e.results_count === 0 && e.corrected_term === t.real), { typo, real }), JSON.stringify(await tab.evaluate(() => window.dataLayer)));
  tab = await open(desktop, '/search.php?search_query=zzqx&plain=1');
  await tab.waitForFunction(() => window.OrangeFiltersResult !== undefined, null, { timeout: 15000 });
  check('search page: nothing close stays empty, no corrected line', !(await tab.evaluate(() => document.querySelector('#search-results-heading')?.innerText ?? '')).includes('Showing results for'));

  // 6. the second page of the visit takes the file from the cache
  const warmContext = await browser.newContext({ viewport: { width: 1400, height: 1000 } });
  reset();
  tab = await open(warmContext, '/');
  await type(tab, 'sof');
  await waitPanel(tab, 'All results');
  const requestsAfterFirst = suggestionFileRequests();
  tab = await open(warmContext, '/');
  const w0 = Date.now();
  await tab.click('#search_query');
  await tab.keyboard.type('sof', { delay: 30 });
  await waitPanel(tab, 'All results');
  const warmMs = Date.now() - w0;
  check('cache: another page of the visit does not download the file again', suggestionFileRequests() === requestsAfterFirst && stats.allProducts === (LIGHT ? 0 : requestsAfterFirst), `all-products ${stats.allProducts}, light ${stats.suggest}`);
  console.log(`TIMING  focus to first suggestions (3 keystrokes of 30 ms included): cold ${coldMs} ms, warm ${warmMs} ms  (local server, ${products.length} products)`);

  // 7. an old index without names: only products
  reset();
  withNames = false;
  const fresh = await browser.newContext({ viewport: { width: 1400, height: 1000 } });
  tab = await open(fresh, '/');
  await type(tab, 'sof');
  await waitPanel(tab, 'All results');
  check('old index: no names, no categories block, products as usual', (await tab.$$('.of-suggest-category')).length === 0 && (await tab.$$('.of-suggest-product')).length > 0);

  // 8. the file does not load: the theme works as before
  reset();
  allProductsStatus = 404;
  suggestMode = 404;
  const broken = await browser.newContext({ viewport: { width: 1400, height: 1000 } });
  tab = await open(broken, '/');
  await type(tab, 'sofa');
  await sleep(1200);
  await tab.fill('#search_query', '');
  await tab.type('#search_query', 'couch', { delay: 20 });
  await sleep(400);
  check('failure: the class is gone, the field is the theme\'s again, no panel', await tab.evaluate(() => !document.documentElement.classList.contains('of-suggest-on') && !document.querySelector('.of-suggest') && !document.querySelector('#search_query').hasAttribute('role')));
  check('failure: the theme hears the typing again and asks the store', (await tab.evaluate(() => window.__themeHeard || 0)) > 0 && stats.quick > 0, `heard ${await tab.evaluate(() => window.__themeHeard || 0)}, quick ${stats.quick}`);

  // 9. no switch: the field is the theme's
  reset();
  const plain = await browser.newContext({ viewport: { width: 1400, height: 1000 } });
  tab = await open(plain, '/?off=1');
  await type(tab, 'sofa');
  await sleep(600);
  check('no switch: no panel, no combobox, the theme hears the typing, the file is never requested',
    !(await panelVisible(tab)) && !(await tab.getAttribute('#search_query', 'role')) && (await tab.evaluate(() => window.__themeHeard || 0)) > 0 && stats.allProducts === 0 && stats.suggest === 0);

  if (LIGHT) {
    // 9a. a build without the light file: the suggestions take the file of all products
    reset();
    suggestMode = 404;
    const noLight = await browser.newContext({ viewport: { width: 1400, height: 1000 } });
    tab = await open(noLight, '/');
    await type(tab, SHORT);
    const viaFull = await waitPanel(tab, 'All results');
    check('light: without the light file (404) the suggestions work from all-products.json, the same number',
      viaFull && (await panelText(tab)).includes(`All results (${count(SHORT)})`) && stats.suggest === 1 && stats.allProducts === 1, `shown ${viaFull}, all-products ${stats.allProducts}, light ${stats.suggest}`);
    check('light: and nothing went wrong on the page', tab.errors.length === 0, tab.errors.join(' | '));

    // 9b. the host unpacked the file itself
    reset();
    suggestMode = 'plain';
    const unpacked = await browser.newContext({ viewport: { width: 1400, height: 1000 } });
    tab = await open(unpacked, '/');
    await type(tab, SHORT);
    const viaPlain = await waitPanel(tab, 'All results');
    check('light: an answer already unpacked by the host works, all-products.json is not asked',
      viaPlain && (await panelText(tab)).includes(`All results (${count(SHORT)})`) && stats.suggest === 1 && stats.allProducts === 0, `shown ${viaPlain}, all-products ${stats.allProducts}, light ${stats.suggest}`);
    await type(tab, typo);
    check(`light: '${typo}' still offers '${real}'`, (await waitPanel(tab, 'Did you mean')) && (await panelText(tab)).toLowerCase().includes(`did you mean ${real}`));

    // 9c. after the suggestions the search page still loads the full file (its filters need every field)
    tab = await open(unpacked, '/search.php?search_query=sofa&plain=1');
    await tab.waitForFunction(() => window.OrangeFiltersResult !== undefined, null, { timeout: 15000 });
    check('light: the search page after the suggestions loads all-products.json', stats.allProducts === 1, `all-products ${stats.allProducts}`);
  }

  // 10. phone
  reset();
  const phone = await browser.newContext({ ...devices['Pixel 7'] });
  tab = await open(phone, '/');
  await tab.tap('#search_query');
  await tab.keyboard.type(SHORT, { delay: 30 });
  await waitPanel(tab, 'All results');
  const pbox = await tab.evaluate(() => { const r = document.querySelector('.of-suggest').getBoundingClientRect(); return { left: r.left, right: r.right, width: innerWidth, scrollWidth: document.documentElement.scrollWidth }; });
  check('phone: the panel fits the window, the page does not scroll sideways', pbox.left >= 0 && pbox.right <= pbox.width && pbox.scrollWidth <= pbox.width, JSON.stringify(pbox));
  await tab.screenshot({ path: path.join(REPO, '..', 'openspec', 'changes', 'storefront-search-suggestions', 'screenshots', 'suggestions-phone.png') }).catch(() => {});
} finally {
  await browser.close();
  server.close();
}

const failed = results.filter((r) => !r.ok);
console.log(`\n${results.length - failed.length}/${results.length} checks passed`);
process.exit(failed.length ? 1 : 0);
