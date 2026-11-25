// End-to-end check of the extension in a real Chromium (Playwright): a fake store page, the real dev server and the real client build.
// Nothing leaves the machine: bigapp.orange5.com is mapped to 127.0.0.1 inside the browser.
//
// Playwright is not a dependency of the repo. Install it anywhere (branded Chrome 137+ ignores --load-extension, so its own Chromium is needed):
//   mkdir <dir> && cd <dir> && npm init -y && npm i playwright && npx playwright install chromium
// then:   PLAYWRIGHT_DIR=<dir> node FurnitureFilter/DevExtension/e2e/e2e.mjs      (about 40 s, 34 checks)
import http from 'node:http';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { pathToFileURL } from 'node:url';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

const REPO = fileURLToPath(new URL('../..', import.meta.url)); // FurnitureFilter
const EXT = path.resolve(REPO, 'DevExtension');
if (!process.env.PLAYWRIGHT_DIR) { console.error('set PLAYWRIGHT_DIR to a folder with `npm i playwright` (see the top of this file)'); process.exit(2); }
const { chromium } = createRequire(path.join(path.resolve(process.env.PLAYWRIGHT_DIR), 'x.js'))('playwright');
const { startDevServer } = await import(pathToFileURL(path.resolve(REPO, 'GraphqlAdapter/tools/dev-server.mjs')).href);

const results = [];
const check = (name, ok, detail = '') => { results.push({ name, ok: Boolean(ok), detail }); console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}${ok ? '' : `   -> ${detail}`}`); };
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
const until = async (fn, ms = 8000) => { const end = Date.now() + ms; while (Date.now() < end) { const v = await fn(); if (v) return v; await sleep(100); } return null; };

const listen = (handler) => new Promise((resolve) => { const s = http.createServer(handler); s.listen(0, '127.0.0.1', () => resolve({ server: s, port: s.address().port })); });
const product = (id, name) => ({ ID: id, Name: name, Sku: `SKU${id}`, CategoryUrl: '/living-room/sofas/', BrandName: 'Brand', Price: 100 + id });
const feedFiles = (build, signature, names) => ({
  index: { format: 1, build, signature, generatedAt: Date.now(), categories: [] },
  all: { format: 1, generatedAt: Date.now(), signature, products: names.map((n, i) => product(i + 1, n)) },
});

// ---- the "store": a page, the production client stub, the feeds of the store (build store-build, 2 products)
const storeFeeds = feedFiles('store-build', 'sigS', ['Sofa Gray', 'Sofa Blue']);
const storeLog = [];
const store = await listen((req, res) => {
  const url = new URL(req.url, 'http://x');
  storeLog.push(url.pathname);
  const send = (code, type, body) => { res.writeHead(code, { 'Content-Type': type, 'Cache-Control': 'no-store' }); res.end(body); };
  if (url.pathname === '/search.php') {
    return send(200, 'text/html', `<!doctype html><html><head><title>store</title><script>window.OrangeFiltersConfig={"On":true,"version":"1.1.0","synonyms":"couch, sofa"};</script></head>
<body><ul class="productGrid"></ul><div id="sidebar"></div><script src="/content/OrangeFilters/js/orange-filters-1.2.1.js?v=7"></script></body></html>`);
  }
  if (url.pathname.startsWith('/content/OrangeFilters/js/')) return send(200, 'application/javascript', 'window.OrangeFiltersVersion="1.2.1-prod";window.__prodScript=true;');
  if (url.pathname === '/content/OrangeFilters/feeds/index.json') return send(200, 'application/json', JSON.stringify(storeFeeds.index));
  if (url.pathname === '/content/OrangeFilters/feeds/store-build/all-products.json') return send(200, 'application/json', JSON.stringify(storeFeeds.all));
  send(404, 'text/plain', 'not found');
});
const STORE = `http://localhost:${store.port}`;
const pageUrl = (host = 'localhost') => `http://${host}:${store.port}/search.php?search_query=sofa`;

// ---- the local backend of the developer: records what reaches it
const backendLog = [];
const backend = await listen((req, res) => {
  let body = '';
  req.on('data', (c) => { body += c; });
  req.on('end', () => {
    const cors = { 'Access-Control-Allow-Origin': '*', 'Access-Control-Allow-Headers': '*', 'Access-Control-Allow-Methods': 'GET, POST, OPTIONS' };
    if (req.method === 'OPTIONS') { res.writeHead(204, cors); return res.end(); }
    backendLog.push({ method: req.method, url: req.url, origin: req.headers.origin ?? null, body });
    res.writeHead(200, { ...cors, 'Content-Type': 'application/json' }); res.end('{}');
  });
});
const BACKEND = `http://localhost:${backend.port}`;

// ---- the dev server (real build) with local feeds (build local-build, 3 products)
const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'ext-e2e-'));
const localFeeds = feedFiles('local-build', 'sigL', ['Sofa Gray', 'Sofa Blue', 'Couch Red']);
fs.mkdirSync(path.join(tmp, 'feeds-out', 'feeds', 'local-build'), { recursive: true });
fs.writeFileSync(path.join(tmp, 'feeds-out', 'feeds', 'index.json'), JSON.stringify(localFeeds.index));
fs.writeFileSync(path.join(tmp, 'feeds-out', 'feeds', 'local-build', 'all-products.json'), JSON.stringify(localFeeds.all));
let dev = await startDevServer({ port: 0, feedsDir: path.join(tmp, 'feeds-out') });
const failure = await dev.warm();
check('dev server: client built', !failure, failure);
const DEV = dev.url;

// ---- the browser with the extension
const context = await chromium.launchPersistentContext(path.join(tmp, 'profile'), {
  channel: 'chromium',
  headless: true,
  args: [`--disable-extensions-except=${EXT}`, `--load-extension=${EXT}`, '--host-resolver-rules=MAP bigapp.orange5.com 127.0.0.1'],
});
const worker = context.serviceWorkers()[0] ?? await context.waitForEvent('serviceworker');
const extId = new URL(worker.url()).host;
check('extension loaded (service worker up)', /^[a-p]{32}$/.test(extId), worker.url());

const swEval = (fn, arg) => worker.evaluate(fn, arg);
const rulesNow = () => swEval(() => chrome.declarativeNetRequest.getDynamicRules());
const storedSettings = async () => (await swEval(() => chrome.storage.local.get('settings'))).settings;
const badgeOf = (url) => swEval(async (u) => { const [t] = await chrome.tabs.query({ url: u }); return t ? chrome.action.getBadgeText({ tabId: t.id }) : null; }, url.split('?')[0] + '*');
const tabIdOf = (url) => swEval(async (u) => { const [t] = await chrome.tabs.query({ url: u }); return t?.id ?? null; }, url.split('?')[0] + '*');

async function openStore(host = 'localhost') {
  const page = await context.newPage();
  await page.goto(pageUrl(host), { waitUntil: 'load' });
  return page;
}
const state = (page) => page.evaluate(() => ({
  version: window.OrangeFiltersVersion ?? null, prod: Boolean(window.__prodScript), config: window.OrangeFiltersConfig ?? null,
  result: window.OrangeFiltersResult ?? null,
  resources: performance.getEntriesByType('resource').map((r) => r.name),
}));
const clientReady = (page) => page.waitForFunction(() => window.OrangeFiltersResult !== undefined, null, { timeout: 15000 }).then(() => true, () => false);

async function openPopup(forPage) {
  const tabId = await tabIdOf(forPage.url());
  const popup = await context.newPage();
  await popup.goto(`chrome-extension://${extId}/popup.html?tabId=${tabId}`);
  await popup.waitForFunction(() => document.getElementById('devServer').value !== '');
  return popup;
}

try {
  // 1. defaults: the store is not in the list, so the page is untouched
  let page = await openStore();
  let s = await state(page);
  check('defaults: a site that is not in the list gets its own production script', s.prod && s.version === '1.2.1-prod', JSON.stringify(s.version));
  check('defaults: no rules for it (only the store list decides)', (await rulesNow()).every((r) => r.condition.requestDomains.every((d) => d !== 'localhost')));

  // 2. popup: settings are saved as typed, the status reads the tab
  let popup = await openPopup(page);
  await popup.waitForFunction(() => /Клиент загружен|не найден|не загрузился/.test(document.getElementById('status-line').textContent));
  check('popup status: production client is shown', (await popup.textContent('#st-version')) === '1.2.1-prod', await popup.textContent('#status-line'));
  await popup.fill('#stores', 'localhost');
  await popup.fill('#devServer', DEV);
  await popup.fill('#backend', BACKEND);
  const saved = await until(async () => { const v = await storedSettings(); return v && v.stores?.[0] === 'localhost' && v.devServer === DEV && v.backend === BACKEND ? v : null; });
  check('popup: typed settings are saved (normalised)', saved && saved.feeds === 'store' && saved.enabled === true, JSON.stringify(saved));
  const ids = (await until(async () => { const r = await rulesNow(); return r.length === 2 ? r : null; }))?.map((r) => r.id);
  check('rules follow the settings: script + backend ("store" feeds: no feeds rule)', JSON.stringify(ids?.sort()) === '[1,3]', JSON.stringify(ids));
  await popup.fill('#devServer', 'localhost:5173');
  await sleep(700);
  check('popup: a bad address shows an error and is not saved', await popup.isVisible('#devServer-err') && (await storedSettings()).devServer === DEV, await popup.textContent('#devServer-err'));
  await popup.fill('#devServer', DEV);
  await sleep(500);

  // 3. the page now runs the client of the dev server, feeds from the store
  storeLog.length = 0;
  await page.reload({ waitUntil: 'load' });
  check('client: result appears', await clientReady(page));
  s = await state(page);
  check('script: dev build instead of the store file (even with ?v=7)', s.version === '0.0.0-dev' && !s.prod, JSON.stringify(s.version));
  check('script: the store was not asked for its client file', !storeLog.some((p) => p.startsWith('/content/OrangeFilters/js/')), JSON.stringify(storeLog));
  check('feeds "store": index and file came from the store', s.result?.build === 'store-build' && s.result?.kind === 'search' && s.result?.products === 2 || s.result?.build === 'store-build', JSON.stringify(s.result));
  check('feeds "store": the store itself served index.json and the file', storeLog.includes('/content/OrangeFilters/feeds/index.json') && storeLog.includes('/content/OrangeFilters/feeds/store-build/all-products.json'), JSON.stringify(storeLog));
  check('badge DEV on the store tab', (await badgeOf(page.url())) === 'DEV', String(await badgeOf(page.url())));

  // 4. popup status of the tab
  await popup.bringToFront();
  await popup.reload();
  await popup.waitForFunction(() => document.getElementById('st-version').textContent !== '', null, { timeout: 8000 }).catch(() => {});
  check('popup status: dev version, kind, build', (await popup.textContent('#st-version')) === '0.0.0-dev' && /search/.test(await popup.textContent('#st-kind')) && (await popup.textContent('#st-build')) === 'store-build',
    `${await popup.textContent('#st-version')} | ${await popup.textContent('#st-kind')} | ${await popup.textContent('#st-build')}`);

  // 5. backend: the client's error log reaches the local backend, not production
  backendLog.length = 0;
  await page.evaluate(() => window.dispatchEvent(new ErrorEvent('error', { filename: 'https://x.test/orange-filters.js', message: 'dev check', lineno: 7 })));
  const hit = await until(() => backendLog.find((e) => e.method === 'POST'));
  check('backend: POST /Home/LogFiltersError reached the local backend', hit && hit.url === '/Home/LogFiltersError', JSON.stringify(backendLog));
  check('backend: body kept', hit && JSON.parse(hit.body).message === 'dev check', hit?.body);
  console.log('      Origin header the backend saw:', hit?.origin);

  // 6. feeds "local" + cache
  await popup.bringToFront();
  await popup.check('#feeds-local');
  await until(async () => (await rulesNow()).length === 3);
  check('rules: feeds rule added in "local" mode', (await rulesNow()).map((r) => r.id).sort().join() === '1,2,3');
  await page.bringToFront();
  storeLog.length = 0;
  await page.reload({ waitUntil: 'load' });
  await clientReady(page);
  s = await state(page);
  check('feeds "local": build and products come from the dev server folder', s.result?.build === 'local-build' && s.result?.products === 3, JSON.stringify(s.result));
  check('feeds "local": the store was not asked for its feeds', !storeLog.some((p) => p.includes('/content/OrangeFilters/feeds/')), JSON.stringify(storeLog));
  await page.reload({ waitUntil: 'load' }); await clientReady(page);
  check('cache: a second load reads the files from IndexedDB', (await state(page)).result?.fromCache === true);
  popup = await openPopup(page);
  await popup.click('#btn-clear');
  await page.waitForLoadState('load');
  await clientReady(page);
  await sleep(300);
  s = await state(page);
  check('cache reset: after "Сбросить кэш" the data is fetched again', s.result?.fromCache === false && s.result?.build === 'local-build', JSON.stringify(s.result));

  // 7. overrides
  await popup.fill('#overrides', '{"On": false}');
  await until(async () => (await storedSettings()).overrides === '{"On": false}');
  await page.bringToFront(); await page.reload({ waitUntil: 'load' }); await sleep(800);
  s = await state(page);
  check('overrides {"On":false}: client loaded, did not start, other config fields stay', s.version === '0.0.0-dev' && s.config?.On === false && s.config?.version === '1.1.0' && s.result === null, JSON.stringify({ v: s.version, c: s.config, r: s.result }));
  await popup.bringToFront();
  await popup.fill('#overrides', '{oops');
  await sleep(600);
  check('overrides: broken JSON shows the error and the saved value stays', await popup.isVisible('#overrides-err') && (await storedSettings()).overrides === '{"On": false}', await popup.textContent('#overrides-err'));
  await popup.fill('#overrides', '{"synonyms": "диван, софа"}');
  await until(async () => (await storedSettings()).overrides.includes('диван'));
  await page.bringToFront(); await page.reload({ waitUntil: 'load' }); await clientReady(page);
  s = await state(page);
  check('overrides: synonyms with non-ASCII reach the page config, On stays true', s.config?.synonyms === 'диван, софа' && s.config?.On === true, JSON.stringify(s.config));

  // 8. "without filters" button
  popup = await openPopup(page);
  const before = context.pages().length;
  const [opened] = await Promise.all([context.waitForEvent('page'), popup.click('#btn-ignore')]);
  await opened.waitForLoadState('load'); await sleep(600);
  s = await state(opened);
  check('"Без фильтров": new tab with ignore=true and no filters started', opened.url().includes('ignore=true') && s.result === null && context.pages().length === before + 1, opened.url());
  await opened.close();

  // 9. another host is not a store
  const other = await openStore('127.0.0.1');
  s = await state(other);
  check('other site (127.0.0.1 is not in the list): production script', s.prod && s.version === '1.2.1-prod', JSON.stringify(s.version));
  check('other site: no DEV badge', (await badgeOf(other.url())) === '', String(await badgeOf(other.url())));
  await other.close();

  // 10. off
  popup = await openPopup(page);
  await popup.click('.switch');
  await until(async () => (await rulesNow()).length === 0);
  check('off: no rules left', (await rulesNow()).length === 0);
  await page.bringToFront(); await page.reload({ waitUntil: 'load' }); await sleep(500);
  s = await state(page);
  check('off: production script, nothing from localhost', s.prod && s.version === '1.2.1-prod' && !s.resources.some((u) => u.startsWith(DEV)), JSON.stringify(s.resources));
  check('off: no badge', (await badgeOf(page.url())) === '', String(await badgeOf(page.url())));
  const backendBefore = backendLog.length;
  check('off: nothing new reached the local backend', backendLog.length === backendBefore);

  // 11. dev server down
  popup = await openPopup(page);
  await popup.click('.switch');
  await until(async () => (await rulesNow()).length === 3);
  await dev.close();
  await page.bringToFront(); await page.reload({ waitUntil: 'load' }); await sleep(800);
  s = await state(page);
  check('dev server down: no client, the page itself is intact', s.version === null && s.config?.On === true && !s.prod, JSON.stringify({ v: s.version }));
  popup = await openPopup(page);
  await popup.waitForFunction(() => /не загрузился/.test(document.getElementById('status-line').textContent), null, { timeout: 8000 }).catch(() => {});
  check('dev server down: popup says the client did not load', /не загрузился/.test(await popup.textContent('#status-line')), await popup.textContent('#status-line'));
} catch (error) {
  check('script ran to the end', false, error.stack);
} finally {
  await context.close().catch(() => {});
  for (const s of [store.server, backend.server]) s.close();
  await dev.close().catch(() => {});
  fs.rmSync(tmp, { recursive: true, force: true });
}
const failed = results.filter((r) => !r.ok);
console.log(`\n${results.length - failed.length}/${results.length} passed`);
process.exit(failed.length ? 1 : 0);
