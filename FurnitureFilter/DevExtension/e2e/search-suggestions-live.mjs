// Check of the suggestions on the LIVE orange5 (task 5.2 of storefront-search-suggestions): the real theme, the real files, READ ONLY.
// Nothing is uploaded or changed on the store. In the browser (Playwright request interception) three things are put in place:
//   - the page's own HTML gets a config with `searchSuggestions: true` (and a synonym group `couch, sofa`),
//   - orange-filters-1.2.1.js is the built client dist/orange-filters-<version>.js,
//   - feeds/index.json is the live one; an entry without `name` (a generator before the names) gets one made from its address.
// Everything else (theme, all-products.json, suggest.json.gz, cards) is the store's own. From 1.10.0 the suggestions read the light
// file suggest.json.gz (suggestions-light-file), so a cold start must not ask for all-products.json.
//
//   cd FurnitureFilter/GraphqlAdapter && npm run storefront -- 1.10.0
//   PLAYWRIGHT_DIR=<dir with `npm i playwright`> node FurnitureFilter/DevExtension/e2e/search-suggestions-live.mjs [version] [--shots <folder>]
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

const REPO = fileURLToPath(new URL('../..', import.meta.url));
const VERSION = process.argv[2]?.startsWith('--') ? '1.10.0' : (process.argv[2] ?? '1.10.0');
const LIGHT = VERSION.split(/[.-]/).slice(0, 2).map(Number).reduce((major, minor) => major * 1000 + minor) >= 1010;
const shotsAt = process.argv.indexOf('--shots');
const SHOTS = shotsAt > 0 ? process.argv[shotsAt + 1] : null;
const STORE = 'https://orange5.mybigcommerce.com';
const CLIENT = fs.readFileSync(path.join(REPO, 'GraphqlAdapter', 'dist', `orange-filters-${VERSION}.js`));
const { chromium, devices } = createRequire(path.join(path.resolve(process.env.PLAYWRIGHT_DIR), 'x.js'))('playwright');
const UA = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36';
const results = [];
const check = (name, ok, detail = '') => { results.push({ name, ok: Boolean(ok), detail }); console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}${ok ? '' : `   -> ${detail}`}`); };
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
if (SHOTS) fs.mkdirSync(SHOTS, { recursive: true });

const titleCase = (s) => s.split('-').map((w) => w.charAt(0).toUpperCase() + w.slice(1)).join(' ');
let switchOn = true;
const config = () => ({ On: true, hiddenFacets: [], ranges: ['Price', 'Width'], sorting: 'featured', synonyms: [['couch', 'sofa']], feedsUrl: '/content/OrangeFilters/feeds', version: VERSION, ...(switchOn ? { searchSuggestions: true } : {}) });

const browser = await chromium.launch({ channel: process.env.PLAYWRIGHT_CHANNEL ?? 'chrome' });
async function context(options = {}) {
  const ctx = await browser.newContext({ userAgent: UA, ...options });
  await ctx.route('**/*', async (route) => {
    const url = new URL(route.request().url());
    if (url.origin !== STORE) return route.continue();
    if (url.pathname === '/content/OrangeFilters/js/orange-filters-1.2.1.js') return route.fulfill({ status: 200, contentType: 'application/javascript', body: CLIENT });
    if (url.pathname === '/content/OrangeFilters/feeds/index.json') {
      const response = await route.fetch();
      const index = await response.json();
      index.categories = index.categories.map((c) => (c.name ? c : { ...c, name: titleCase(c.path.split('/').filter(Boolean).pop()) }));
      return route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(index), headers: { 'cache-control': 'no-store' } });
    }
    if (route.request().resourceType() === 'document' && /^\/($|search\.php|living-room)/.test(url.pathname)) {
      const response = await route.fetch();
      let html = await response.text();
      html = html.replace(/window\.OrangeFiltersConfig\s*=\s*\{.*?\};/s, () => `window.OrangeFiltersConfig=${JSON.stringify(config())};`);
      return route.fulfill({ response, body: html });
    }
    return route.continue();
  });
  return ctx;
}
async function open(ctx, urlPath, { reveal = true } = {}) {
  const tab = await ctx.newPage();
  tab.log = { allProducts: [], suggest: [], searchPhp: [], errors: [] };
  tab.on('request', (r) => {
    const u = new URL(r.url());
    if (u.pathname.endsWith('/all-products.json')) tab.log.allProducts.push(Date.now());
    if (u.pathname.endsWith('/suggest.json.gz')) tab.log.suggest.push(Date.now());
    if (u.pathname === '/search.php' && u.origin === STORE && r.resourceType() !== 'document') tab.log.searchPhp.push(u.search);
  });
  tab.on('pageerror', (e) => tab.log.errors.push(e.message));
  const response = await tab.goto(`${STORE}${urlPath}`, { waitUntil: 'domcontentloaded' });
  tab.status = response?.status();
  await tab.waitForSelector('#search_query, input[data-search-quick]', { state: 'attached', timeout: 20000 }).catch(() => {});
  if (reveal && !/search\.php/.test(urlPath)) await openSearch(tab);
  return tab;
}
const FIELD = 'input[data-search-quick]';
// requests of the file the suggestions read: the light one from 1.10.0, the file of all products before
const suggestionFile = (tab) => (LIGHT ? tab.log.suggest : tab.log.allProducts).length;
// how the browser got the files: resource timing (ms from navigation start, bytes over the wire)
const fileTiming = (tab) => tab.evaluate(() => performance.getEntriesByType('resource')
  .filter((e) => /\/feeds\/(index\.json|[^/]+\/(all-products\.json|suggest\.json\.gz))/.test(e.name))
  .map((e) => `${e.name.split('/feeds/')[1]}: start ${Math.round(e.startTime)}, first byte +${Math.round(e.responseStart - e.startTime)}, done +${Math.round(e.responseEnd - e.startTime)}, ${e.transferSize} B`).join('; '));
const panelText = (tab) => tab.evaluate(() => document.querySelector('.of-suggest')?.innerText ?? '');
const waitPanel = (tab, text, ms = 12000) => tab.waitForFunction((t) => (document.querySelector('.of-suggest')?.innerText ?? '').includes(t), text, { timeout: ms }).then(() => true, () => false);
const visible = (tab) => tab.evaluate(() => { const p = document.querySelector('.of-suggest'); return Boolean(p && !p.hidden && p.getBoundingClientRect().height > 0); });
const type = async (tab, text) => { await tab.click(FIELD); await tab.fill(FIELD, ''); await tab.keyboard.type(text, { delay: 40 }); };
const shot = (tab, name) => (SHOTS ? tab.screenshot({ path: path.join(SHOTS, name) }).catch(() => {}) : null);
const overlayOpen = (tab) => tab.evaluate(() => { const d = document.querySelector('.quickSearchResults'); return Boolean(d && getComputedStyle(d).display !== 'none' && d.getBoundingClientRect().height > 0); });
// the theme keeps its field in a dropdown that opens from the search icon of the header
const openSearch = async (tab) => {
  const shown = () => tab.evaluate((sel) => { const f = document.querySelector(sel); return Boolean(f && f.getBoundingClientRect().height > 0); }, FIELD);
  if (await shown()) return true;
  await tab.click('a[data-search="quickSearch"], .navUser-action--quickSearch, .quickSearch-mobileToggle').catch(() => {});
  await tab.waitForFunction((sel) => { const f = document.querySelector(sel); return f && f.getBoundingClientRect().height > 0; }, FIELD, { timeout: 5000 }).catch(() => {});
  return shown();
};

try {
  // ---- desktop
  const desktop = await context({ viewport: { width: 1400, height: 1000 } });
  let tab = await open(desktop, '/', { reveal: false });
  check('page: the live home page opened (no bot check)', tab.status === 200, String(tab.status));
  await sleep(1500);
  check('lazy: no file is requested before the first focus', tab.log.allProducts.length === 0 && tab.log.suggest.length === 0, `all-products ${tab.log.allProducts.length}, light ${tab.log.suggest.length}`);
  check('theme: the field is the theme\'s, now a combobox', (await tab.getAttribute(FIELD, 'role')) === 'combobox');

  // the theme focuses the field when it opens the dropdown: that is when the file starts loading, so the timing starts at the icon
  const t0 = Date.now();
  await openSearch(tab);
  await tab.click(FIELD);
  await tab.keyboard.type('sof', { delay: 40 });
  const shown = await waitPanel(tab, 'All results');
  const coldMs = Date.now() - t0;
  check('sof: suggestions with products and the link', shown, (await panelText(tab)).slice(0, 200));
  const sofText = await panelText(tab);
  check('sof: categories block from the (substituted) names, products with price', (await tab.$$('.of-suggest-category')).length > 0 && (await tab.$$('.of-suggest-product')).length > 0 && /\$\d/.test(sofText), sofText.slice(0, 200));
  check('typing: the theme\'s quick results do not open, no search.php request during typing', !(await overlayOpen(tab)) && tab.log.searchPhp.length === 0, `overlay ${await overlayOpen(tab)}, requests ${JSON.stringify(tab.log.searchPhp)}`);
  check('typing: the file was requested once', suggestionFile(tab) === 1, `all-products ${tab.log.allProducts.length}, light ${tab.log.suggest.length}`);
  if (LIGHT) check('light: a cold start reads suggest.json.gz and never asks for all-products.json', tab.log.suggest.length === 1 && tab.log.allProducts.length === 0, `all-products ${tab.log.allProducts.length}, light ${tab.log.suggest.length}`);
  console.log(`FILES   cold desktop: ${await fileTiming(tab)}`);
  check('typing: nothing of the theme covers the panel (its top and bottom points belong to it)', await tab.evaluate(() => {
    const r = document.querySelector('.of-suggest').getBoundingClientRect();
    const at = (y) => document.elementFromPoint(r.left + r.width / 2, y)?.closest('.of-suggest') !== null;
    return at(r.top + 4) && at(Math.min(r.bottom, innerHeight) - 4);
  }));
  check('typing: a category name is one piece, the typed beginning marked inside it', await tab.evaluate(() => { const n = document.querySelector('.of-suggest-category .of-suggest-name'); return Boolean(n && n.querySelector('mark') && getComputedStyle(n.parentElement).display === 'flex'); }));
  await shot(tab, 'live-sof-desktop.png');

  await tab.keyboard.press('ArrowDown');
  await tab.keyboard.press('ArrowDown');
  const second = await tab.evaluate(() => [...document.querySelectorAll('.of-suggest [role=option]')][1]?.getAttribute('href'));
  await Promise.all([tab.waitForURL((u) => u.pathname !== '/', { timeout: 20000 }).catch(() => {}), tab.keyboard.press('Enter')]);
  check('keyboard: two arrows and Enter open the second entry', new URL(tab.url()).pathname === new URL(second, STORE).pathname, `${tab.url()} vs ${second}`);

  tab = await open(desktop, '/');
  await type(tab, 'sofa');
  await waitPanel(tab, 'All results');
  await Promise.all([tab.waitForURL(/search\.php/, { timeout: 20000 }).catch(() => {}), tab.keyboard.press('Enter')]);
  check('keyboard: Enter without a selection opens the search page', new URL(tab.url()).searchParams.get('search_query') === 'sofa', tab.url());
  await tab.waitForFunction(() => window.OrangeFiltersResult !== undefined, null, { timeout: 30000 }).catch(() => {});
  check('search page: the client runs here (kind search)', (await tab.evaluate(() => window.OrangeFiltersResult?.kind)) === 'search', JSON.stringify(await tab.evaluate(() => window.OrangeFiltersResult)));
  const panelCount = Number(/All results \((\d+)\)/.exec(sofText)?.[1] ?? NaN);
  // the panel was for 'sof', the page is for 'sofa': compare the panel's own phrase on a page for 'sof'
  tab = await open(desktop, '/search.php?search_query=sof');
  await tab.waitForFunction(() => window.OrangeFiltersResult !== undefined, null, { timeout: 30000 }).catch(() => {});
  await sleep(800);
  const sofPage = await tab.evaluate(() => (document.querySelector('#search-results-heading')?.innerText ?? ''));
  check('sof: the number of the link is the number of the search page', new RegExp(`^${panelCount} results for 'sof'`, 'i').test(sofPage), `${panelCount} vs ${sofPage}`);

  tab = await open(desktop, '/');
  await type(tab, 'couch');
  await waitPanel(tab, 'All results');
  const couch = await panelText(tab);
  const couchCount = Number(/All results \((\d+)\)/.exec(couch)?.[1] ?? 0);
  check('couch: the synonym of the config finds sofas, not just words in descriptions', couchCount > 0 && /sofa|sectional|loveseat|couch/i.test(couch), couch.slice(0, 200));
  await shot(tab, 'live-couch-desktop.png');

  tab = await open(desktop, '/');
  await type(tab, 'B742');
  const sku = await waitPanel(tab, 'All results');
  check('B742: products whose SKU begins with it', sku && (await tab.$$('.of-suggest-product')).length > 0, (await panelText(tab)).slice(0, 160));

  tab = await open(desktop, '/');
  await type(tab, 'drser');
  const did = await waitPanel(tab, 'Did you mean');
  const didText = await panelText(tab);
  check('drser: "Did you mean dresser?" with products', did && /did you mean dresser/i.test(didText) && (await tab.$$('.of-suggest-product')).length > 0, didText.slice(0, 200));
  await shot(tab, 'live-drser-desktop.png');
  tab = await open(desktop, '/search.php?search_query=drser');
  await tab.waitForFunction(() => window.OrangeFiltersResult !== undefined, null, { timeout: 30000 }).catch(() => {});
  await sleep(1000);
  const drserPage = await tab.evaluate(() => (document.querySelector('#search-results-heading')?.innerText ?? ''));
  check('drser: the search page shows the corrected results and says so', /No results for 'drser'\. Showing results for 'dresser'/i.test(drserPage) && /^\d+ results for 'dresser'/i.test(drserPage), drserPage);
  check('drser: the event has corrected_term', await tab.evaluate(() => (window.dataLayer || []).some((e) => e.event === 'search' && e.search_term === 'drser' && e.results_count === 0 && e.corrected_term === 'dresser')));
  await shot(tab, 'live-drser-page-desktop.png');

  // warm cache: a second page of the same visit
  tab = await open(desktop, '/');
  const w0 = Date.now();
  await tab.click(FIELD);
  await tab.keyboard.type('sof', { delay: 40 });
  await waitPanel(tab, 'All results');
  const warmMs = Date.now() - w0;
  check('cache: the next page of the visit does not download the file', tab.log.allProducts.length === 0 && tab.log.suggest.length === 0, `all-products ${tab.log.allProducts.length}, light ${tab.log.suggest.length}`);
  console.log(`TIMING  desktop, focus to first suggestions (3 keystrokes of 40 ms included): cold ${coldMs} ms, warm ${warmMs} ms`);

  // no switch: the theme's own behaviour
  switchOn = false;
  const plain = await context({ viewport: { width: 1400, height: 1000 } });
  tab = await open(plain, '/');
  await type(tab, 'sofa');
  await sleep(2500);
  check('no switch: no combobox, no panel, no file; the theme asks the store for its quick results',
    !(await tab.getAttribute(FIELD, 'role')) && !(await visible(tab)) && tab.log.allProducts.length === 0 && tab.log.suggest.length === 0 && tab.log.searchPhp.length > 0, `requests ${JSON.stringify(tab.log.searchPhp)}`);
  await shot(tab, 'live-noswitch-desktop.png');
  switchOn = true;

  // ---- phone
  const phone = await context({ ...devices['Pixel 7'], userAgent: devices['Pixel 7'].userAgent });
  tab = await open(phone, '/');
  // the theme hides the field behind a search icon on a phone
  const fieldShown = await tab.evaluate((sel) => { const f = document.querySelector(sel); return Boolean(f && f.getBoundingClientRect().height > 0); }, FIELD);
  if (!fieldShown) await tab.click('.quickSearchMobileToggle, [data-search="quickSearch"], .navUser-action--quickSearch').catch(() => {});
  await sleep(500);
  const p0 = Date.now();
  await tab.tap(FIELD).catch(() => {});
  await tab.keyboard.type('sof', { delay: 40 });
  const phoneShown = await waitPanel(tab, 'All results');
  const phoneMs = Date.now() - p0;
  const pbox = await tab.evaluate(() => { const r = document.querySelector('.of-suggest')?.getBoundingClientRect(); return r ? { left: r.left, right: r.right, width: innerWidth, scrollWidth: document.documentElement.scrollWidth } : null; });
  check('phone: suggestions appear, the panel fits the window and the page does not scroll sideways', phoneShown && pbox && pbox.left >= 0 && pbox.right <= pbox.width + 1 && pbox.scrollWidth <= pbox.width + 1, JSON.stringify(pbox));
  console.log(`TIMING  phone (Pixel 7 emulation, desktop network, cold: a new context), focus to first suggestions: ${phoneMs} ms`);
  console.log(`FILES   cold phone: ${await fileTiming(tab)}`);
  await shot(tab, 'live-sof-phone.png');
} finally {
  await browser.close();
}
const failed = results.filter((r) => !r.ok);
console.log(`\n${results.length - failed.length}/${results.length} checks passed`);
fs.writeFileSync(path.join(process.env.SUGGEST_RESULT_DIR ?? '.', 'live-results.json'), JSON.stringify(results, null, 2));
process.exit(failed.length ? 1 : 0);
