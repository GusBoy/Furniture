// Check of the product count line, "Load more" and out-of-stock ordering on the LIVE orange5 (task 4.2 of
// storefront-listing-extras): the real theme, read only. Playwright request interception puts in place:
//   - orange-filters-1.2.1.js is the built client dist/orange-filters-<version>.js,
//   - the page's own HTML gets a config with loadMore / outOfStock as each scenario needs,
//   - for the out-of-stock scenario only, the category file (bedroom/bedroom-sets/king) is the live one with four
//     products' Inventory_tracking/Inventory_level changed (made with make-oos-file below) instead of the store's.
// Everything else (theme, feeds, cards) is the store's own. Nothing is uploaded or changed on the store.
//
//   PLAYWRIGHT_DIR=<dir with `npm i playwright`> node FurnitureFilter/DevExtension/e2e/listing-extras-live.mjs [version] [--shots <folder>] [--oos-file <path>]
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

const REPO = fileURLToPath(new URL('../..', import.meta.url));
const VERSION = process.argv[2]?.startsWith('--') ? '1.11.0' : (process.argv[2] ?? '1.11.0');
const shotsAt = process.argv.indexOf('--shots');
const SHOTS = shotsAt > 0 ? process.argv[shotsAt + 1] : null;
const oosFileAt = process.argv.indexOf('--oos-file');
const OOS_FILE = oosFileAt > 0 ? process.argv[oosFileAt + 1] : null; // king.json with a few products marked out of stock
const STORE = 'https://orange5.mybigcommerce.com';
const KING_PATH = '/bedroom/bedroom-sets/king/';
const LIVING_PATH = '/living-room/';
const CLIENT = fs.readFileSync(path.join(REPO, 'GraphqlAdapter', 'dist', `orange-filters-${VERSION}.js`));
const { chromium, devices } = createRequire(path.join(path.resolve(process.env.PLAYWRIGHT_DIR), 'x.js'))('playwright');
const UA = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36';
const results = [];
const check = (name, ok, detail = '') => { results.push({ name, ok: Boolean(ok), detail }); console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}${ok ? '' : `   -> ${detail}`}`); };
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
if (SHOTS) fs.mkdirSync(SHOTS, { recursive: true });

let settings = {}; // per-scenario additions to the live config: loadMore, outOfStock, outOfStockLabel
let useOosFile = false;
const config = (base) => ({ ...base, ...settings });

const browser = await chromium.launch({ channel: process.env.PLAYWRIGHT_CHANNEL ?? 'chrome' });
async function context(options = {}) {
  const ctx = await browser.newContext({ userAgent: UA, ...options });
  await ctx.route('**/*', async (route) => {
    const url = new URL(route.request().url());
    if (url.origin !== STORE) return route.continue();
    if (url.pathname === '/content/OrangeFilters/js/orange-filters-1.2.1.js') return route.fulfill({ status: 200, contentType: 'application/javascript', body: CLIENT });
    if (useOosFile && OOS_FILE && /\/bedroom__bedroom-sets__king\.json$/.test(url.pathname)) {
      return route.fulfill({ status: 200, contentType: 'application/json', body: fs.readFileSync(OOS_FILE), headers: { 'cache-control': 'no-store' } });
    }
    if (route.request().resourceType() === 'document' && /^\/($|bedroom\/bedroom-sets\/king|living-room)\/?/.test(url.pathname)) {
      const response = await route.fetch();
      let html = await response.text();
      html = html.replace(/window\.OrangeFiltersConfig\s*=\s*(\{.*?\});/s, (_m, json) => `window.OrangeFiltersConfig=${JSON.stringify(config(JSON.parse(json)))};`);
      return route.fulfill({ response, body: html });
    }
    return route.continue();
  });
  return ctx;
}
async function open(ctx, urlPath) {
  const tab = await ctx.newPage();
  tab.on('pageerror', (e) => console.log('PAGE ERROR', e.message));
  await tab.goto(`${STORE}${urlPath}`, { waitUntil: 'domcontentloaded' });
  await tab.waitForFunction(() => window.OrangeFiltersResult !== undefined, null, { timeout: 20000 }).catch(() => {});
  await tab.waitForSelector('#of-count', { timeout: 10000 }).catch(() => {});
  await sleep(300);
  return tab;
}
// moves the mouse off whatever was last clicked (otherwise the card's hover caption, with its own
// Quick View/Compare/Add to Cart row, is still open and sits oddly in the screenshot) and lets a requested
// element settle into view before the frame is captured, so each shot actually shows what it is named for
const shot = async (tab, name, scrollTo = null) => {
  if (!SHOTS) return;
  await tab.mouse.move(0, 0).catch(() => {});
  if (scrollTo) {
    // card images are still arriving over the real network right after a batch is appended; let that settle
    // first, since the DOM keeps reflowing (no reserved height) for as long as they are still coming in
    await tab.waitForLoadState('networkidle', { timeout: 8000 }).catch(() => {});
    // scroll in a loop until the target holds still between two checks: window.scrollTo(..., 'instant') is
    // used instead of scrollIntoView because the theme sets `scroll-behavior: smooth`, which would otherwise
    // leave the rect read on the next line reflecting a scroll that is still animating
    let lastTop = null;
    for (let i = 0; i < 20; i++) {
      // 120px of headroom: a flush top=0 leaves the heading/count line sitting right on the frame edge, and
      // right after a big reflow the compositor's painted frame has lagged a JS-reported scroll position before
      const top = await tab.evaluate((sel) => {
        const el = document.querySelector(sel);
        if (!el) return null;
        window.scrollTo({ top: el.getBoundingClientRect().top + window.scrollY - 120, left: 0, behavior: 'instant' });
        return el.getBoundingClientRect().top;
      }, scrollTo).catch(() => null);
      if (top !== null && lastTop !== null && Math.abs(top - lastTop) < 1) break;
      lastTop = top;
      await sleep(350);
    }
  }
  await sleep(1200);
  await tab.screenshot({ path: path.join(SHOTS, name), fullPage: false }).catch(() => {});
};
const countText = (tab) => tab.evaluate(() => document.querySelector('#of-count')?.textContent ?? null);
const cardCount = (tab) => tab.evaluate(() => document.querySelectorAll('.productGrid li.product').length);
const cardIds = (tab) => tab.evaluate(() => Array.from(document.querySelectorAll('.productGrid li.product'), (li) => (li.innerHTML.match(/id="(\d+)"/) || [])[1]));
const hasMoreButton = (tab) => tab.evaluate(() => Boolean(document.querySelector('[data-action="more-products"]')));
const oosLabels = (tab) => tab.evaluate(() => Array.from(document.querySelectorAll('.productGrid li.product'), (li) => Boolean(li.querySelector('.of-oos'))));

try {
  // ---- no switches: the count line is correct, nothing else changes (order is covered by browser-check-feeds.mjs, 79/79)
  settings = {};
  const plain = await context({ viewport: { width: 1400, height: 1000 } });
  let tab = await open(plain, KING_PATH);
  check('king: count line matches the catalog (155 products)', (await countText(tab)) === '155 products', await countText(tab));
  check('king: no "Load more" button without the switch', !(await hasMoreButton(tab)));
  tab = await open(plain, LIVING_PATH);
  check('living-room: count line matches the catalog (829 products)', (await countText(tab)) === '829 products', await countText(tab));

  const plainPhone = await context({ ...devices['Pixel 7'], userAgent: devices['Pixel 7'].userAgent });
  tab = await open(plainPhone, KING_PATH);
  check('phone: king count line is the same as desktop', (await countText(tab)) === '155 products', await countText(tab));
  await shot(tab, 'live-plain-phone.png', '#of-count');

  // ---- Load More (king, 155 products -> 13 pages of 12), real data, no out-of-stock
  settings = { loadMore: true };
  const lm = await context({ viewport: { width: 1400, height: 1000 } });
  tab = await open(lm, KING_PATH);
  check('load more: first screen shows 12 and "Showing 12 of 155"', (await cardCount(tab)) === 12 && (await countText(tab)) === 'Showing 12 of 155', `${await cardCount(tab)} / ${await countText(tab)}`);
  check('load more: the button is there', await hasMoreButton(tab));

  const before12 = await cardIds(tab);
  await tab.click('[data-action="more-products"]');
  await tab.waitForFunction(() => document.querySelectorAll('.productGrid li.product').length === 24, null, { timeout: 10000 }).catch(() => {});
  const after24 = await cardIds(tab);
  check('load more: one click adds 12 more without touching the first 12', after24.length === 24 && JSON.stringify(after24.slice(0, 12)) === JSON.stringify(before12), `${after24.length} cards`);
  check('load more: count line says "Showing 24 of 155"', (await countText(tab)) === 'Showing 24 of 155', await countText(tab));

  await tab.click('[data-action="more-products"]');
  await tab.waitForFunction(() => document.querySelectorAll('.productGrid li.product').length === 36, null, { timeout: 10000 }).catch(() => {});
  check('load more: two clicks show 36, "Showing 36 of 155", button still there', (await cardCount(tab)) === 36 && (await countText(tab)) === 'Showing 36 of 155' && (await hasMoreButton(tab)), `${await cardCount(tab)} / ${await countText(tab)}`);
  await shot(tab, 'live-loadmore-36-count-desktop.png', '#of-count');
  await shot(tab, 'live-loadmore-36-button-desktop.png', '[data-action="more-products"]');

  // quick view on a card from the appended (25-36) batch
  const appendedCards = await tab.$$('.productGrid li.product');
  await appendedCards[30].$('.quickview').then((el) => el?.click());
  await tab.waitForTimeout(1500);
  check('load more: quick view opens on an appended card', await tab.evaluate(() => { const m = document.querySelector('.modal-body.quickView'); return Boolean(m && getComputedStyle(m.closest('.modal')).display !== 'none'); }));
  await shot(tab, 'live-loadmore-quickview-desktop.png');
  // closed directly: several close buttons sit inside the modal (ambiguous for a plain click selector), and removing
  // just the "open" class left its backdrop blocking clicks, so the modal and its backdrop are removed outright
  await tab.evaluate(() => { document.querySelectorAll('#modal, .modal-background').forEach((el) => el.remove()); document.body.classList.remove('modal-open'); });

  // back-navigation from a product in the appended batch returns to the same shown length, scrolled to it
  const targetId = after24[29] ?? (await cardIds(tab))[29];
  const hasLink = await tab.evaluate((id) => {
    const li = Array.from(document.querySelectorAll('.productGrid li.product')).find((el) => el.innerHTML.includes(`id="${id}"`));
    return Boolean(li?.querySelector('a[href]:not(.quickview)'));
  }, targetId);
  check('back: found a product link to click in the appended batch', hasLink, `target id ${targetId}`);
  if (hasLink) {
    const kingUrl = tab.url();
    // the DOM's own click(), not Playwright's mouse click: a hover-only compare checkbox sits over the same spot in headless
    // rendering, and this still dispatches a real click event (our own listener fires) and the link's default navigation
    await Promise.all([
      tab.waitForURL((u) => u.toString() !== kingUrl, { timeout: 15000, waitUntil: 'domcontentloaded' }),
      tab.evaluate((id) => {
        const li = Array.from(document.querySelectorAll('.productGrid li.product')).find((el) => el.innerHTML.includes(`id="${id}"`));
        li.querySelector('a[href]:not(.quickview)').click();
      }, targetId),
    ]);
    await Promise.all([tab.waitForURL(kingUrl, { timeout: 25000, waitUntil: 'domcontentloaded' }), tab.goBack()]);
  }
  await tab.waitForFunction(() => window.OrangeFiltersResult !== undefined, null, { timeout: 20000 }).catch(() => {});
  await tab.waitForFunction(() => document.querySelectorAll('.productGrid li.product').length >= 36, null, { timeout: 15000 }).catch(() => {});
  const afterBack = await cardIds(tab);
  // the card's own scroll runs as soon as the cards are in the DOM, before the live page's images finish laying out
  // (lazy-loaded, no reserved height), so the viewport is given a little time to settle before this is checked
  const onScreen = await tab.waitForFunction((id) => {
    const li = Array.from(document.querySelectorAll('.productGrid li.product')).find((el) => el.innerHTML.includes(`id="${id}"`));
    if (!li) return false;
    const r = li.getBoundingClientRect();
    return r.top < innerHeight && r.bottom > 0;
  }, targetId, { timeout: 4000 }).then(() => true, () => false);
  check('back: the list is still 36 long and the left product is back on screen', afterBack.length === 36 && onScreen, `${afterBack.length} cards, onScreen=${onScreen}`);
  await shot(tab, 'live-loadmore-back-desktop.png');

  // ---- Load More on phone
  const lmPhone = await context({ ...devices['Pixel 7'], userAgent: devices['Pixel 7'].userAgent });
  tab = await open(lmPhone, KING_PATH);
  check('phone: load more button is there, 12 shown', (await hasMoreButton(tab)) && (await cardCount(tab)) === 12);
  await tab.tap('[data-action="more-products"]');
  await tab.waitForFunction(() => document.querySelectorAll('.productGrid li.product').length >= 24, null, { timeout: 15000 }).catch(() => {});
  check('phone: one tap shows 24, "Showing 24 of 155"', (await cardCount(tab)) === 24 && (await countText(tab)) === 'Showing 24 of 155', `${await cardCount(tab)} / ${await countText(tab)}`);
  await shot(tab, 'live-loadmore-phone.png', '[data-action="more-products"]');

  // ---- out-of-stock: a local copy of king's file with four products marked tracked + 0 (read only: substitution, nothing uploaded)
  if (OOS_FILE && fs.existsSync(OOS_FILE)) {
    const markedIds = JSON.parse(fs.readFileSync(OOS_FILE, 'utf8')).feed.ProductsView.filter((p) => p.Inventory_tracking === 'product').map((p) => String(p.ID));
    useOosFile = true;

    settings = { loadMore: true, outOfStock: 'end', outOfStockLabel: 'Out of stock' };
    const end = await context({ viewport: { width: 1400, height: 1000 } });
    tab = await open(end, KING_PATH);
    // walk every page with Load More until everything is shown, then check where the marked products ended up
    // (each click is ignored by the client while the previous one is still fetching, so wait for the count to grow first)
    for (let i = 0; i < 15; i++) {
      if (!(await hasMoreButton(tab))) break;
      const before = await cardCount(tab);
      await tab.click('[data-action="more-products"]');
      await tab.waitForFunction((n) => document.querySelectorAll('.productGrid li.product').length > n, before, { timeout: 10000 }).catch(() => {});
    }
    const allIds = await cardIds(tab);
    const positions = markedIds.map((id) => allIds.indexOf(id));
    check('out of stock, end: all four marked products are in the list, after the in-stock ones', positions.every((p) => p >= 0) && positions.every((p) => p >= allIds.length - markedIds.length), `positions ${positions}, total ${allIds.length}`);
    check('out of stock, end: count line counts them too (155 products)', (await countText(tab)) === '155 products', await countText(tab));
    const labels = await oosLabels(tab);
    const markedFlags = allIds.map((id, i) => (markedIds.includes(id) ? labels[i] : null)).filter((v) => v !== null);
    const otherFlags = allIds.map((id, i) => (markedIds.includes(id) ? null : labels[i])).filter((v) => v !== null);
    check('out of stock, end: only the marked cards carry the "Out of stock" label', markedFlags.every(Boolean) && !otherFlags.some(Boolean), `marked ${markedFlags}, others any=${otherFlags.some(Boolean)}`);
    await shot(tab, 'live-oos-end-desktop.png', '.of-oos');

    settings = { outOfStock: 'hide' };
    const hide = await context({ viewport: { width: 1400, height: 1000 } });
    tab = await open(hide, KING_PATH);
    check('out of stock, hide: count line drops the four (151 products)', (await countText(tab)) === '151 products', await countText(tab));
    const hiddenPage1 = await cardIds(tab);
    check('out of stock, hide: none of the four marked ids are on the page', !markedIds.some((id) => hiddenPage1.includes(id)));
    await shot(tab, 'live-oos-hide-desktop.png', '#of-count');

    useOosFile = false;
  } else {
    console.log('SKIP  out-of-stock scenarios: no --oos-file given');
  }
} finally {
  await browser.close();
}
const failed = results.filter((r) => !r.ok);
console.log(`\n${results.length - failed.length}/${results.length} checks passed`);
fs.writeFileSync(path.join(process.env.LISTING_RESULT_DIR ?? '.', 'listing-extras-live-results.json'), JSON.stringify(results, null, 2));
process.exit(failed.length ? 1 : 0);
