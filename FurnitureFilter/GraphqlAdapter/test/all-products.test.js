import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { buildCategory } from '../src/category.js';
import { buildProductsViewAll, buildStats } from '../src/all-products.js';
import { fillProduct } from '../src/fillProduct.js';

const fixture = (name) => JSON.parse(readFileSync(new URL(`./fixtures/${name}`, import.meta.url), 'utf8'));

const node = (id, extra = {}) => ({
  entityId: id, sku: `S${id}`, name: `Product ${id}`, path: `/p${id}/`,
  brand: { entityId: 1, name: 'Acme' }, defaultImage: { url: `https://cdn/${id}.jpg` },
  prices: { basePrice: { value: 5 }, salePrice: null, retailPrice: null },
  categories: { edges: [] }, customFields: { edges: [] },
  ...extra,
});
const sofas = { id: 1, name: 'Sofas', path: '/sofas' };
const chairs = { id: 2, name: 'Chairs', path: '/chairs' };
const feeds = () => [
  buildCategory(sofas, [node(1), node(2)]),
  buildCategory(chairs, [node(2), node(3), node(4, { brand: null })]),
];

test('every product once; the first category that holds it decides CategoryUrl', () => {
  const all = buildProductsViewAll(feeds());
  assert.deepEqual(all.map((p) => p.ID), [1, 2, 3, 4]);
  assert.equal(all.find((p) => p.ID === 2).CategoryUrl, '/sofas');
  assert.equal(all.find((p) => p.ID === 3).CategoryUrl, '/chairs');
});

test('no categories, no products', () => {
  assert.deepEqual(buildProductsViewAll([]), []);
});

test('the list survives the client search on the search page', () => {
  // The client's generateFilters(): substring match on Name, CategoryUrl, BrandName and Sku, all lower-cased.
  const search = (list, q) => list.filter((p) => p.ID != 0 && (
    p.Name.toLowerCase().indexOf(q) != -1 || p.CategoryUrl.toLowerCase().indexOf(q) != -1
    || p.BrandName.toLowerCase().indexOf(q) != -1 || p.Sku.toLowerCase().indexOf(q) != -1));

  const all = JSON.parse(JSON.stringify(buildProductsViewAll(feeds())));
  assert.deepEqual(search(all, 'product 3').map((p) => p.ID), [3]);
  assert.deepEqual(search(all, 'sofas').map((p) => p.ID), [1, 2]);
  assert.deepEqual(search(all, 'acme').map((p) => p.ID), [1, 2, 3]);
  assert.deepEqual(search(all, 's4').map((p) => p.ID), [4], 'a product without a brand has BrandName "" and does not break the search');
});

test('every real product keeps all the keys the generator wrote, except the ones the client never reads', () => {
  const nodes = fixture('orange5-products.graphql.json');
  const expected = fixture('orange5-products.feed.json');
  const ours = new Set(Object.keys(fillProduct(nodes[0], { categoryName: 'Living Room', includeOptions: true })));
  ours.add('CategoryUrl');
  const missing = Object.keys(expected[0]).filter((k) => !ours.has(k)).sort();
  // IsStock/IsFeatured/Inventory_*: no GraphQL source, and the client has no reference to them.
  assert.deepEqual(missing, ['Inventory_level', 'Inventory_tracking', 'Inventory_warning_level', 'IsFeatured', 'IsStock']);

  const client = readFileSync(new URL('../../Scripts/live/filterOrangeAppCat5.js', import.meta.url), 'utf8');
  for (const key of missing) assert.equal(client.includes(key), false, `${key} is read by the client`);
});

test('stats.json: ISO local time with offset, like the generator', () => {
  const s = buildStats(new Date(2026, 10, 10, 7, 5, 9, 123));
  assert.match(s.Updated, /^2026-11-10T07:05:09\.1230000[+-]\d{2}:\d{2}$/);
});
