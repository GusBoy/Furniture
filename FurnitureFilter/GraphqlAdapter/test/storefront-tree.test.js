// The Category facet as a tree: engine/tree.js and its use by engine/facets.js (spec storefront-filter-panel, filter-panel-search-and-tree).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { buildTree, hasTree, nodeState, nodesForUrl, normalizeSelection, toggleNode, urlKeyOf } from '../../Scripts/storefront/src/engine/tree.js';
import { computeView, displayName, knownValues, productsWithout } from '../../Scripts/storefront/src/engine/facets.js';
import { activeChips } from '../../Scripts/storefront/src/engine/chips.js';
import { writeUrlState } from '../../Scripts/storefront/src/urlstate.js';
import { nodeName } from '../../Scripts/storefront/src/engine/tree.js';

// Furniture (1): Bedroom (2) > Beds (3) > King Beds (8), Queen Beds (9); Bedroom > Nightstands (6), Accessories (20);
// Dining (5) > Chairs (14), Accessories (21, no page). Dining comes first in the store's menu.
const SUBS = [
  { Id: 2, ParentId: 1, Name: 'Bedroom', Path: '/furniture/bedroom/', SortOrder: 2 },
  { Id: 3, ParentId: 2, Name: 'Beds', Path: '/furniture/bedroom/beds/', SortOrder: 0 },
  { Id: 8, ParentId: 3, Name: 'King Beds', Path: '/furniture/bedroom/beds/king/', SortOrder: 0 },
  { Id: 9, ParentId: 3, Name: 'Queen Beds', Path: '/furniture/bedroom/beds/queen/', SortOrder: 0 },
  { Id: 6, ParentId: 2, Name: 'Nightstands', Path: '/furniture/bedroom/nightstands/', SortOrder: 1 },
  { Id: 20, ParentId: 2, Name: 'Accessories', Path: '/furniture/bedroom/accessories/', SortOrder: 2 },
  { Id: 5, ParentId: 1, Name: 'Dining', Path: '/furniture/dining/', SortOrder: 1 },
  { Id: 14, ParentId: 5, Name: 'Chairs', Path: '/furniture/dining/chairs/', SortOrder: 0 },
  { Id: 21, ParentId: 5, Name: 'Accessories', Path: null, SortOrder: 1 },
];
let nextId = 100;
const product = (cats, fields = {}) => ({
  ID: nextId++, Name: `P${nextId}`, SalePrice: 100, CategoryIds: cats,
  CustomField: [{ Name: 'Category', Value: 'flat' }, ...Object.entries(fields).map(([Name, Value]) => ({ Name, Value }))],
});
const PRODUCTS = [
  product([8], { Brand: 'Acme' }), product([8], { Brand: 'Bolt' }), product([8], { Brand: 'Acme' }), // 3 king
  product([9], { Brand: 'Acme' }), product([9], { Brand: 'Acme' }), product([9], { Brand: 'Bolt' }), product([9], { Brand: 'Bolt' }), product([9], { Brand: 'Bolt' }), // 5 queen
  product([3], { Brand: 'Acme' }), product([3], { Brand: 'Bolt' }), product([3], { Brand: 'Bolt' }), // 3 directly in Beds
  product([2, 14], { Brand: 'Acme' }), // a bench in Bedroom and in Chairs
  product([14], { Brand: 'Bolt' }),
  product([1], { Brand: 'Acme' }), product([1], { Brand: 'Bolt' }), // directly in Furniture
  product([6], { Brand: 'Zed' }), product([20], { Brand: 'Zed' }), product([21], { Brand: 'Zed' }), // a nightstand and the two Accessories
];
const TREE = buildTree({ rootId: 1, rootName: 'Furniture', subcategories: SUBS }, PRODUCTS);
const NONE = new Set();
const view = (picked, extra = new Map()) => computeView(PRODUCTS, { selection: new Map([...(picked.size ? [['Category', picked]] : []), ...extra]), ranges: {}, hiddenFacets: NONE, tree: TREE });
const countOf = (v, id) => v.facets.find((f) => f.name === 'Category').values.find((x) => x.name === id)?.count ?? 0;
const set = (...ids) => new Set(ids.map(String));
const sorted = (s) => [...s].sort();

// ---- 5.1 the tree
test('tree: three levels, children under their parent, the store menu order then the name', () => {
  assert.deepEqual(TREE.roots, ['5', '2', '1'], 'Dining (menu 1) before Bedroom (menu 2), the category itself last');
  assert.deepEqual(TREE.nodes.get('2').children, ['3', '6', '20']);
  assert.deepEqual(TREE.nodes.get('3').children, ['8', '9']);
  assert.equal(TREE.nodes.get('9').parent, '3');
  assert.equal(hasTree(SUBS), true);
  assert.equal(hasTree([]), false);
  assert.equal(hasTree(undefined), false);
});

test('tree: a node for the category itself only when products sit directly in it', () => {
  assert.equal(TREE.nodes.get('1').name, 'Furniture');
  assert.equal(TREE.nodes.get('1').own, true);
  assert.deepEqual(TREE.nodes.get('1').children, []);
  const without = buildTree({ rootId: 1, rootName: 'Furniture', subcategories: SUBS }, PRODUCTS.filter((p) => !p.CategoryIds.includes(1)));
  assert.equal(without.nodes.has('1'), false);
  assert.deepEqual(without.roots, ['5', '2']);
});

test('tree: a cycle in the data does not hang and its nodes are left out; unknown ids are ignored', () => {
  const cyclic = buildTree({ rootId: 1, rootName: 'X', subcategories: [...SUBS, { Id: 40, ParentId: 41, Name: 'A' }, { Id: 41, ParentId: 40, Name: 'B' }] }, []);
  assert.equal(cyclic.nodes.has('40'), false);
  assert.equal(cyclic.nodes.has('41'), false);
  assert.deepEqual(sorted(TREE.nodesOf({ CategoryIds: [8, 999] })), ['2', '3', '8']);
  assert.deepEqual([...TREE.nodesOf({})], []);
});

test('tree: a product is in its nodes and all their ancestors', () => {
  assert.deepEqual(sorted(TREE.nodesOf(PRODUCTS[0])), ['2', '3', '8']);
  assert.deepEqual(sorted(TREE.nodesOf(PRODUCTS[11])), ['14', '2', '5']);
  assert.deepEqual(sorted(TREE.nodesOf(PRODUCTS[13])), ['1']);
});

// ---- 5.2 counts and filtering through the facet engine
test('tree counts: a parent counts its whole branch, and picking it shows that branch', () => {
  const v = view(NONE);
  assert.equal(countOf(v, '3'), 11, 'Beds = 3 king + 5 queen + 3 directly in Beds');
  assert.equal(countOf(v, '2'), 14, 'Bedroom = Beds + the bench + a nightstand + an accessory');
  assert.equal(countOf(v, '1'), 2);
  assert.equal(view(set(3)).products.length, 11);
});

test('tree counts: a product of two branches counts in both and shows under either', () => {
  const bench = PRODUCTS[11];
  assert.equal(countOf(view(NONE), '14'), 2);
  assert.ok(view(set(2)).products.includes(bench));
  assert.ok(view(set(14)).products.includes(bench));
  assert.equal(view(set(2, 14)).products.filter((p) => p === bench).length, 1, 'OR inside the facet: once');
});

test('tree counts: other facets and ranges narrow the node counts; picked nodes keep their siblings countable', () => {
  const acme = view(NONE, new Map([['Brand', new Set(['Acme'])]]));
  assert.equal(countOf(acme, '3'), 5, 'Acme in Beds: 2 king + 2 queen + 1 directly');
  const picked = view(set(8));
  assert.equal(countOf(picked, '9'), 5, 'the count of a sibling ignores the Category selection itself');
  const cheap = computeView(PRODUCTS.map((p, i) => ({ ...p, SalePrice: i < 3 ? 10 : 100 })), { selection: new Map(), ranges: { price: { min: '', max: '50' } }, hiddenFacets: NONE, tree: buildTree({ rootId: 1, rootName: 'F', subcategories: SUBS }, PRODUCTS) });
  assert.equal(cheap.facets.find((f) => f.name === 'Category').values.find((x) => x.name === '3').count, 3);
  assert.equal(productsWithout(PRODUCTS, { selection: new Map([['Category', set(9)]]), ranges: {}, hiddenFacets: NONE, tree: TREE }, 'price').length, 5);
});

test('tree counts: without a tree the flat Category values stay; a hidden Category facet stays hidden', () => {
  const flat = computeView(PRODUCTS, { selection: new Map(), ranges: {}, hiddenFacets: NONE });
  assert.deepEqual(flat.facets.find((f) => f.name === 'Category').values.map((v) => v.name), ['flat']);
  const hidden = computeView(PRODUCTS, { selection: new Map(), ranges: {}, hiddenFacets: new Set(['Category']), tree: TREE });
  assert.equal(hidden.facets.some((f) => f.name === 'Category'), false);
  assert.equal(knownValues(PRODUCTS, NONE, TREE).get('Category').has('8'), true);
});

// ---- 5.3 three-state selection
test('selection: checking a parent drops its descendants; the parent and its children show checked, the grandparent partial', () => {
  const picked = toggleNode(TREE, set(8), '3');
  assert.deepEqual(sorted(picked), ['3']);
  assert.equal(nodeState(TREE, picked, '3'), 'checked');
  assert.equal(nodeState(TREE, picked, '8'), 'checked');
  assert.equal(nodeState(TREE, picked, '9'), 'checked');
  assert.equal(nodeState(TREE, picked, '2'), 'partial');
  assert.equal(nodeState(TREE, picked, '5'), '');
});

test('selection: unchecking one child under a checked parent keeps its siblings', () => {
  const picked = toggleNode(TREE, set(3), '8');
  assert.deepEqual(sorted(picked), ['9']);
  assert.equal(nodeState(TREE, picked, '3'), 'partial');
  assert.equal(nodeState(TREE, picked, '2'), 'partial');
  const deep = toggleNode(TREE, set(2), '8');
  assert.deepEqual(sorted(deep), ['20', '6', '9'], 'from a grandparent: the other branches and the sibling along the way');
});

test('selection: all children checked turn into the parent, up the tree, but never into the node of the category itself', () => {
  assert.deepEqual(sorted(toggleNode(TREE, set(9), '8')), ['3']);
  assert.deepEqual(sorted(toggleNode(TREE, set(3, 6), '20')), ['2']);
  assert.deepEqual(sorted(toggleNode(TREE, set(2), '5')), ['2', '5'], 'roots stay roots');
});

test('selection: Beds, then uncheck King Beds, then check it again is Beds again; unchecking a picked node drops it', () => {
  let picked = toggleNode(TREE, new Set(), '3');
  picked = toggleNode(TREE, picked, '8');
  picked = toggleNode(TREE, picked, '8');
  assert.deepEqual(sorted(picked), ['3']);
  assert.deepEqual(sorted(toggleNode(TREE, picked, '3')), []);
  assert.deepEqual(sorted(normalizeSelection(TREE, ['8', '9', '3', '6'])), ['3', '6']);
});

// ---- 5.4 the address
test('address: a unique name is written as the name; a twin by its address, or id:<n> without a page', () => {
  assert.equal(urlKeyOf(TREE, '9'), 'Queen Beds');
  assert.equal(urlKeyOf(TREE, '20'), '/furniture/bedroom/accessories');
  assert.equal(urlKeyOf(TREE, '21'), 'id:21');
  assert.equal(urlKeyOf(TREE, '1'), 'Furniture');
});

test('address: an old flat link selects the node; a name used twice selects both; address and id:<n> select one', () => {
  assert.deepEqual(nodesForUrl(TREE, 'Queen Beds'), ['9']);
  assert.deepEqual(sorted(nodesForUrl(TREE, 'Accessories')), ['20', '21']);
  assert.deepEqual(nodesForUrl(TREE, '/furniture/bedroom/accessories/'), ['20']);
  assert.deepEqual(nodesForUrl(TREE, 'id:21'), ['21']);
  assert.deepEqual(nodesForUrl(TREE, 'Nowhere'), []);
  assert.deepEqual(nodesForUrl(TREE, 'id:999'), []);
});

test('address: the tree writes node keys to the address and names its chips; other facets as before', () => {
  const saved = globalThis.window;
  let written = null;
  globalThis.window = { location: { href: 'https://shop.example.com/furniture/?Category=Old&Brand=Acme' }, history: { replaceState: (_s, _t, url) => { written = new URL(url); } } };
  try {
    const selection = new Map([['Category', set(9, 21)], ['Brand', new Set(['Acme'])]]);
    const urlValue = (facet, value) => (facet === 'Category' ? urlKeyOf(TREE, value) : value);
    writeUrlState({ selection, ranges: {}, sort: 'featured', page: 1 }, { facetNames: ['Category', 'Brand'], defaultSort: 'featured', urlValue });
    assert.deepEqual(written.searchParams.getAll('Category').sort(), ['Queen Beds', 'id:21']);
    assert.deepEqual(written.searchParams.getAll('Brand'), ['Acme']);
  } finally {
    globalThis.window = saved;
  }
  const labelOf = (facet, value) => (facet === 'Category' ? nodeName(TREE, value) : displayName(facet, value));
  const chips = activeChips(new Map([['Category', set(9)], ['Brand', new Set(['Acme'])]]), {}, '', labelOf);
  assert.deepEqual(chips.map((c) => [c.value, c.label]), [['9', 'Queen Beds'], ['Acme', 'Acme']], 'the chip removes the node by its id, shows its name');
});

test('address: picking, writing and reading gives the same selection', () => {
  for (const picked of [set(9), set(20), set(21), set(3, 14), set(1, 6)]) {
    const written = [...picked].map((id) => urlKeyOf(TREE, id));
    const read = normalizeSelection(TREE, written.flatMap((v) => nodesForUrl(TREE, v)));
    assert.deepEqual(sorted(read), sorted(picked), written.join('|'));
  }
});

test('tree: a subcategory with no product of the file below it is left out, so unchecking a sibling never picks it', () => {
  const withEmpty = buildTree({ rootId: 1, rootName: 'Furniture', subcategories: [...SUBS, { Id: 30, ParentId: 3, Name: 'Empty Beds', Path: '/x/', SortOrder: 9 }] }, PRODUCTS);
  assert.equal(withEmpty.nodes.has('30'), false);
  assert.deepEqual(withEmpty.nodes.get('3').children, ['8', '9']);
  assert.deepEqual(sorted(toggleNode(withEmpty, set(3), '8')), ['9']);
});
