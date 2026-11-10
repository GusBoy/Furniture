import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { buildCategory, formatUpdated, resolveCatName, subtreeCategoryNames } from '../src/category.js';

const fixture = (name) => JSON.parse(readFileSync(new URL(`./fixtures/${name}`, import.meta.url), 'utf8'));
const cat = { id: 10, name: 'Living Room', path: '/Living-Room' };
const NOW = new Date(2026, 10, 10, 7, 5, 9);

const node = (id, extra = {}) => ({
  entityId: id, sku: `SKU${id}`, name: `Product ${id}`, path: `/p${id}/`,
  brand: { entityId: 1, name: 'Acme' },
  defaultImage: { url: `https://cdn/${id}.jpg` },
  prices: { basePrice: { value: 10 }, salePrice: null, retailPrice: null },
  width: { value: 1 }, height: { value: 1 }, depth: { value: 1 }, weight: { value: 1 },
  categories: { edges: [{ node: { entityId: 10, name: 'Living Room', path: '/living-room/' } }] },
  customFields: { edges: [] },
  ...extra,
});
const withColor = (id, color, extra = {}) => node(id, { customFields: { edges: [{ node: { name: 'Color', value: color } }] }, ...extra });
const facet = (result, name) => result.CustomFilds.find((f) => f.CustomFieldName === name);
const idsOf = (result, facetName, valueName) =>
  facet(result, facetName).CastomFields.find((v) => v.Name === valueName).ProductIds.map((p) => result.ProductsView[p].ID);

test('skipped products do not shift the indexes of the ones after them', () => {
  const nodes = [
    withColor(1, 'Red'),
    withColor(2, 'Red', { defaultImage: null }),      // no image: dropped
    withColor(3, 'Red', { name: '' }),                // no name: dropped
    withColor(4, 'Red', { sku: 'SKU1' }),             // duplicate SKU of product 1: dropped
    withColor(5, 'Blue'),
    withColor(6, 'Red'),
  ];
  const r = buildCategory(cat, nodes, {}, NOW);
  assert.deepEqual(r.ProductsView.map((p) => p.ID), [1, 5, 6]);
  assert.deepEqual(idsOf(r, 'Color', 'Red'), [1, 6]);
  assert.deepEqual(idsOf(r, 'Color', 'Blue'), [5]);
});

test('every index points into ProductsView and at a product that has that value', () => {
  const nodes = Array.from({ length: 30 }, (_, i) => withColor(i + 1, i % 3 === 0 ? 'Red' : 'Blue', i % 5 === 0 ? { defaultImage: null } : {}));
  const r = buildCategory(cat, nodes, {}, NOW);
  for (const f of r.CustomFilds) {
    for (const v of f.CastomFields) {
      for (const p of v.ProductIds) {
        assert.ok(Number.isInteger(p) && p >= 0 && p < r.ProductsView.length, `${f.CustomFieldName}/${v.Name} index ${p}`);
        assert.ok(r.ProductsView[p].CustomField.some((c) => c.Name === f.CustomFieldName && c.Value === v.Name));
      }
    }
  }
});

test('products with an empty SKU are all kept', () => {
  const r = buildCategory(cat, [node(1, { sku: '' }), node(2, { sku: '' }), node(3, { sku: '' })], {}, NOW);
  assert.equal(r.ProductsView.length, 3);
});

test('facets: Category and Brand first, then fields in order of appearance; values sorted', () => {
  const r = buildCategory(cat, [
    node(1, { customFields: { edges: [{ node: { name: 'Style', value: 'Modern' } }, { node: { name: 'Color', value: 'Zinc' } }] } }),
    node(2, { customFields: { edges: [{ node: { name: 'Color', value: 'Amber' } }] } }),
  ], {}, NOW);
  assert.deepEqual(r.CustomFilds.map((f) => f.CustomFieldName), ['Category', 'Brand', 'Style', 'Color']);
  assert.deepEqual(facet(r, 'Color').CastomFields.map((v) => v.Name), ['Amber', 'Zinc']);
});

test('values differing only by case are one value; the first spelling is kept', () => {
  const r = buildCategory(cat, [withColor(1, 'Dark Gray'), withColor(2, 'dark gray'), withColor(3, 'DARK GRAY')], {}, NOW);
  const colors = facet(r, 'Color').CastomFields;
  assert.equal(colors.length, 1);
  assert.equal(colors[0].Name, 'Dark Gray');
  assert.deepEqual(colors[0].ProductIds, [0, 1, 2]);
});

test('legacy containers are present and empty, as the client expects', () => {
  const r = buildCategory(cat, [withColor(1, 'Red')], {}, NOW);
  assert.deepEqual(r.Products, []);
  assert.deepEqual(r.Filters, []);
  for (const f of r.CustomFilds) for (const v of f.CastomFields) {
    assert.equal(v.Count, 0);
    assert.deepEqual(v.ProductInventoryListAll, []);
  }
  assert.equal(r.CategoryUrl, '/living-room');
  assert.equal(r.ProductsView[0].CategoryUrl, '/living-room');
});

test('Category facet carries the subcategory a product was merged from', () => {
  const sub = (id, name, path) => ({ node: { entityId: id, name, path } });
  const inParent = node(1);
  const inChild = node(2, { categories: { edges: [sub(30, 'Motion', '/living-room/sofas/motion/')] } });
  const inTwo = node(3, { categories: { edges: [sub(31, 'Sofas', '/living-room/sofas/'), sub(30, 'Motion', '/living-room/sofas/motion/')] } });
  const both = node(4, { categories: { edges: [sub(30, 'Motion', '/living-room/sofas/motion/'), sub(10, 'Living Room', '/living-room/')] } });
  const elsewhere = node(5, { categories: { edges: [sub(99, 'Other', '/bedroom/')] } });

  assert.equal(resolveCatName(inParent, cat), 'Living Room');
  assert.equal(resolveCatName(inChild, cat), 'Motion');
  assert.equal(resolveCatName(inTwo, cat), 'Sofas', 'first descendant by URL order');
  assert.equal(resolveCatName(both, cat), 'Living Room', 'a product sitting in the category keeps that category name');
  assert.equal(resolveCatName(elsewhere, cat), 'Living Room', 'falls back to the category being built');
  const lookalike = node(6, { categories: { edges: [sub(40, 'Sectionals', '/living-room-sectionals/')] } });
  assert.equal(resolveCatName(lookalike, cat), 'Living Room', 'a URL that merely starts with the same letters is not inside the category');
  assert.deepEqual([...subtreeCategoryNames(inTwo, cat)].sort(), ['Motion', 'Sofas']);
  assert.deepEqual([...subtreeCategoryNames(lookalike, cat)], []);

  const r = buildCategory(cat, [inParent, inChild, inTwo], {}, NOW);
  assert.deepEqual(facet(r, 'Category').CastomFields.map((v) => v.Name), ['Living Room', 'Motion', 'Sofas']);
});

test('DontLoadProductsFromSubCats keeps only products assigned to the category itself', () => {
  const child = node(2, { categories: { edges: [{ node: { entityId: 30, name: 'Motion', path: '/living-room/motion/' } }] } });
  const r = buildCategory(cat, [node(1), child], { dontLoadProductsFromSubCats: true }, NOW);
  assert.deepEqual(r.ProductsView.map((p) => p.ID), [1]);
});

test('DontAddCatsToFilter leaves the Category facet empty', () => {
  const r = buildCategory(cat, [node(1)], { dontAddCatsToFilter: true }, NOW);
  assert.deepEqual(facet(r, 'Category').CastomFields, []);
});

test('Updated is formatted like the generator (en-US, 12-hour clock)', () => {
  assert.equal(formatUpdated(new Date(2026, 10, 10, 7, 5, 9)), '11/10/2026 7:05:09 AM');
  assert.equal(formatUpdated(new Date(2026, 0, 2, 0, 0, 0)), '1/2/2026 12:00:00 AM');
  assert.equal(formatUpdated(new Date(2026, 5, 30, 15, 45, 1)), '6/30/2026 3:45:01 PM');
  assert.equal(buildCategory(cat, [], {}, NOW).Updated, '11/10/2026 7:05:09 AM');
});

test('orange5: facet membership of 80 real products equals what the generator published', () => {
  const nodes = fixture('orange5-products.graphql.json');
  const expected = new Map(fixture('orange5-products.feed.json').map((p) => [p.ID, p]));
  const r = buildCategory({ id: 6084, name: 'Living Room', path: '/living-room' }, nodes, { includeOptions: true }, NOW);
  assert.equal(r.ProductsView.length, nodes.length, 'no real product is dropped');

  const wanted = [...new Set([...expected.values()].flatMap((p) => p.CustomField.map((c) => c.Name)))];
  assert.ok(wanted.includes('Options') || wanted.includes('Colors'), 'the fixture carries option facets');
  const diffs = [];
  for (const [index, p] of r.ProductsView.entries()) {
    const fromFacets = [];
    for (const name of wanted) {
      const f = facet(r, name);
      if (!f) continue;
      for (const v of f.CastomFields) if (v.ProductIds.includes(index)) fromFacets.push(`${name}=${v.Name}`);
    }
    const fromFeed = expected.get(p.ID).CustomField.filter((c) => wanted.includes(c.Name)).map((c) => `${c.Name}=${c.Value}`);
    if (fromFacets.sort().join('|') !== fromFeed.sort().join('|')) diffs.push(`${p.ID}: adapter=${fromFacets.join('|')} feed=${fromFeed.join('|')}`);
  }
  assert.deepEqual(diffs, [], `\n${diffs.slice(0, 10).join('\n')}`);
});
