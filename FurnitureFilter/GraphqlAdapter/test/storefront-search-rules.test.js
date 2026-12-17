// The merchant's search rules on the search page (design arch-epic-freshclick-parity, "Поиск: порядок шагов", AD-22, AD-23).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { parseRules } from '../../Scripts/storefront/src/rules.js';
import {
  applySearchRules, emptyFallback, mayRedirect, searchRedirect, normalizeSku, normalizeTerm, oneWaySynonymGroups, redirectFor, REDIRECT_REPEAT_MS,
} from '../../Scripts/storefront/src/search/rules.js';

const p = (ID, extra = {}) => ({ ID, Name: `P${ID}`, Sku: `SKU-${ID}`, DetailsUrl: `/p${ID}/`, CategoryUrl: null, CustomField: [], ...extra });
const rules = (search) => parseRules({ format: 1, search });

test('normalizeTerm: lower case, trimmed, inner spaces collapsed', () => {
  assert.equal(normalizeTerm('  Red   SOFA '), 'red sofa');
  assert.equal(normalizeTerm(null), '');
});

test('normalizeSku: spaces and dashes do not count', () => {
  assert.equal(normalizeSku('AB-35'), 'ab35');
  assert.equal(normalizeSku(' ab 35 '), 'ab35');
});

test('redirectFor: the merchant redirect wins over the SKU and the category', () => {
  const r = rules({ redirects: [{ terms: ['sofa'], url: '/promo/' }], skuRedirect: true, categoryRedirect: true });
  const url = redirectFor('Sofa', r, { products: [p(1, { Sku: 'SOFA' })], categories: [{ name: 'Sofa', path: '/sofas/' }] });
  assert.equal(url, '/promo/');
});

test('redirectFor: a redirect matches the whole phrase only, not a word of it', () => {
  const r = rules({ redirects: [{ terms: ['returns'], url: '/returns/' }] });
  assert.equal(redirectFor('returns', r, {}), '/returns/');
  assert.equal(redirectFor('  RETURNS ', r, {}), '/returns/');
  assert.equal(redirectFor('returns policy', r, {}), null);
});

test('redirectFor: an exact SKU opens the product, ignoring case, spaces and dashes; only when switched on and only one product has it', () => {
  const products = [p(1, { Sku: 'AB-35' }), p(2, { Sku: 'AB-350' }), p(3, { Sku: 'DUP' }), p(4, { Sku: 'dup' })];
  assert.equal(redirectFor('ab 35', rules({ skuRedirect: true }), { products }), '/p1/');
  assert.equal(redirectFor('AB35', rules({ skuRedirect: true }), { products }), '/p1/');
  assert.equal(redirectFor('ab-35', rules({}), { products }), null);
  assert.equal(redirectFor('dup', rules({ skuRedirect: true }), { products }), null);
  assert.equal(redirectFor('ab', rules({ skuRedirect: true }), { products }), null);
});

test('redirectFor: a product address that is not a safe path is never followed', () => {
  const products = [p(1, { Sku: 'X1', DetailsUrl: 'javascript:alert(1)' })];
  assert.equal(redirectFor('x1', rules({ skuRedirect: true }), { products }), null);
});

test('redirectFor: a phrase that is a category name opens the category, when switched on; a name two categories share does not', () => {
  const categories = [{ name: 'Sofas', path: '/sofas/' }, { name: 'King', path: '/beds/king/' }, { name: 'king', path: '/sets/king/' }];
  assert.equal(redirectFor('sofas', rules({ categoryRedirect: true }), { categories }), '/sofas/');
  assert.equal(redirectFor('sofas', rules({}), { categories }), null);
  assert.equal(redirectFor('king', rules({ categoryRedirect: true }), { categories }), null);
});

test('mayRedirect: the same phrase is not redirected twice within the window, another phrase is', () => {
  const store = new Map();
  const session = { getItem: (k) => store.get(k) ?? null, setItem: (k, v) => store.set(k, v) };
  assert.equal(mayRedirect('sofa', session, 1000), true);
  assert.equal(mayRedirect('sofa', session, 1000 + REDIRECT_REPEAT_MS - 1), false);
  assert.equal(mayRedirect('chair', session, 2000), true);
  assert.equal(mayRedirect('sofa', session, 1000 + REDIRECT_REPEAT_MS + 1), true);
});

test('mayRedirect: a storage that throws still lets the redirect happen once', () => {
  const session = { getItem() { throw new Error('x'); }, setItem() { throw new Error('x'); } };
  assert.equal(mayRedirect('sofa', session, 1), true);
});

test('oneWaySynonymGroups: each rule is a group the from-word expands to, never the other way', () => {
  const r = rules({ oneWaySynonyms: [{ from: 'sofa', to: ['couch', 'sectional'] }] });
  const map = oneWaySynonymGroups(r);
  assert.deepEqual([...map.get('sofa')], ['sofa', 'couch', 'sectional']);
  assert.equal(map.has('couch'), false);
});

test('applySearchRules: excluded products and categories go, hidden ones go for their phrase only', () => {
  const list = [p(1), p(2, { CategoryUrl: '/clearance/' }), p(3), p(4, { CustomField: [{ Name: 'CategoryUrl', Value: '/x/' }] })];
  const r = rules({ excludeProducts: [1], excludeCategories: ['/clearance/'], hides: [{ term: 'sofa', products: [3] }] });
  assert.deepEqual(applySearchRules(list, 'sofa', r, list).map((x) => x.ID), [4]);
  assert.deepEqual(applySearchRules(list, 'chair', r, list).map((x) => x.ID), [3, 4]);
});

test('applySearchRules: an excluded category also catches its subcategories', () => {
  const list = [p(1, { CategoryUrl: '/clearance/old/' }), p(2, { CategoryUrl: '/clearance-tables/' })];
  const r = rules({ excludeCategories: ['/clearance/'] });
  assert.deepEqual(applySearchRules(list, 'x', r, list).map((x) => x.ID), [2]);
});

test('applySearchRules: pinned products come first in the merchant order, even when the search did not find them; others keep their order', () => {
  const catalog = [p(1), p(2), p(3), p(4), p(5)];
  const found = [p(3), p(1), p(4)];
  const r = rules({ pins: [{ term: 'sofa', products: [5, 4, 99] }] });
  assert.deepEqual(applySearchRules(found, 'Sofa', r, catalog).map((x) => x.ID), [5, 4, 3, 1]);
});

test('applySearchRules: exclusion beats pinning (AD-23)', () => {
  const catalog = [p(1), p(2)];
  const r = rules({ pins: [{ term: 'sofa', products: [2] }], excludeProducts: [2], hides: [] });
  assert.deepEqual(applySearchRules([p(1)], 'sofa', r, catalog).map((x) => x.ID), [1]);
  const r2 = rules({ pins: [{ term: 'sofa', products: [2] }], hides: [{ term: 'sofa', products: [2] }] });
  assert.deepEqual(applySearchRules([p(1)], 'sofa', r2, catalog).map((x) => x.ID), [1]);
});

test('applySearchRules: without rules the list is returned as it is', () => {
  const list = [p(2), p(1)];
  assert.deepEqual(applySearchRules(list, 'x', parseRules(null), list), list);
});

test('emptyFallback: page first, then popular products that are in the catalog and not excluded, else nothing', () => {
  const catalog = [p(1), p(2), p(3)];
  assert.deepEqual(emptyFallback(rules({ emptyPage: '/tips/', emptyPopular: [1] }), catalog), { kind: 'page', url: '/tips/' });
  assert.deepEqual(emptyFallback(rules({ emptyPopular: [3, 9, 1], excludeProducts: [1] }), catalog), { kind: 'popular', products: [catalog[2]] });
  assert.equal(emptyFallback(rules({}), catalog), null);
  assert.equal(emptyFallback(rules({ emptyPopular: [9] }), catalog), null);
});

function memorySession() {
  const items = new Map();
  return { getItem: (k) => (items.has(k) ? items.get(k) : null), setItem: (k, v) => items.set(k, String(v)) };
}

test('searchRedirect: the redirect target once; the same phrase within the repeat window stays on the results (no loop)', () => {
  const r = rules({ redirects: [{ terms: ['returns'], url: '/returns/' }] });
  const session = memorySession();
  assert.equal(searchRedirect('returns', r, {}, session, 1000), '/returns/');
  assert.equal(searchRedirect('Returns', r, {}, session, 2000), null, 'back from the page within the window: show results');
  assert.equal(searchRedirect('returns', r, {}, session, 1000 + REDIRECT_REPEAT_MS + 1), '/returns/');
});

test('searchRedirect: no target leaves the session untouched; no rules, no redirect', () => {
  const session = memorySession();
  assert.equal(searchRedirect('sofa', rules({}), { products: [p(1)] }, session, 1), null);
  assert.equal(session.getItem('of-redirect'), null);
  assert.equal(searchRedirect('', rules({ redirects: [{ terms: ['x'], url: '/x/' }] }), {}, session, 1), null);
});

test('applySearchRules: exact SKU first (spaces, dashes and case ignored) when switched on; a pin still comes before it', () => {
  const found = [p(1, { Sku: 'AB-100' }), p(2, { Sku: 'ab 35' }), p(3, { Sku: 'AB35X' })];
  const on = rules({ exactSkuFirst: true });
  assert.deepEqual(applySearchRules(found, 'AB-35', on, found).map((x) => x.ID), [2, 1, 3]);
  assert.deepEqual(applySearchRules(found, 'AB-35', rules({}), found).map((x) => x.ID), [1, 2, 3], 'off: as found');
  const pinned = rules({ exactSkuFirst: true, pins: [{ term: 'ab-35', products: [3] }] });
  assert.deepEqual(applySearchRules(found, 'AB-35', pinned, found).map((x) => x.ID), [3, 2, 1]);
});
