// Opens a live storefront in headless Chrome with the new client (orange-filters-<version>.js) and the generator's files put in place of the
// store's own: nothing is uploaded, the browser is told (Chrome DevTools Protocol, request interception) to take
//   <store>/content/OrangeFilters/js/orange-filters-<version>.js  from --client,
//   <store>/content/OrangeFilters/feeds/...                       from --feeds (a folder holding feeds/index.json),
// and the page's config tag is rewritten to have no token and the feeds address. Everything else is the real store: theme, product cards.
//
//   node tools/browser-check-feeds.mjs --store https://orange5.mybigcommerce.com --feeds <folder> --client dist/orange-filters-1.4.0.js
//        [--scenario category:/bedroom/bedroom-sets/king --scenario category:/living-room --scenario search:sofa --scenario nofile:/dining-room/barstools/]
//        [--set On=false] [--json report.json] [--live --client-name orange-filters-1.2.1.js]
//        [--shots <folder>] [--mobile]     screenshots of each category / search page once the filters are drawn; --mobile emulates a phone (drawer)
//
// Scenarios: `category:<address>` (filters, sorts, pagination, a facet and clear), `search:<phrase>`, `nofile:<address>` (a page the files do not
// cover: the theme's page must stay as it is), `off:<address>` (with On=false: no filters, no errors).
// Checks that no request to /graphql comes from the client, and that the order of the cards on the page is the order the client's own
// engine computes from the file (products are matched by ID in the card markup).
import { spawn } from 'node:child_process';
import fs from 'node:fs';
import net from 'node:net';
import os from 'node:os';
import path from 'node:path';
import { sortProducts } from '../../Scripts/storefront/src/engine/sort.js';
import { computeView, displayName } from '../../Scripts/storefront/src/engine/facets.js';
import { pageSlice, pageCount } from '../../Scripts/storefront/src/engine/paginate.js';
import { rangeBounds } from '../../Scripts/storefront/src/engine/ranges.js';
import { RANGES, synonymsFromConfig } from '../../Scripts/storefront/src/config.js';
import { buildSearchIndex } from '../../Scripts/storefront/src/search/index.js';
import { searchCatalog } from '../../Scripts/storefront/src/search/query.js';
import { createKeywordFilter } from '../../Scripts/storefront/src/search/category.js';
import { buildTree, hasTree, nodesForUrl, normalizeSelection, toggleNode, urlKeyOf } from '../../Scripts/storefront/src/engine/tree.js';
import { searchUrl } from '../../Scripts/storefront/src/view/grid.js';
import { feedFileName } from '../src/feedfile.js';

const args = process.argv.slice(2);
const option = (name) => { const i = args.indexOf(name); return i >= 0 ? args[i + 1] : null; };
const options = (name) => args.flatMap((a, i) => (a === name ? [args[i + 1]] : []));
const store = (option('--store') ?? '').replace(/\/$/, '');
const feedsDir = option('--feeds');
const clientFile = option('--client');
if (!store || !feedsDir || !clientFile) {
  console.error('usage: node tools/browser-check-feeds.mjs --store <https://shop> --feeds <folder> --client <orange-filters-x.y.z.js> [--scenario kind:arg ...] [--set On=false]');
  process.exit(2);
}
const scenarios = options('--scenario');
if (scenarios.length === 0) scenarios.push('category:/bedroom/bedroom-sets/king', 'category:/living-room', 'search:sofa', 'nofile:/dining-room/barstools/');
const overrides = Object.fromEntries(options('--set').map((s) => { const [k, ...v] = s.split('='); return [k, JSON.parse(v.join('='))]; }));
const shotsDir = option('--shots');
const mobile = args.includes('--mobile');
const expectTree = args.includes('--tree'); // the client draws the Category facet as a tree (1.8.0 and later)
const live = args.includes('--live'); // no substitutions: the store as it is, the files are read from --feeds only to know what to expect
const clientName = option('--client-name') ?? path.basename(clientFile);
const client = live ? null : fs.readFileSync(clientFile);
const UA = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36';
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

// ---- the generator's files
const feedsRoot = path.join(feedsDir, 'feeds');
const index = JSON.parse(fs.readFileSync(path.join(feedsRoot, 'index.json'), 'utf8'));
const readFeedFile = (file) => JSON.parse(fs.readFileSync(path.join(feedsRoot, index.build, file), 'utf8'));
const feedsUrl = `${store}/content/OrangeFilters/feeds`;

// ---- browser
const BROWSERS = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', '/usr/bin/google-chrome', '/usr/bin/chromium'];
const browserPath = BROWSERS.find((p) => fs.existsSync(p));
if (!browserPath) { console.error('no Chrome or Edge found'); process.exit(2); }
const freePort = () => new Promise((resolve, reject) => { const s = net.createServer(); s.listen(0, '127.0.0.1', () => { const { port } = s.address(); s.close(() => resolve(port)); }); s.on('error', reject); });
const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'feeds-browser-'));
const debugPort = await freePort();
const chrome = spawn(browserPath, ['--headless=new', '--disable-gpu', '--no-sandbox', '--no-first-run', '--disable-extensions', '--disable-sync', `--user-agent=${UA}`,
  `--user-data-dir=${profile}`, `--remote-debugging-port=${debugPort}`, '--remote-allow-origins=*', '--window-size=1400,1000', 'about:blank'], { stdio: 'ignore' });
for (let i = 0; i < 100; i++) { try { await (await fetch(`http://127.0.0.1:${debugPort}/json/version`)).json(); break; } catch { await sleep(100); } }

class Tab {
  constructor(socket) { this.socket = socket; this.next = 0; this.pending = new Map(); this.handlers = new Map(); socket.onmessage = (e) => this.onMessage(JSON.parse(e.data)); }
  onMessage(m) {
    if (m.id && this.pending.has(m.id)) { const { resolve } = this.pending.get(m.id); this.pending.delete(m.id); resolve(m); return; }
    for (const h of this.handlers.get(m.method) ?? []) h(m.params);
  }
  send(method, params = {}) { return new Promise((resolve) => { const id = ++this.next; this.pending.set(id, { resolve }); this.socket.send(JSON.stringify({ id, method, params })); }); }
  on(method, h) { this.handlers.set(method, [...(this.handlers.get(method) ?? []), h]); }
  async eval(expression) { const r = await this.send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true }); return r.result?.result?.value; }
  async until(expression, timeoutMs = 30000, step = 150) { const end = Date.now() + timeoutMs; while (Date.now() < end) { if (await this.eval(expression)) return true; await sleep(step); } return false; }
}

/** The page's HTML with the config tag made tokenless and the client's script swapped for the new one. */
function rewrite(html) {
  let found = false;
  const out = html.replace(/window\.OrangeFiltersConfig=(\{.*?\});/s, (all, json) => {
    found = true;
    const config = JSON.parse(json);
    for (const key of ['token', 'tokenExpires', 'channelId']) delete config[key];
    return `window.OrangeFiltersConfig=${JSON.stringify({ ...config, feedsUrl, version: clientName.replace(/\D*(\d+\.\d+\.\d+).*/, '$1'), ...overrides })};`;
  }).replace(/orange-filters-\d+\.\d+\.\d+\.js/, clientName);
  return { html: out, found, scriptSwapped: out.includes(clientName) };
}

async function openTab(url) {
  const target = await (await fetch(`http://127.0.0.1:${debugPort}/json/new?about:blank`, { method: 'PUT' })).json();
  const socket = new WebSocket(target.webSocketDebuggerUrl);
  await new Promise((resolve, reject) => { socket.onopen = resolve; socket.onerror = () => reject(new Error('devtools socket failed')); });
  const tab = new Tab(socket);
  tab.targetId = target.id;
  tab.log = { requests: [], exceptions: [], consoleErrors: [], feedRequests: [], rewritten: null };

  tab.on('Network.requestWillBeSent', (p) => {
    const frames = p.initiator?.stack?.callFrames ?? [];
    tab.log.requests.push({ url: p.request.url, fromClient: frames.some((f) => f.url.includes(clientName)) || p.initiator?.url?.includes(clientName) });
  });
  tab.on('Runtime.exceptionThrown', (p) => tab.log.exceptions.push(`${p.exceptionDetails.text} ${p.exceptionDetails.exception?.description ?? ''} @ ${p.exceptionDetails.url ?? ''}`.slice(0, 300)));
  tab.on('Runtime.consoleAPICalled', (p) => { if (p.type === 'error') tab.log.consoleErrors.push((p.args ?? []).map((a) => a.value ?? a.description ?? '').join(' ').slice(0, 300)); });
  tab.on('Fetch.requestPaused', async (p) => {
    const { requestId, request, resourceType } = p;
    const respond = (code, body, type) => tab.send('Fetch.fulfillRequest', { requestId, responseCode: code, responseHeaders: [{ name: 'Content-Type', value: type }, { name: 'Cache-Control', value: 'no-store' }], body: Buffer.from(body).toString('base64') });
    try {
      if (request.url.startsWith(`${feedsUrl}/`)) {
        const rest = request.url.slice(feedsUrl.length + 1).split('?')[0];
        tab.log.feedRequests.push(rest);
        const file = rest === 'index.json' ? path.join(feedsRoot, 'index.json') : path.join(feedsRoot, rest);
        if (fs.existsSync(file) && fs.statSync(file).isFile()) return void (await respond(200, fs.readFileSync(file), 'application/json'));
        return void (await respond(404, 'not found', 'text/plain'));
      }
      if (request.url.split('?')[0] === `${store}/content/OrangeFilters/js/${clientName}`) return void (await respond(200, client, 'application/javascript'));
      if (resourceType === 'Document' && request.url === url) {
        const real = await fetch(url, { headers: { 'User-Agent': UA } });
        const body = rewrite(await real.text());
        tab.log.rewritten = { configFound: body.found, scriptSwapped: body.scriptSwapped, status: real.status };
        return void (await respond(real.status, body.html, 'text/html; charset=utf-8'));
      }
      await tab.send('Fetch.continueRequest', { requestId });
    } catch (error) {
      await tab.send('Fetch.failRequest', { requestId, errorReason: 'Failed' }).catch(() => {});
    }
  });
  for (const domain of ['Network', 'Runtime', 'Page']) await tab.send(`${domain}.enable`);
  if (mobile) {
    await tab.send('Network.setUserAgentOverride', { userAgent: 'Mozilla/5.0 (iPhone; CPU iPhone OS 16_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/16.0 Mobile/15E148 Safari/604.1' });
    await tab.send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 2, mobile: true });
  }
  if (live) tab.log.rewritten = { configFound: true, scriptSwapped: true, status: 'live, nothing substituted' };
  else await tab.send('Fetch.enable', { patterns: [{ urlPattern: '*' }] });
  await tab.send('Page.navigate', { url });
  return tab;
}

/** A screenshot of the page as it is now (only with --shots). */
async function shot(tab, name) {
  if (!shotsDir) return;
  fs.mkdirSync(shotsDir, { recursive: true });
  const r = await tab.send('Page.captureScreenshot', { format: 'png' });
  if (r.result?.data) fs.writeFileSync(path.join(shotsDir, `${name.replace(/[^\w.-]+/g, '_')}${mobile ? '-phone' : '-desktop'}.png`), Buffer.from(r.result.data, 'base64'));
}

const closeTab = async (tab) => { try { tab.socket.close(); await fetch(`http://127.0.0.1:${debugPort}/json/close/${tab.targetId}`); } catch { /* the browser is closed at the end */ } };

// ---- reading the page
const cardIds = (tab, known) => tab.eval(`(() => { const known = new Set(${JSON.stringify(known)}); return Array.from(document.querySelectorAll('.productGrid li.product'), (li) => { const m = li.outerHTML.match(/id="(\\d+)"/g) || []; const id = m.map((s) => Number(s.slice(4, -1))).find((n) => known.has(n)); return id === undefined ? null : id; }); })()`);
const sameIds = (a, b) => Array.isArray(a) && a.length === b.length && a.every((v, i) => v === b[i]);
const inOrder = (seen, expected) => { let at = -1; return seen.every((id) => { at = expected.indexOf(id, at + 1); return at >= 0; }); };

/**
 * Waits for the grid to show `expected`. The cards are the theme's own, found by the theme's search on SKUs: it does not return every
 * product (SKUs with slashes, products the store does not sell on this channel). So the grid may show fewer cards than the engine lists;
 * what must hold is that the cards it shows are the right ones, in the engine's order. `exact` tells whether all arrived.
 */
async function waitIds(tab, known, expected, timeoutMs = 30000) {
  const end = Date.now() + timeoutMs;
  let seen = null;
  let steadySince = Date.now();
  let last = '';
  while (Date.now() < end) {
    seen = await cardIds(tab, known);
    if (sameIds(seen, expected)) return { ok: true, exact: true, seen };
    const key = JSON.stringify(seen);
    if (key !== last) { last = key; steadySince = Date.now(); }
    // a grid that has stopped changing for a while and holds only right cards in the right order is as complete as the theme's search makes it
    if (Array.isArray(seen) && seen.length > 0 && inOrder(seen, expected) && Date.now() - steadySince > 8000) return { ok: true, exact: false, seen };
    await sleep(250);
  }
  const partial = Array.isArray(seen) && inOrder(seen, expected);
  return { ok: false, exact: false, seen, partial };
}

const warnings = [];
const results = [];
const verdict = (scenario, name, ok, detail = '') => { results.push({ scenario, name, ok, detail }); console.log(`${ok ? 'PASS' : 'FAIL'} [${scenario}] ${name}${detail ? ` - ${detail}` : ''}`); };

/** Which of `products` the store's own search returns when asked the way the client asks (so the check does not blame the client for the theme). */
async function reachableCards(products, sort) {
  const found = new Set();
  for (let page = 1; page <= 4; page++) {
    const html = await (await fetch(searchUrl(store, products, page, sort), { headers: { 'User-Agent': UA } })).text();
    const cards = [...html.matchAll(/<li class="product[^>]*>[\s\S]*?<\/li>/g)];
    if (cards.length === 0) break;
    for (const card of cards) for (const m of card[0].matchAll(/id="(\d+)"/g)) found.add(Number(m[1]));
    if (products.every((p) => found.has(p.ID))) break;
  }
  return found;
}

/**
 * All expected cards: pass. Fewer: pass with a warning only when every card the store's search can return for these products is on the
 * page and the cards are in the engine's order; otherwise fail.
 */
async function gridVerdict(label, name, got, expected, products, sort) {
  if (got.exact) { verdict(label, name, true); return; }
  const byId = new Map(products.map((p) => [p.ID, p]));
  const reach = await reachableCards(expected.map((id) => byId.get(id)).filter(Boolean), sort);
  const shown = new Set(got.seen ?? []);
  const reachable = expected.filter((id) => reach.has(id));
  const complete = reachable.every((id) => shown.has(id)) && Array.isArray(got.seen) && inOrder(got.seen, expected);
  const missing = expected.filter((id) => !shown.has(id));
  if (complete) {
    const note = `${shown.size} of ${expected.length} cards: the store's own search does not return ${missing.length} of them (${missing.map((id) => `${id} ${JSON.stringify(byId.get(id)?.Sku ?? '')}`).join(', ')}); the others are shown, in order`;
    warnings.push({ scenario: label, name, note });
    verdict(label, name, true, `WARN ${note}`);
    return;
  }
  verdict(label, name, false, `expected ${JSON.stringify(expected)} seen ${JSON.stringify(got.seen)}; the store's search could return ${JSON.stringify(reachable)}`);
}

// Cards in the markup are not cards on the screen: a hidden wrapper (the theme's subcategory block holds the products on a parent category)
// leaves them in the DOM with no size. The grid is checked for cards a shopper can see.
const visibleCards = (tab) => tab.eval(`Array.from(document.querySelectorAll('li.product')).filter((e) => { const r = e.getBoundingClientRect(); const s = getComputedStyle(e); return r.width > 0 && r.height > 0 && s.visibility !== 'hidden' && s.display !== 'none' && Number(s.opacity) > 0.05; }).length`);
async function cardsVisible(label, tab, name, expectAtLeast = 1) {
  const seen = await visibleCards(tab);
  const sub = await tab.eval("Array.from(document.querySelectorAll('.subcategory-grid'), (e) => getComputedStyle(e).display + (e.querySelector('.productGrid') ? '+grid' : '')).join('|') || 'none'");
  verdict(label, `${name}: the cards are visible on the screen (${seen})`, seen >= Math.min(expectAtLeast, 1), `${seen} visible, ${await tab.eval("document.querySelectorAll('li.product').length")} in the markup; subcategory blocks: ${sub}; viewport ${await tab.eval('innerWidth')}`);
}

async function loaded(tab, expectKinds = ['category', 'search', 'skip']) {
  const ok = await tab.until('Boolean(window.OrangeFiltersResult)', 40000);
  return ok ? tab.eval('window.OrangeFiltersResult') : null;
}

function sharedChecks(label, tab, result) {
  verdict(label, 'the page config was rewritten (no token, feeds address) and the new script is the one loaded',
    Boolean(tab.log.rewritten?.configFound && tab.log.rewritten?.scriptSwapped), JSON.stringify(tab.log.rewritten));
  const graphql = tab.log.requests.filter((r) => /\/graphql/i.test(r.url));
  verdict(label, 'the client made no request to /graphql', graphql.every((r) => !r.fromClient), `${graphql.length} /graphql requests on the page, ${graphql.filter((r) => r.fromClient).length} from the client`);
  verdict(label, 'no script error on the page', tab.log.exceptions.length === 0, tab.log.exceptions.slice(0, 2).join(' | '));
  void result;
}

async function categoryScenario(address) {
  const label = `category ${address}`;
  const file = feedFileName(address);
  const body = readFeedFile(file);
  const known = body.feed.ProductsView;
  const ids = known.map((p) => p.ID);
  // the Category facet is a tree when the file lists subcategories and the client knows trees (--tree: 1.8.0 and later)
  const fileTree = hasTree(body.feed.Subcategories) ? buildTree({ rootId: body.category?.id, rootName: body.category?.name, subcategories: body.feed.Subcategories }, known) : null;
  const tree = expectTree ? fileTree : null;
  const tab = await openTab(`${store}${address}`);
  try {
    const result = await loaded(tab);
    verdict(label, 'the client built the filters from the file', result?.kind === 'category' && result.products === known.length, JSON.stringify(result));
    sharedChecks(label, tab, result);
    verdict(label, 'the client asked for the index and one category file, nothing else of the feeds', tab.log.feedRequests.filter((f) => f !== 'index.json').length === 1 && tab.log.feedRequests[0] === 'index.json', tab.log.feedRequests.join(', '));
    if (result?.kind !== 'category') return;

    const sort = (list, key) => sortProducts(list, key);
    await tab.until("Boolean(document.querySelector('#sort1'))", 20000); // the result is announced before the sidebar is built
    const sortKey = await tab.eval("document.querySelector('#sort1') && document.querySelector('#sort1').value");
    const firstPage = (list, key, page = 1) => pageSlice(sort(list, key), page).map((p) => p.ID);
    const treeOnPage = await tab.eval("!!document.querySelector('#filterDiv .of-tree-facet')");
    verdict(label, `the Category facet is ${tree ? 'a tree' : 'a flat list'} (${fileTree ? `the file lists ${body.feed.Subcategories.length} subcategories` : 'no subcategories in the file'}${expectTree ? '' : ', client without trees'})`, treeOnPage === Boolean(tree));
    const facetBoxes = await tab.eval("document.querySelectorAll('#filterDiv input[data-facet], #filterDiv input[data-tree-node]').length");
    verdict(label, 'facets are on the page', facetBoxes > 0, `${facetBoxes} values`);
    await shot(tab, `${label}-panel`);
    let got = await waitIds(tab, ids, firstPage(known, sortKey));
    await gridVerdict(label, `first page of the grid is the engine's first page in "${sortKey}" order (cards of the store, ${known.length} products)`, got, firstPage(known, sortKey), known, sortKey);

    for (const key of ['alphaasc', 'alphadesc', 'priceasc', 'pricedesc', 'bestselling', 'featured']) {
      await tab.eval(`(() => { const s = document.querySelector('#sort1'); s.value = ${JSON.stringify(key)}; s.dispatchEvent(new Event('change', { bubbles: true })); })()`);
      got = await waitIds(tab, ids, firstPage(known, key));
      await gridVerdict(label, `sort "${key}" reorders the grid as the engine does`, got, firstPage(known, key), known, key);
    }

    const pages = pageCount(known.length);
    if (pages > 1) {
      await tab.eval("document.querySelector('.pagination [data-pageindex=\"2\"]').click()");
      got = await waitIds(tab, ids, firstPage(known, 'featured', 2));
      await gridVerdict(label, `page 2 of ${pages} shows the next products`, got, firstPage(known, 'featured', 2), known, 'featured');
      await tab.eval("document.querySelector('.pagination [data-pageindex=\"1\"]').click()");
      await waitIds(tab, ids, firstPage(known, 'featured', 1));
    } else {
      verdict(label, 'no pagination for one page', await tab.eval("!document.querySelector('.pagination [data-pageindex]')"));
    }

    // one facet value that cuts the list to something smaller than a page
    const view = computeView(known, { selection: new Map(), ranges: {}, hiddenFacets: new Set(), tree });
    let pick = null;
    for (const facet of view.facets) {
      if (tree && facet.name === 'Category') continue; // the tree has its own checks below
      const value = facet.values.find((v) => v.count >= 2 && v.count < known.length);
      const visible = facet.values.filter((v) => v.count > 0).slice(0, 15).includes(value);
      if (value && visible) { pick = { facet: facet.name, value: value.name }; break; }
    }
    if (pick) {
      const selection = new Map([[pick.facet, new Set([pick.value])]]);
      const filtered = computeView(known, { selection, ranges: {}, hiddenFacets: new Set() }).products;
      await tab.eval(`(() => { const b = Array.from(document.querySelectorAll('input[data-facet]')).find((i) => i.dataset.facet === ${JSON.stringify(pick.facet)} && i.dataset.value === ${JSON.stringify(pick.value)}); b.click(); })()`);
      got = await waitIds(tab, ids, firstPage(filtered, 'featured'));
      await gridVerdict(label, `facet ${pick.facet} = ${pick.value} leaves ${filtered.length} products, in order`, got, firstPage(filtered, 'featured'), known, 'featured');
      await cardsVisible(label, tab, `facet ${pick.facet} = ${pick.value}`, filtered.length);
      const chipLabels = await tab.eval("Array.from(document.querySelectorAll('#activeFilters .of-chip-label'), (e) => e.textContent).join('|')");
      verdict(label, 'the selection is shown as a chip above the grid', chipLabels === displayName(pick.facet, pick.value), String(chipLabels));
      await tab.eval("document.querySelector('#activeFilters [data-action=\"chip\"]').click()");
      got = await waitIds(tab, ids, firstPage(known, 'featured'));
      await gridVerdict(label, "the chip's x removes the filter and brings the whole list back", got, firstPage(known, 'featured'), known, 'featured');
      verdict(label, 'without a selection the chips strip takes no room', await tab.eval("(() => { const b = document.querySelector('#activeFilters'); return !b || b.getBoundingClientRect().height === 0; })()"));
      await tab.eval(`(() => { const b = Array.from(document.querySelectorAll('input[data-facet]')).find((i) => i.dataset.facet === ${JSON.stringify(pick.facet)} && i.dataset.value === ${JSON.stringify(pick.value)}); b.click(); })()`);
      got = await waitIds(tab, ids, firstPage(filtered, 'featured'));
      await tab.eval("document.querySelector('#activeFilters [data-action=\"clear\"]').click()");
      got = await waitIds(tab, ids, firstPage(known, 'featured'));
      await gridVerdict(label, "the chips strip's Clear all brings the whole list back", got, firstPage(known, 'featured'), known, 'featured');
    }

    // the price slider: a handle that is dragged filters nothing, a released one applies the range; the chip's x puts it back
    const priceDef = RANGES.find((r) => r.name === 'price');
    const bounds = rangeBounds(known, priceDef);
    if (bounds && bounds.min < bounds.max && await tab.eval("!!document.querySelector('#rsloprice')")) {
      const from = Math.round(bounds.min + (bounds.max - bounds.min) * 0.25);
      const inRange = computeView(known, { selection: new Map(), ranges: { price: { min: String(from), max: '' } }, hiddenFacets: new Set() }).products;
      const fire = (events) => tab.eval(`(() => { const h = document.querySelector('#rsloprice'); h.value = '${from}'; ${events.map((e) => `h.dispatchEvent(new Event('${e}', { bubbles: true }));`).join(' ')} })()`);
      const idsBefore = await cardIds(tab, ids);
      await fire(['input']);
      verdict(label, 'price slider: dragging a handle changes the number and filters nothing', (await tab.eval("document.querySelector('#minvalprice').value")) === String(from) && sameIds(await cardIds(tab, ids), idsBefore) && !(await tab.eval('location.search')).includes('price='));
      await fire(['change']);
      got = await waitIds(tab, ids, firstPage(inRange, 'featured'));
      await gridVerdict(label, `price slider: releasing the handle leaves ${inRange.length} products from $${from}, in order`, got, firstPage(inRange, 'featured'), known, 'featured');
      verdict(label, 'price slider: a chip and the address carry the range', (await tab.eval("Array.from(document.querySelectorAll('#activeFilters .of-chip-label'), (e) => e.textContent).join('|')")).startsWith('Price: from') && (await tab.eval('location.search')).includes(`price=${from}-`));
      await tab.eval("document.querySelector('#activeFilters [data-action=\"chip-range\"]').click()");
      got = await waitIds(tab, ids, firstPage(known, 'featured'));
      await gridVerdict(label, "price slider: the chip's x brings the whole list back", got, firstPage(known, 'featured'), known, 'featured');
      verdict(label, 'price slider: the handle is back on its bound', Number(await tab.eval("document.querySelector('#rsloprice').value")) === bounds.min);
    }

    // search inside a long facet: only the list changes, never the selection or the grid
    const big = view.facets.find((f) => !(tree && f.name === 'Category') && f.values.filter((v) => v.count > 0).length > 10);
    if (big) {
      const listed = big.values.filter((v) => v.count > 0);
      const needle = displayName(big.name, listed[0].name).slice(0, 3).toLowerCase();
      const wanted = listed.filter((v) => displayName(big.name, v.name).toLowerCase().includes(needle)).length;
      const rows = () => tab.eval(`document.querySelectorAll('#filterDiv input[data-facet=${JSON.stringify(big.name)}]').length`);
      const cardsBefore = await cardIds(tab, ids);
      await tab.eval(`(() => { const b = Array.from(document.querySelectorAll('.of-search')).find((e) => e.dataset.ofSearch === ${JSON.stringify(big.name)}); b.focus(); b.value = ${JSON.stringify(needle)}; b.dispatchEvent(new Event('input', { bubbles: true })); })()`);
      verdict(label, `facet ${big.name}: ${listed.length} values have a search box and no "Show More"`, await tab.eval(`!!Array.from(document.querySelectorAll('.of-search')).find((e) => e.dataset.ofSearch === ${JSON.stringify(big.name)}) && !Array.from(document.querySelectorAll('[data-action="more"]')).some((e) => e.dataset.facet === ${JSON.stringify(big.name)})`));
      verdict(label, `facet ${big.name}: searching "${needle}" leaves ${wanted} values`, (await rows()) === wanted, `${await rows()} rows`);
      verdict(label, 'the search changes neither the grid nor the address', sameIds(await cardIds(tab, ids), cardsBefore) && !(await tab.eval('location.search')).includes(encodeURIComponent(big.name)));
      await tab.eval(`(() => { const b = Array.from(document.querySelectorAll('.of-search')).find((e) => e.dataset.ofSearch === ${JSON.stringify(big.name)}); b.value = ''; b.dispatchEvent(new Event('input', { bubbles: true })); })()`);
    }

    // 1.7.1: every facet whose values are written out has a search box, circles alone have none; only a long list scrolls
    const facetsOnPage = await tab.eval(`Array.from(document.querySelectorAll('#filterDiv .of-facet'), (f) => ({
      name: (f.querySelector('.of-head') || {}).textContent || '',
      text: f.querySelectorAll('.of-row, .of-size').length, circles: f.querySelectorAll('.of-swatch').length,
      search: !!f.querySelector('.of-search'), scroll: !!f.querySelector('.of-scroll'), tree: !!f.querySelector('.of-tree'),
      values: f.querySelectorAll('input[type=checkbox]').length }))`);
    const badSearch = facetsOnPage.filter((f) => f.search !== f.text > 0);
    verdict(label, `${facetsOnPage.length} facets: a search box exactly where values are written out (${facetsOnPage.filter((f) => f.search).length} with, ${facetsOnPage.filter((f) => !f.search).length} circles only)`, facetsOnPage.length > 0 && badSearch.length === 0, badSearch.map((f) => f.name).join(', '));
    const badScroll = facetsOnPage.filter((f) => f.scroll && f.values <= 10);
    verdict(label, 'only a list of more than ten values scrolls', badScroll.length === 0, badScroll.map((f) => `${f.name}(${f.values})`).join(', '));
    const short = facetsOnPage.find((f) => !f.tree && f.search && f.values >= 2 && f.values <= 10);
    if (short) {
      const facetName = await tab.eval(`(Array.from(document.querySelectorAll('#filterDiv .of-facet')).find((f) => ((f.querySelector('.of-head') || {}).textContent || '') === ${JSON.stringify(short.name)}).querySelector('.of-search') || {}).dataset.ofSearch`);
      const shortValues = view.facets.find((f) => f.name === facetName).values.filter((v) => v.count > 0);
      const needle = displayName(facetName, shortValues[shortValues.length - 1].name).slice(0, 2).toLowerCase();
      const wanted = shortValues.filter((v) => displayName(facetName, v.name).toLowerCase().includes(needle)).length;
      const cardsBefore = await cardIds(tab, ids);
      await tab.eval(`(() => { const b = Array.from(document.querySelectorAll('.of-search')).find((e) => e.dataset.ofSearch === ${JSON.stringify(facetName)}); b.focus(); b.value = ${JSON.stringify(needle)}; b.dispatchEvent(new Event('input', { bubbles: true })); })()`);
      const left = await tab.eval(`document.querySelectorAll('#filterDiv input[data-facet=${JSON.stringify(facetName)}]').length`);
      verdict(label, `short facet ${facetName} (${shortValues.length} values): searching "${needle}" leaves ${wanted}, the grid stays`, left === wanted && sameIds(await cardIds(tab, ids), cardsBefore), `${left} values`);
      await shot(tab, `${label}-short-facet-search`);
      await tab.eval(`(() => { const b = Array.from(document.querySelectorAll('.of-search')).find((e) => e.dataset.ofSearch === ${JSON.stringify(facetName)}); b.value = ''; b.dispatchEvent(new Event('input', { bubbles: true })); })()`);
    } else {
      verdict(label, 'a short text facet to type in (none on this page)', true, 'skipped');
    }

    if (tree) await treeChecks(tab, { label, address, known, ids, tree, rootId: String(body.category?.id), firstPage });

    // 1.7.0 keyword box still works under 1.7.1: a word narrows the grid exactly as the client's own filter computes
    if (await tab.eval("!!document.querySelector('#of-keyword')")) {
      const synonyms = synonymsFromConfig(JSON.parse(await tab.eval('JSON.stringify((window.OrangeFiltersConfig || {}).synonyms || [])')));
      const word = (known.map((p) => String(p.Name).split(/\s+/).find((w) => /^[a-z]{5,}$/i.test(w))).filter(Boolean)[Math.floor(known.length / 2)] || 'chair').toLowerCase();
      const narrowed = createKeywordFilter(known, { synonyms })(word);
      await tab.eval(`(() => { const b = document.querySelector('#of-keyword'); b.focus(); b.value = ${JSON.stringify(word)}; b.dispatchEvent(new Event('input', { bubbles: true })); })()`);
      got = await waitIds(tab, ids, firstPage(narrowed, 'featured'));
      await gridVerdict(label, `keyword box: "${word}" leaves ${narrowed.length} products, in order`, got, firstPage(narrowed, 'featured'), known, 'featured');
      await tab.eval("document.querySelector('#activeFilters [data-action=\"chip-keyword\"]').click()");
      got = await waitIds(tab, ids, firstPage(known, 'featured'));
      await gridVerdict(label, "keyword box: the keyword chip's x brings the whole list back", got, firstPage(known, 'featured'), known, 'featured');
    } else {
      verdict(label, 'keyword box on the category page', false, 'no #of-keyword');
    }
  } finally { await closeTab(tab); }
}

// ---- the Category tree (1.8.0, filter-panel-search-and-tree): the drawn tree, a parent, a child under it, the node of the category itself,
// the tree's search and an old link, each compared with what the client's own engine computes from the file
async function treeChecks(tab, { label, address, known, ids, tree, rootId, firstPage }) {
  const NONE = new Set();
  const viewOf = (picked) => computeView(known, { selection: picked.size ? new Map([['Category', picked]]) : new Map(), ranges: {}, hiddenFacets: NONE, tree });
  const counts = new Map(viewOf(new Set()).facets.find((f) => f.name === 'Category').values.map((v) => [v.name, v.count]));
  const has = (id) => (counts.get(id) || 0) > 0;
  const box = (id) => `document.querySelector('#filterDiv input[data-tree-node="${id}"]')`;
  const click = (selector) => tab.eval(`(() => { const e = ${selector}; if (e) e.click(); return !!e; })()`);
  const same = (a, b) => a.length === b.length && a.every((x, i) => x === b[i]);

  const roots = tree.roots.filter(has);
  const drawnRoots = await tab.eval("Array.from(document.querySelectorAll('#filterDiv .of-tree-root > .of-node > .of-node-row .of-name'), (e) => e.textContent)");
  verdict(label, `tree: the roots are the subcategories with products in menu order${tree.nodes.get(rootId)?.own ? ', the category itself last' : ''} (${roots.length})`, same(drawnRoots, roots.map((id) => tree.nodes.get(id).name)), drawnRoots.join('|'));
  const drawnCounts = await tab.eval("Array.from(document.querySelectorAll('#filterDiv .of-tree-root > .of-node > .of-node-row .of-count'), (e) => Number(e.textContent))");
  verdict(label, 'tree: a root counts its whole branch', same(drawnCounts, roots.map((id) => counts.get(id))), drawnCounts.join('|'));
  await shot(tab, `${label}-tree`);

  // a parent: open it, check it, then uncheck one of its children
  const parent = roots.find((id) => tree.nodes.get(id).children.filter(has).length >= 2 && counts.get(id) < known.length);
  if (parent) {
    const name = tree.nodes.get(parent).name;
    const kids = tree.nodes.get(parent).children.filter(has);
    await click(`document.querySelector('#filterDiv [data-action="tree-toggle"][data-node="${parent}"]')`);
    const drawnKids = await tab.eval(`Array.from(${box(parent)}.closest('.of-node').querySelectorAll(':scope > .of-tree > .of-node > .of-node-row .of-name'), (e) => e.textContent)`);
    verdict(label, `tree: + opens ${name} and shows its ${kids.length} subcategories`, same(drawnKids, kids.map((id) => tree.nodes.get(id).name)), drawnKids.join('|'));

    let picked = toggleNode(tree, new Set(), parent);
    await click(box(parent));
    let expected = viewOf(picked).products;
    let got = await waitIds(tab, ids, firstPage(expected, 'featured'));
    await gridVerdict(label, `tree: checking ${name} leaves its branch, ${expected.length} products, in order`, got, firstPage(expected, 'featured'), known, 'featured');
    await cardsVisible(label, tab, `tree: ${name}`, expected.length);
    verdict(label, `tree: the subcategories of a checked ${name} are checked too`, await tab.eval(`[${kids.map((id) => `"${id}"`).join(',')}].every((id) => { const b = document.querySelector('#filterDiv input[data-tree-node="' + id + '"]'); return b && b.checked; })`));
    const chip = await tab.eval("Array.from(document.querySelectorAll('#activeFilters .of-chip-label'), (e) => e.textContent).join('|')");
    const query = new URLSearchParams(await tab.eval('location.search'));
    verdict(label, `tree: the chip says ${name}, the address carries Category=${urlKeyOf(tree, parent)}`, chip === name && query.getAll('Category').join('|') === urlKeyOf(tree, parent), `${chip} / ${query.getAll('Category').join('|')}`);

    picked = toggleNode(tree, picked, kids[0]);
    await click(box(kids[0]));
    expected = viewOf(picked).products;
    got = await waitIds(tab, ids, firstPage(expected, 'featured'));
    await gridVerdict(label, `tree: unchecking ${tree.nodes.get(kids[0]).name} keeps its siblings, ${expected.length} products, in order`, got, firstPage(expected, 'featured'), known, 'featured');
    verdict(label, `tree: ${name} now shows a dash, ${tree.nodes.get(kids[1]).name} stays checked`, await tab.eval(`${box(parent)}.indeterminate && !${box(parent)}.checked && ${box(kids[1])}.checked`));
    await shot(tab, `${label}-tree-partial`);
    await click("document.querySelector('#activeFilters [data-action=\"clear\"]')");
    got = await waitIds(tab, ids, firstPage(known, 'featured'));
    await gridVerdict(label, 'tree: Clear all brings the whole list back', got, firstPage(known, 'featured'), known, 'featured');
  } else {
    verdict(label, 'tree: a root with two subcategories to check (none on this page)', true, 'skipped');
  }

  // the node of the category itself: the products that sit directly in it
  if (tree.nodes.get(rootId)?.own && has(rootId)) {
    const expected = viewOf(new Set([rootId])).products;
    await click(box(rootId));
    const got = await waitIds(tab, ids, firstPage(expected, 'featured'));
    await gridVerdict(label, `tree: the node "${tree.nodes.get(rootId).name}" leaves the ${expected.length} products that sit directly in the category`, got, firstPage(expected, 'featured'), known, 'featured');
    await click("document.querySelector('#activeFilters [data-action=\"clear\"]')");
    await waitIds(tab, ids, firstPage(known, 'featured'));
  }

  // the tree's own search: the matches and their ancestors
  const deep = [...tree.nodes.values()].find((n) => n.parent !== null && has(n.id) && tree.nodes.get(n.parent).parent !== null) || [...tree.nodes.values()].find((n) => n.parent !== null && has(n.id));
  if (deep) {
    const needle = deep.name.slice(0, 4).toLowerCase();
    const matchesBelow = (id) => has(id) && (tree.nodes.get(id).name.toLowerCase().includes(needle) || tree.nodes.get(id).children.some(matchesBelow));
    const expectedCount = [...tree.nodes.keys()].filter(matchesBelow).length;
    await tab.eval(`(() => { const b = Array.from(document.querySelectorAll('.of-search')).find((e) => e.dataset.ofSearch === 'Category'); b.focus(); b.value = ${JSON.stringify(needle)}; b.dispatchEvent(new Event('input', { bubbles: true })); })()`);
    const drawn = await tab.eval("document.querySelectorAll('#filterDiv .of-tree-facet input[data-tree-node]').length");
    verdict(label, `tree: searching "${needle}" shows the ${expectedCount} matching nodes with their ancestors, opened`, drawn === expectedCount, `${drawn} drawn`);
    await shot(tab, `${label}-tree-search`);
    await tab.eval("(() => { const b = Array.from(document.querySelectorAll('.of-search')).find((e) => e.dataset.ofSearch === 'Category'); b.value = ''; b.dispatchEvent(new Event('input', { bubbles: true })); })()");
  }

  // an old link to the flat list: a name used by several nodes picks them all
  const names = new Map();
  for (const n of tree.nodes.values()) if (has(n.id)) names.set(n.name, (names.get(n.name) || 0) + 1);
  const twin = [...names].find(([, n]) => n >= 2)?.[0] ?? deep?.name;
  if (twin) {
    const picked = normalizeSelection(tree, nodesForUrl(tree, twin));
    const expected = viewOf(picked).products;
    const linked = await openTab(`${store}${address}?Category=${encodeURIComponent(twin)}`);
    try {
      await loaded(linked);
      await linked.until("Boolean(document.querySelector('#filterDiv .of-tree-facet'))", 20000);
      const got = await waitIds(linked, ids, firstPage(expected, 'featured'));
      await gridVerdict(label, `tree: an old link Category=${twin} picks ${picked.size} node(s), ${expected.length} products, in order`, got, firstPage(expected, 'featured'), known, 'featured');
      const checked = await linked.eval(`[${[...picked].map((id) => `"${id}"`).join(',')}].every((id) => { const b = document.querySelector('#filterDiv input[data-tree-node="' + id + '"]'); return b && b.checked; })`);
      verdict(label, 'tree: the linked nodes are drawn checked, their branches opened', checked);
    } finally { await closeTab(linked); }
  }
}

// A category opened the way a shopper (or a shared link) does: with the filters already in the address. The grid must hold what the engine computes
// for that selection, and no card may be missing. `link:/dining-room?Category=Bar+Sets`
async function linkScenario(target) {
  const label = `link ${target}`;
  const [address, query = ''] = target.split('?');
  const body = readFeedFile(feedFileName(address));
  const known = body.feed.ProductsView;
  const ids = known.map((p) => p.ID);
  const fileTree = hasTree(body.feed.Subcategories) ? buildTree({ rootId: body.category?.id, rootName: body.category?.name, subcategories: body.feed.Subcategories }, known) : null;
  const tree = expectTree ? fileTree : null;
  const selection = new Map();
  for (const [name, value] of new URLSearchParams(query)) {
    if (['arg', 'pageCount', 'q'].includes(name)) continue;
    if (!selection.has(name)) selection.set(name, new Set());
    selection.get(name).add(value);
  }
  if (tree && selection.has('Category')) selection.set('Category', normalizeSelection(tree, [...selection.get('Category')].flatMap((v) => nodesForUrl(tree, v))));
  const expected = computeView(known, { selection, ranges: {}, hiddenFacets: new Set(), tree }).products;
  const tab = await openTab(`${store}${address}${query ? `?${query}` : ''}`);
  try {
    const result = await loaded(tab);
    verdict(label, 'the client built the filters from the file', result?.kind === 'category', JSON.stringify(result));
    sharedChecks(label, tab, result);
    await tab.until("Boolean(document.querySelector('#sort1'))", 20000);
    const sortKey = await tab.eval("document.querySelector('#sort1') && document.querySelector('#sort1').value");
    const want = pageSlice(sortProducts(expected, sortKey), 1).map((p) => p.ID);
    const got = await waitIds(tab, ids, want, 30000);
    await gridVerdict(label, `first page of the grid shows the ${expected.length} products of the address, in order`, got, want, known, sortKey);
    const cards = await tab.eval("document.querySelectorAll('li.product').length");
    verdict(label, `the grid holds cards (${cards}, expected ${want.length})`, cards >= Math.min(want.length, 1), `${cards} li.product`);
    await cardsVisible(label, tab, 'the address', want.length);
    await shot(tab, `${label.replace(/[?=&+]/g, '_')}`);
  } finally { await closeTab(tab); }
}

async function searchScenario(phrase) {
  const label = `search ${phrase}`;
  const all = JSON.parse(fs.readFileSync(path.join(feedsRoot, index.build, 'all-products.json'), 'utf8')).products;
  const tab = await openTab(`${store}/search.php?search_query=${encodeURIComponent(phrase)}`);
  try {
    const result = await loaded(tab);
    // what the client should show: the same search (src/search) with the synonyms of the page's config
    const synonyms = synonymsFromConfig(JSON.parse(await tab.eval('JSON.stringify((window.OrangeFiltersConfig || {}).synonyms || [])')));
    const { products: found, partial } = searchCatalog(buildSearchIndex(all), all, phrase, { synonyms });
    verdict(label, `the client used the new search (partial matches: ${partial ? 'yes' : 'no'})`, result?.searchFallback === false && result?.searchPartial === partial, JSON.stringify(result));
    verdict(label, `the client found ${found.length} products in the file of all products`, result?.kind === 'search' && result.products === found.length, JSON.stringify(result));
    sharedChecks(label, tab, result);
    // a later search in the same build (same browser profile) reads the file and the search index from IndexedDB: only index.json goes out
    if (result?.fromCache) {
      verdict(label, 'a repeated search in the build: only the index was asked for, the file and the search index came from the browser store',
        tab.log.feedRequests.join(',') === 'index.json' && result.searchIndexFromCache === true, `${tab.log.feedRequests.join(', ')}; ${JSON.stringify(result)}`);
    } else {
      verdict(label, 'the client asked for the index and all-products only', tab.log.feedRequests.join(',') === `index.json,${index.build}/all-products.json`, tab.log.feedRequests.join(', '));
    }
    if (result?.kind !== 'search') return;
    const heading = await (async () => { await tab.until("Boolean(document.querySelector('#search-results-heading h1'))", 15000); return tab.eval("document.querySelector('#search-results-heading h1') && document.querySelector('#search-results-heading h1').textContent"); })();
    verdict(label, 'the heading says how many results', typeof heading === 'string' && heading.includes(`${found.length} results for '${phrase}'`), String(heading));
    const note = await tab.eval("(document.querySelector('#search-results-heading .of-partial') || {}).textContent || null");
    verdict(label, `the note "Showing partial matches" is ${partial ? 'shown' : 'not shown'}`, partial ? note === 'Showing partial matches' : note === null, String(note));
    // the store analytics: one GA4 `search` event for the page
    const searchEvents = "JSON.stringify((window.dataLayer || []).filter((e) => e && e.event === 'search'))";
    const events = JSON.parse(await tab.eval(searchEvents));
    const term = phrase.replace(/\s+/g, ' ').trim().slice(0, 100);
    verdict(label, `one search event in dataLayer (search_term ${JSON.stringify(term)}, results_count ${found.length})`,
      events.length === 1 && events[0].search_term === term && events[0].results_count === found.length, JSON.stringify(events));
    await tab.until("Boolean(document.querySelector('#sort1'))", 20000);
    const sortKey = await tab.eval("document.querySelector('#sort1') && document.querySelector('#sort1').value");
    verdict(label, 'the sort is "Relevance", offered first', sortKey === 'relevance' && (await tab.eval("document.querySelector('#sort1 option').value")) === 'relevance', String(sortKey));
    const expected = pageSlice(sortProducts(found, sortKey), 1).map((p) => p.ID);
    const got = await waitIds(tab, all.map((p) => p.ID), expected);
    await gridVerdict(label, "first page of results is the engine's first page", got, expected, all, sortKey);
    await shot(tab, `search-${phrase}`);
    if (found.length > 1) {
      await tab.eval("(() => { const s = document.querySelector('#sort1'); s.value = 'priceasc'; s.dispatchEvent(new Event('change', { bubbles: true })); })()");
      const byPrice = pageSlice(sortProducts(found, 'priceasc'), 1).map((p) => p.ID);
      await gridVerdict(label, 'after "Price: Ascending" the first page is ordered by price', await waitIds(tab, all.map((p) => p.ID), byPrice), byPrice, all, 'priceasc');
      verdict(label, 'the address keeps the chosen sort', (await tab.eval('location.search')).includes('arg=priceasc'), await tab.eval('location.search'));
      verdict(label, 'changing the sort sends no new search event', JSON.parse(await tab.eval(searchEvents)).length === 1);
    }
  } finally { await closeTab(tab); }
}

async function noFileScenario(address, off = false) {
  const label = `${off ? 'off' : 'nofile'} ${address}`;
  const tab = await openTab(`${store}${address}`);
  try {
    const result = off ? await (async () => { await sleep(8000); return tab.eval('window.OrangeFiltersResult || null'); })() : await loaded(tab);
    if (off) verdict(label, 'with On=false the client does nothing', result === null || result === undefined, JSON.stringify(result));
    else verdict(label, 'no file for the page: the client skips it', result?.kind === 'skip' && result.reason === 'no-file', JSON.stringify(result));
    await sleep(1500);
    sharedChecks(label, tab, result);
    verdict(label, 'no filter sidebar was built', await tab.eval("!document.querySelector('#filterDiv')"));
    verdict(label, "the theme's own page is there: its product grid or category list has content", await tab.eval("document.querySelectorAll('.productGrid li.product').length > 0 || document.querySelectorAll('.navList li, .sidebarBlock').length > 0"));
    verdict(label, "the \"Loading filters\" cover is gone (the sidebar is back)", await tab.eval("!document.documentElement.classList.contains('of-loading')"));
    if (!off) verdict(label, 'no category file was requested', tab.log.feedRequests.join(',') === 'index.json', tab.log.feedRequests.join(', '));
  } finally { await closeTab(tab); }
}

try {
  for (const s of scenarios) {
    const [kind, ...rest] = s.split(':');
    const arg = rest.join(':');
    try {
      if (kind === 'category') await categoryScenario(arg);
      else if (kind === 'search') await searchScenario(arg);
      else if (kind === 'link') await linkScenario(arg);
      else if (kind === 'nofile') await noFileScenario(arg);
      else if (kind === 'off') await noFileScenario(arg, true);
      else verdict(s, 'known scenario', false);
    } catch (error) { verdict(s, 'the scenario ran', false, error.stack?.split('\n').slice(0, 3).join(' | ')); }
  }
} finally {
  try { const v = await (await fetch(`http://127.0.0.1:${debugPort}/json/version`)).json(); const ws = new WebSocket(v.webSocketDebuggerUrl); await new Promise((r) => { ws.onopen = r; }); ws.send(JSON.stringify({ id: 1, method: 'Browser.close' })); await sleep(500); } catch { /* killed below */ }
  chrome.kill();
  await sleep(300);
  try { fs.rmSync(profile, { recursive: true, force: true }); } catch { /* disposable */ }
}

const failed = results.filter((r) => !r.ok);
if (warnings.length) console.log(`
${warnings.length} warnings: cards the store's own search does not return (not the client's doing, see the notes above)`);
console.log(`\n${results.length - failed.length} of ${results.length} checks passed${failed.length ? `, ${failed.length} FAILED` : ''}`);
if (option('--json')) fs.writeFileSync(option('--json'), JSON.stringify({ store, build: index.build, client: clientName, date: new Date().toISOString(), results, warnings }, null, 1));
process.exit(failed.length ? 1 : 0);
