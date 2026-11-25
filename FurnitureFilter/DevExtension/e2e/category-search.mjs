// Browser check of the category keyword box (spec storefront-category-search, task 5.2): the built client (dist/orange-filters-<version>.js)
// on a local stand-in for orange5's /living-room/ with the REAL 829 products of that category. No live store, nothing leaves the machine.
//
//   npm run storefront -- 1.7.0        (builds dist/orange-filters-1.7.0.js)
//   PLAYWRIGHT_DIR=<dir with `npm i playwright` and `npx playwright install chromium`> node FurnitureFilter/DevExtension/e2e/category-search.mjs [version]
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath, pathToFileURL } from 'node:url';

const REPO = fileURLToPath(new URL('../..', import.meta.url)); // FurnitureFilter
const VERSION = process.argv[2] ?? '1.7.0';
const CLIENT = path.join(REPO, 'GraphqlAdapter', 'dist', `orange-filters-${VERSION}.js`);
if (!process.env.PLAYWRIGHT_DIR) { console.error('set PLAYWRIGHT_DIR to a folder with `npm i playwright` (see the top of this file)'); process.exit(2); }
if (!fs.existsSync(CLIENT)) { console.error(`${CLIENT} not found: npm run storefront -- ${VERSION}`); process.exit(2); }
const { chromium, devices } = createRequire(path.join(path.resolve(process.env.PLAYWRIGHT_DIR), 'x.js'))('playwright');
const src = (file) => import(pathToFileURL(path.join(REPO, 'Scripts', 'storefront', 'src', file)).href);
const { computeView } = await src('engine/facets.js');
const { sortProducts } = await src('engine/sort.js');
const { pageSlice } = await src('engine/paginate.js');
const { createKeywordFilter } = await src('search/category.js');
const { DEFAULT_SORT, PAGE_SIZE } = await src('config.js');

const products = JSON.parse(fs.readFileSync(path.join(REPO, 'GraphqlAdapter', 'test', 'fixtures', 'orange5-living-room.feed.json'), 'utf8'));
const results = [];
const check = (name, ok, detail = '') => { results.push({ name, ok: Boolean(ok), detail }); console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}${ok ? '' : `   -> ${detail}`}`); };
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

// ---- what the page must show, computed with the client's own engine
const keywordFilter = createKeywordFilter(products);
function expected({ keyword = '', selection = new Map(), sort = DEFAULT_SORT, page = 1 }) {
  const base = keyword ? keywordFilter(keyword) : products;
  const view = computeView(base, { selection, ranges: {}, hiddenFacets: new Set() });
  const sorted = sortProducts(view.products, sort);
  return { base, view, total: sorted.length, ids: pageSlice(sorted, page).map((p) => String(p.ID)) };
}

// ---- the stand-in store
const feedIndex = { format: 1, build: 'b1', signature: 's1', generatedAt: Date.now(), categories: [{ path: '/living-room', file: 'living-room.json', products: products.length }] };
const categoryFile = { format: 1, generatedAt: Date.now(), signature: 's1', category: { id: 1, name: 'Living Room' }, feed: { ProductsView: products } };
const allFile = { format: 1, generatedAt: Date.now(), signature: 's1', products };
const bySku = new Map(products.map((p) => [p.Sku, p]));
const byName = new Map(products.map((p) => [p.Name, p]));
const page = (title, config, body) => `<!doctype html><html><head><meta charset="utf-8"><title>${title}</title><script>window.OrangeFiltersConfig=${JSON.stringify(config)};</script></head><body>
<aside class="page-sidebar"><div class="sidebarBlock">theme facet 1</div><div class="sidebarBlock">theme facet 2</div></aside>
<main class="page-content"><div id="product-listing-container">${body}<ul class="productGrid"><li class="product"><article id="0">theme card</article></li></ul><nav class="pagination"></nav></div></main>
<script src="/content/OrangeFilters/js/orange-filters-${VERSION}.js"></script></body></html>`;
const server = http.createServer((req, res) => {
  const url = new URL(req.url, 'http://x');
  const send = (code, type, body) => { res.writeHead(code, { 'Content-Type': type, 'Cache-Control': 'no-store' }); res.end(body); };
  if (url.pathname === '/living-room/') {
    const config = { On: true, version: VERSION, ...(url.searchParams.has('nokeyword') ? { categorySearch: false } : {}) };
    return send(200, 'text/html', page('Living Room', config, ''));
  }
  if (url.pathname === '/search.php') {
    const q = url.searchParams.get('search_query') ?? '';
    if (url.searchParams.has('limit')) { // the cards the client asks for: li.product per quoted SKU or name
      const wanted = [...q.matchAll(/"([^"]+)"/g)].map((m) => bySku.get(m[1]) ?? byName.get(m[1])).filter(Boolean);
      return send(200, 'text/html', `<ul>${wanted.map((p) => `<li class="product"><article id="${p.ID}" class="card"><a href="/p/${p.ID}/">${p.Name}</a></article></li>`).join('')}</ul>`);
    }
    return send(200, 'text/html', page('Search', { On: true, version: VERSION }, '<div id="search-results-heading"></div>'));
  }
  if (url.pathname.startsWith('/content/OrangeFilters/js/')) return send(200, 'application/javascript', fs.readFileSync(CLIENT));
  if (url.pathname === '/content/OrangeFilters/feeds/index.json') return send(200, 'application/json', JSON.stringify(feedIndex));
  if (url.pathname === '/content/OrangeFilters/feeds/b1/living-room.json') return send(200, 'application/json', JSON.stringify(categoryFile));
  if (url.pathname === '/content/OrangeFilters/feeds/b1/all-products.json') return send(200, 'application/json', JSON.stringify(allFile));
  if (url.pathname.endsWith('.css')) return send(200, 'text/css', '');
  send(404, 'text/plain', 'not found');
});
await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
const STORE = `http://localhost:${server.address().port}`;

const browser = await chromium.launch();
const open = async (context, urlPath) => {
  const tab = await context.newPage();
  const errors = [];
  tab.on('pageerror', (e) => errors.push(e.message));
  tab.on('console', (m) => { if (m.type() === 'error' && !/Failed to load resource/.test(m.text())) errors.push(m.text()); });
  await tab.goto(`${STORE}${urlPath}`, { waitUntil: 'load' });
  await tab.waitForFunction(() => window.OrangeFiltersResult !== undefined, null, { timeout: 15000 });
  tab.errors = errors;
  return tab;
};
/** The IDs of the cards in the grid once they match `ids` (the grid is swapped when all cards of the page are there). */
const gridIs = (tab, ids) => tab.waitForFunction((wanted) => {
  const now = [...document.querySelectorAll('.productGrid li.product article')].map((a) => a.id);
  return now.length === wanted.length && wanted.every((id, i) => now[i] === id);
}, ids, { timeout: 8000 }).then(() => true, () => false);
const gridNow = (tab) => tab.$$eval('.productGrid li.product article', (list) => list.map((a) => a.id));
const params = (tab) => new URL(tab.url()).searchParams;
const typeKeyword = async (tab, text) => { await tab.fill('#of-keyword', text); await sleep(400); };
const colorCounts = (tab) => tab.$$eval('input[data-facet="Color"]', (inputs) => Object.fromEntries(inputs.map((i) => {
  const label = i.closest('label');
  const count = label.querySelector('.of-count')?.textContent ?? /\((\d+)\)\s*$/.exec(label.getAttribute('title') ?? '')?.[1];
  return [i.dataset.value, Number(count)];
})));

try {
  const desktop = await browser.newContext({ viewport: { width: 1400, height: 1000 } });

  // 1. the box above the facets
  let tab = await open(desktop, '/living-room/');
  check('box: present on a category, with the placeholder', (await tab.getAttribute('#of-keyword', 'placeholder')) === 'Search in this category…');
  check('box: above the facets (and outside the redrawn #filterDiv)', await tab.evaluate(() => {
    const box = document.getElementById('of-keyword');
    const facets = document.getElementById('filterDiv');
    return Boolean(box.compareDocumentPosition(facets) & Node.DOCUMENT_POSITION_FOLLOWING) && !facets.contains(box);
  }));
  check('box: all products show first (first page, default sort)', await gridIs(tab, expected({}).ids));

  // 2. typing narrows without a reload
  await tab.evaluate(() => { window.__noReload = true; });
  await typeKeyword(tab, 'sleeper taupe');
  let want = expected({ keyword: 'sleeper taupe' });
  check('typing `sleeper taupe`: the grid is the one product with both words', want.total === 1 && await gridIs(tab, want.ids), JSON.stringify(await gridNow(tab)));
  check('typing: no page load (window marker survives)', await tab.evaluate(() => window.__noReload === true));
  check('address: q holds the keyword', params(tab).get('q') === 'sleeper taupe', tab.url());
  check('chip: `"sleeper taupe" ×` is shown', (await tab.textContent('#activeFilters .of-chip-label')) === '"sleeper taupe"');

  // 3. facet counts follow the keyword
  await typeKeyword(tab, 'sleeper');
  want = expected({ keyword: 'sleeper' });
  check('typing `sleeper`: grid matches the engine', await gridIs(tab, want.ids));
  const sortedEntries = (o) => JSON.stringify(Object.entries(o).filter(([, n]) => n > 0).sort(([x], [y]) => x.localeCompare(y)));
  const expectedColors = Object.fromEntries((want.view.facets.find((f) => f.name === 'Color')?.values ?? []).map((v) => [v.name, v.count]));
  const shownColors = await colorCounts(tab);
  check('facet counts (Color) are those of the found products, not of the category', sortedEntries(shownColors) === sortedEntries(expectedColors) && Object.keys(expectedColors).length > 1, `${sortedEntries(shownColors)} vs ${sortedEntries(expectedColors)}`);
  check('facet counts: far below the category (which has 13 Taupe products alone)', Math.max(...Object.values(shownColors)) <= want.total && want.total < 30);

  // 4. sort kept, no Relevance
  await tab.selectOption('#sort1', 'priceasc');
  await typeKeyword(tab, 'sofa');
  want = expected({ keyword: 'sofa', sort: 'priceasc' });
  check('sort kept while typing: price ascending order', await gridIs(tab, want.ids), JSON.stringify(await gridNow(tab)));
  check('sort: the select still says price ascending and has no Relevance', (await tab.inputValue('#sort1')) === 'priceasc' && !(await tab.$$eval('#sort1 option', (o) => o.map((x) => x.value))).includes('relevance'));
  check('address: sort and keyword together', params(tab).get('arg') === 'priceasc' && params(tab).get('q') === 'sofa');

  // 5. page one after a change of word
  await tab.click('.pagination [data-pageindex="3"]');
  await gridIs(tab, expected({ keyword: 'sofa', sort: 'priceasc', page: 3 }).ids);
  check('pagination: page 3 reached', params(tab).get('pageCount') === '3');
  await typeKeyword(tab, 'chair');
  want = expected({ keyword: 'chair', sort: 'priceasc', page: 1 });
  check('changing the word returns to page one', await gridIs(tab, want.ids) && !params(tab).has('pageCount'), tab.url());

  // 6. chip removes the keyword
  await tab.click('#activeFilters [data-action="chip-keyword"]');
  check('chip: the box is empty, all products are back, q is gone', (await tab.inputValue('#of-keyword')) === '' && await gridIs(tab, expected({ sort: 'priceasc' }).ids) && !params(tab).has('q'));

  // 7. Clear all resets keyword and facet
  await tab.click('label.of-swatch[title^="Taupe ("]');
  await typeKeyword(tab, 'sofa');
  check('keyword and a facet together', await gridIs(tab, expected({ keyword: 'sofa', selection: new Map([['Color', new Set(['Taupe'])]]), sort: 'priceasc' }).ids));
  await tab.click('#activeFilters .of-clear-all');
  check('Clear all: the keyword, the facet and the address are reset', (await tab.inputValue('#of-keyword')) === '' && !(await tab.isChecked('input[data-facet="Color"][data-value="Taupe"]')) && !params(tab).has('q') && !params(tab).has('Color'));

  // 8. nothing matches
  await typeKeyword(tab, 'hammock');
  await tab.waitForSelector('.of-keyword-empty');
  check('no match: the message and the link', (await tab.textContent('.of-keyword-empty')).includes('No products in this category match "hammock"') && await tab.isVisible('.of-keyword-empty a'));
  check('no match: no product cards, no pagination', (await tab.$$('.productGrid li.product')).length === 0 && (await tab.innerHTML('.pagination')) === '');
  await typeKeyword(tab, 'sleeper hammock');
  await tab.waitForSelector('.of-keyword-empty');
  check('no match: `sleeper hammock` does not fall back to sleepers', (await tab.$$('.productGrid li.product')).length === 0);
  await tab.click('.of-keyword-empty a');
  check('no match: "Clear search" brings the category back', (await tab.inputValue('#of-keyword')) === '' && await gridIs(tab, expected({ sort: 'priceasc' }).ids));

  // 9. stop words
  await typeKeyword(tab, 'recliner for gray');
  check('stop word: `recliner for gray` shows what `recliner gray` shows', await gridIs(tab, expected({ keyword: 'recliner gray', sort: 'priceasc' }).ids));
  check('page has no client errors so far', tab.errors.length === 0, tab.errors.join(' | '));
  await tab.close();

  // 10. a shared address opens narrowed
  tab = await open(desktop, '/living-room/?q=sleeper&Color=Taupe');
  want = expected({ keyword: 'sleeper', selection: new Map([['Color', new Set(['Taupe'])]]) });
  check('address `?q=sleeper&Color=Taupe`: box filled, Taupe ticked, grid narrowed', (await tab.inputValue('#of-keyword')) === 'sleeper' && await tab.isChecked('input[data-facet="Color"][data-value="Taupe"]') && want.total === 1 && await gridIs(tab, want.ids));
  check('address: the chip is there and the keyword is not taken for a facet', (await tab.textContent('#activeFilters .of-chip-label')).includes('sleeper') && !(await tab.$$eval('#filterDiv .of-facet h1', (h) => h.map((x) => x.textContent))).some((t) => /^q$/i.test(t.trim())));
  await tab.close();

  // 11. a link with a cyrillic word and spaces survives a reload
  tab = await open(desktop, '/living-room/?q=%D0%B4%D0%B8%D0%B2%D0%B0%D0%BD+%D0%BA%D1%80%D0%B0%D1%81%D0%BD%D1%8B%D0%B9');
  check('address with a non-ASCII keyword is read back into the box', (await tab.inputValue('#of-keyword')) === 'диван красный');
  await tab.close();

  // 12. switched off by the config, and the search page
  tab = await open(desktop, '/living-room/?nokeyword=1');
  check('config categorySearch:false: no box, facets work as before', (await tab.$$('#of-keyword')).length === 0 && (await tab.$$('input[data-facet]')).length > 0 && await gridIs(tab, expected({}).ids));
  await tab.close();
  tab = await open(desktop, '/search.php?search_query=sofa');
  check('search page: no keyword box, the heading is there', (await tab.$$('#of-keyword')).length === 0 && (await tab.textContent('#search-results-heading')).includes("results for 'sofa'"), await tab.textContent('#search-results-heading'));
  await tab.close();

  // 13. a phone: the box is in the drawer
  const phone = await browser.newContext({ ...devices['iPhone 13'] });
  tab = await open(phone, '/living-room/');
  check('phone: the keyword box is inside the filter drawer', await tab.evaluate(() => Boolean(document.querySelector('.sidebar1 .content1 #of-keyword'))));
  await tab.click('[data-action="drawer-toggle"]');
  await tab.waitForSelector('.sidebar1.visible #of-keyword', { state: 'visible' });
  await tab.fill('#of-keyword', 'sleeper taupe');
  await sleep(400);
  check('phone: typing narrows the grid, the chip is in the drawer', await gridIs(tab, expected({ keyword: 'sleeper taupe' }).ids) && (await tab.textContent('.sidebar1 #activeFilters .of-chip-label')) === '"sleeper taupe"');
  await tab.close();
  await phone.close();
  await desktop.close();
} catch (error) {
  check('script ran to the end', false, error.stack);
} finally {
  await browser.close();
  server.close();
}
const failed = results.filter((r) => !r.ok);
console.log(`\n${results.length - failed.length}/${results.length} passed`);
process.exit(failed.length ? 1 : 0);
