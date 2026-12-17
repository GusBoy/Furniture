// The merchant's extras in the suggestions panel (design arch-epic-freshclick-parity, wave 2): links matching the phrase at the top,
// popular and recent searches when the field is empty, and the recent searches kept in the browser.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { idleHtml, linksFor, linksHtml } from '../../Scripts/storefront/src/view/suggestextras.js';
import { RECENT_KEY, RECENT_MAX, recentSearches, rememberSearch } from '../../Scripts/storefront/src/search/recent.js';

const links = [
  { terms: ['gift card', 'gift cards'], title: 'Gift Cards', url: '/gift-cards/' },
  { terms: ['delivery'], title: 'Delivery & <Returns>', url: '/shipping/' },
];
const memory = () => { const m = new Map(); return { getItem: (k) => (m.has(k) ? m.get(k) : null), setItem: (k, v) => m.set(k, String(v)), m }; };

test('linksFor: a link whose term starts with the phrase (case and spaces ignored), each link once, three at most', () => {
  assert.deepEqual(linksFor('Gift', links).map((l) => l.title), ['Gift Cards']);
  assert.deepEqual(linksFor('  gift   CARD ', links).map((l) => l.title), ['Gift Cards']);
  assert.deepEqual(linksFor('sofa', links), []);
  assert.deepEqual(linksFor('', links), []);
  const many = Array.from({ length: 5 }, (_, i) => ({ terms: [`sale ${i}`], title: `S${i}`, url: `/s${i}` }));
  assert.equal(linksFor('sale', many).length, 3);
});

test('linksHtml: one entry per link, numbered from the given start, title escaped', () => {
  const html = linksHtml(linksFor('deliv', links), 2);
  assert.ok(html.includes('id="of-suggest-item-2"') && html.includes('href="/shipping/"'));
  assert.ok(html.includes('Delivery &amp; &lt;Returns&gt;'));
  assert.equal(linksHtml([]), '');
});

test('idleHtml: recent searches, then popular ones, each a link to the search page; nothing to show is empty', () => {
  const { html, items } = idleHtml({ recent: ['oak table'], popular: ['sofa', 'rug & mat'] });
  assert.equal(items, 3);
  assert.ok(html.indexOf('oak%20table') < html.indexOf('search_query=sofa'));
  assert.ok(html.includes('rug &amp; mat'));
  assert.ok(html.includes('Recent searches') && html.includes('Popular searches'));
  assert.deepEqual(idleHtml({ recent: [], popular: [] }), { html: '', items: 0 });
});

test('recent searches: newest first, no repeats (case ignored), at most RECENT_MAX; a missing or broken store is no list', () => {
  const store = memory();
  for (const phrase of ['sofa', 'Oak Table', 'rug', 'SOFA', '  ']) rememberSearch(store, phrase);
  assert.deepEqual(recentSearches(store), ['SOFA', 'rug', 'Oak Table']);
  for (let i = 0; i < 10; i += 1) rememberSearch(store, `w${i}`);
  assert.equal(recentSearches(store).length, RECENT_MAX);
  store.setItem(RECENT_KEY, '{not json');
  assert.deepEqual(recentSearches(store), []);
  assert.deepEqual(recentSearches(null), []);
  const broken = { getItem: () => { throw new Error('denied'); }, setItem: () => { throw new Error('denied'); } };
  assert.doesNotThrow(() => rememberSearch(broken, 'sofa'));
  assert.deepEqual(recentSearches(broken), []);
});
