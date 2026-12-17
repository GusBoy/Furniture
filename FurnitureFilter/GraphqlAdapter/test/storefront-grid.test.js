import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  searchUrl, matchCards, orderCards, collectCards, loadCards, SEARCH_LIMIT,
  withOosLabel, cardIdOf, findCard, rememberLastProduct, restoreLastProduct, LAST_PRODUCT_KEY,
} from '../../Scripts/storefront/src/view/grid.js';

const card = (id) => `<li class="product gb-animate-me"><article><a id="${id}">P${id}</a></article></li>`;
const cardWithFigure = (id) => `<li class="product"><div class="card-figure"><a id="${id}"></a></div></li>`;
const products = (...ids) => ids.map((ID) => ({ ID, Name: `P${ID}`, Sku: `S/${ID}` }));
const fakeGrid = () => ({ innerHTML: '', replaceChildren() { this.innerHTML = ''; }, insertAdjacentHTML(_pos, html) { this.innerHTML += html; } });
const env = (grid, fetchPage) => ({ grid, origin: 'https://shop.test', fetchPage, cache: new Map() });

test('search url asks for 24 cards and quotes SKUs, names when there is no SKU', () => {
  const url = searchUrl('https://shop.test', [{ ID: 1, Sku: 'B1/2' }, { ID: 2, Name: 'Big Sofa' }], 1, 'featured');
  assert.equal(SEARCH_LIMIT, 24);
  assert.match(url, /^https:\/\/shop\.test\/search\.php\?page=1&limit=24&search_query=%22B1%2F2%22%2C%22Big%20Sofa%22%2C&/);
  assert.match(url, /sort=featured$/);
});

test('matchCards finds cards by id="<ID>", drops extras, cleans the animation class', () => {
  const table = matchCards([card(5), card(99), card(7)], [7, 5]);
  assert.deepEqual([...table.keys()].sort(), ['5', '7']);
  assert.ok(!table.get('5').includes('gb-animate-me'));
  assert.ok(!table.has('99'));
});

test('id match is exact: id="1" does not take the card of 12', () => {
  assert.equal(matchCards([card(12)], [1]).size, 0);
});

test('cards go strictly in the order of the page list, not of the search answer', async () => {
  const list = products(3, 1, 2);
  const grid = fakeGrid();
  await loadCards(list, { sort: 'x' }, env(grid, async () => [card(2), card(50), card(1), card(3), card(51)]));
  assert.equal(grid.innerHTML, orderCards(list, matchCards([card(3), card(1), card(2)], [1, 2, 3])).join(''));
  assert.deepEqual([...grid.innerHTML.matchAll(/id="(\d+)"/g)].map((m) => m[1]), ['3', '1', '2']);
});

test('all cards in the first answer: one request only', async () => {
  const urls = [];
  const table = await collectCards(products(1, 2), { origin: 'o', sort: 's', fetchPage: async (u) => { urls.push(u); return [card(1), card(2), card(9)]; } });
  assert.equal(urls.length, 1);
  assert.equal(table.size, 2);
});

test('part on the second page: exactly one extra request', async () => {
  const urls = [];
  const pages = [[card(1), card(9)], [card(2)]];
  const table = await collectCards(products(1, 2), { origin: 'o', sort: 's', fetchPage: async (u) => { urls.push(u); return pages[urls.length - 1] ?? []; } });
  assert.equal(urls.length, 2);
  assert.match(urls[1], /page=2&/);
  assert.equal(table.size, 2);
});

test('a card the store never returns: others are shown, search stops when results end', async () => {
  const grid = fakeGrid();
  let calls = 0;
  await loadCards(products(1, 2, 3), { sort: 's' }, env(grid, async () => (++calls === 1 ? [card(1), card(3)] : [])));
  assert.deepEqual([...grid.innerHTML.matchAll(/id="(\d+)"/g)].map((m) => m[1]), ['1', '3']);
  assert.equal(calls, 4, 'two batch pages, then product 2 alone by SKU and by name');
});

test('never asks more than 10 pages', async () => {
  const urls = [];
  await collectCards(products(1), { origin: 'o', sort: 's', fetchPage: async (u) => { urls.push(u); return [card(9)]; } });
  assert.equal(urls.filter((u) => /%2C&/.test(u) && /page=\d+/.test(u)).length, 12, '10 batch pages, then the lost product alone: by SKU and by name');
  assert.equal(urls.filter((u) => /page=1&/.test(u)).length, 3, 'page 1 of the batch and the two single asks');
});

test('no products: grid is cleared at once, no requests', async () => {
  const grid = fakeGrid();
  grid.innerHTML = 'old';
  let calls = 0;
  await loadCards([], { sort: 's' }, env(grid, async () => { calls++; return []; }));
  assert.equal(grid.innerHTML, '');
  assert.equal(calls, 0);
});

test('two quick calls: only the second result lands, old cards stay until then', async () => {
  const grid = fakeGrid();
  grid.innerHTML = 'old';
  let releaseFirst;
  const first = loadCards(products(1), { sort: 's' }, env(grid, () => new Promise((r) => { releaseFirst = () => r([card(1)]); })));
  await loadCards(products(2), { sort: 's' }, env(grid, async () => [card(2)]));
  assert.match(grid.innerHTML, /id="2"/);
  releaseFirst();
  await first;
  assert.match(grid.innerHTML, /id="2"/);
  assert.ok(!grid.innerHTML.includes('id="1"'));
});

test('cache: showing the same products again makes no requests, a partly known set asks only for the rest', async () => {
  const cache = new Map();
  const urls = [];
  const fetchPage = async (u) => { urls.push(u); return [card(1), card(2), card(3)]; };
  const grid = fakeGrid();
  await loadCards(products(1, 2), { sort: 's' }, { ...env(grid, fetchPage), cache });
  assert.equal(urls.length, 1);
  await loadCards(products(2, 1), { sort: 's' }, { ...env(grid, fetchPage), cache });
  assert.equal(urls.length, 1);
  assert.deepEqual([...grid.innerHTML.matchAll(/id="(\d+)"/g)].map((m) => m[1]), ['2', '1']);
  await loadCards(products(1, 3), { sort: 's' }, { ...env(grid, fetchPage), cache });
  assert.equal(urls.length, 2);
  assert.ok(!urls[1].includes('S%2F1'));
  assert.ok(urls[1].includes('S%2F3'));
});

test('a product the batch loses is found by a query of its own, by SKU first', async () => {
  const urls = [];
  const fetchPage = async (u) => {
    urls.push(u);
    // the batch answer holds look-alikes only; asked alone by SKU the store finds product 2
    if (u.includes('search_query=%22S%2F2%22%2C&')) return [card(2)];
    return u.includes('%2C%22') ? [card(1), card(9)] : [card(1)];
  };
  const table = await collectCards(products(1, 2), { origin: 'o', sort: 's', fetchPage });
  assert.deepEqual([...table.keys()].sort(), ['1', '2']);
  assert.ok(urls.some((u) => u.includes('search_query=%22S%2F2%22%2C&')), 'asked for product 2 alone');
  assert.ok(!urls.some((u) => u.includes('search_query=%22P2%22')), 'no name query once the SKU query found it');
});

test('lost by SKU, found by name; found nowhere, left out; products with all cards cost no extra request', async () => {
  const byName = async (u) => (u.includes('search_query=%22P2%22%2C&') ? [card(2)] : [card(1)]);
  const table = await collectCards(products(1, 2), { origin: 'o', sort: 's', fetchPage: byName });
  assert.deepEqual([...table.keys()].sort(), ['1', '2']);

  const nowhere = await collectCards(products(1, 2), { origin: 'o', sort: 's', fetchPage: async () => [card(1)] });
  assert.deepEqual([...nowhere.keys()], ['1']);

  let calls = 0;
  await collectCards(products(1, 2), { origin: 'o', sort: 's', fetchPage: async () => { calls++; return [card(1), card(2)]; } });
  assert.equal(calls, 1);
});

test('a lost product is not asked for after the page was left', async () => {
  let current = true;
  const table = await collectCards(products(1, 2), { origin: 'o', sort: 's', isCurrent: () => current, fetchPage: async () => { current = false; return [card(1)]; } });
  assert.equal(table, null);
});

// ---- out-of-stock label (spec storefront-product-grid)

test('withOosLabel: first inside .card-figure, escaped, else at the very start of the card', () => {
  const withFigure = '<li class="product"><div class="card-figure"><img></div></li>';
  const out = withOosLabel(withFigure, 'Out of stock');
  assert.match(out, /<div class="card-figure"><span class="of-oos">Out of stock<\/span><img><\/div>/);
  const noFigure = '<li class="product"><article></article></li>';
  assert.match(withOosLabel(noFigure, 'Out of stock'), /^<li class="product"><span class="of-oos">Out of stock<\/span>/);
  assert.match(withOosLabel(withFigure, '<b>x</b>'), /&lt;b&gt;x&lt;\/b&gt;/);
  assert.equal(withOosLabel(withFigure, '<b>x</b>').includes('<b>x</b>'), false);
});

test('loadCards: the out-of-stock label lands only on the right cards, in order', async () => {
  const list = [
    { ID: 1, Name: 'P1', Inventory_tracking: 'product', Inventory_level: 0 },
    { ID: 2, Name: 'P2', Inventory_tracking: 'none', Inventory_level: 0 },
  ];
  const grid = fakeGrid();
  await loadCards(list, { sort: 's', outOfStockLabel: 'Out of stock' }, env(grid, async () => [cardWithFigure(1), cardWithFigure(2)]));
  const cards = grid.innerHTML.split('</li>').filter(Boolean);
  assert.match(cards[0], /of-oos/);
  assert.equal(cards[1].includes('of-oos'), false);
});

test('loadCards: no outOfStockLabel means no label at all, even for an out-of-stock product', async () => {
  const list = [{ ID: 1, Name: 'P1', Inventory_tracking: 'product', Inventory_level: 0 }];
  const grid = fakeGrid();
  await loadCards(list, { sort: 's' }, env(grid, async () => [card(1)]));
  assert.equal(grid.innerHTML.includes('of-oos'), false);
});

// ---- "Load more" append (spec storefront-product-grid)

test('loadCards append: new cards go after the ones already there, which are left untouched, and are not re-fetched', async () => {
  const cache = new Map();
  const grid = fakeGrid();
  await loadCards(products(1, 2), { sort: 's' }, { ...env(grid, async () => [card(1), card(2)]), cache });
  const firstHtml = grid.innerHTML;
  let calls = 0;
  await loadCards(products(3), { sort: 's', append: true }, { ...env(grid, async () => { calls++; return [card(3)]; }), cache });
  assert.equal(grid.innerHTML, firstHtml + orderCards(products(3), matchCards([card(3)], [3])).join(''));
  assert.equal(calls, 1, 'only the new product was asked for');
  // showing the newly-added product again (e.g. a second Load More) costs no request, same as the usual cache
  calls = 0;
  await loadCards(products(3), { sort: 's', append: true }, { ...env(grid, async () => { calls++; return [card(3)]; }), cache });
  assert.equal(calls, 0);
});

test('loadCards append: an empty addition leaves the grid as it is', async () => {
  const grid = fakeGrid();
  grid.innerHTML = '<li class="product">OLD</li>';
  await loadCards([], { sort: 's', append: true }, env(grid, async () => []));
  assert.equal(grid.innerHTML, '<li class="product">OLD</li>');
});

// ---- return to the same place (spec storefront-product-grid)

test('cardIdOf / findCard: the id of a card, and finding it again among a grid\'s current children', () => {
  const li = { innerHTML: '<a id="42">P42</a>' };
  assert.equal(cardIdOf(li), '42');
  const grid = { querySelectorAll: () => [{ innerHTML: '<a id="1">' }, { innerHTML: '<a id="42">' }] };
  assert.equal(findCard(grid, '42').innerHTML, '<a id="42">');
  assert.equal(findCard(grid, '99'), null);
});

test('rememberLastProduct / restoreLastProduct: scrolls to the remembered product and forgets it; a throwing storage leaves the page working', () => {
  const fakeStorage = () => { const m = new Map(); return { getItem: (k) => m.get(k) ?? null, setItem: (k, v) => m.set(k, v), removeItem: (k) => m.delete(k) }; };
  const store = fakeStorage();
  rememberLastProduct('7', store);
  assert.equal(store.getItem(LAST_PRODUCT_KEY), '7');
  let scrolled = false;
  restoreLastProduct((id) => (id === '7' ? { scrollIntoView: () => { scrolled = true; } } : null), store);
  assert.equal(scrolled, true);
  assert.equal(store.getItem(LAST_PRODUCT_KEY), null, 'forgotten after use');

  const absent = fakeStorage();
  assert.doesNotThrow(() => restoreLastProduct(() => { throw new Error('must not be called'); }, absent));

  const throwing = { getItem() { throw new Error('nope'); }, setItem() { throw new Error('nope'); }, removeItem() { throw new Error('nope'); } };
  assert.doesNotThrow(() => rememberLastProduct('1', throwing));
  assert.doesNotThrow(() => restoreLastProduct(() => { throw new Error('must not be called'); }, throwing));
});
