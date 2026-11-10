import { test } from 'node:test';
import assert from 'node:assert/strict';
import { buildCategory } from '../src/category.js';
import { compareCategory, feedDefects, imageKey } from '../src/parity.js';

const node = (id, extra = {}) => ({
  entityId: id, sku: `S${id}`, name: `Product ${id}`, path: `/p${id}/`,
  brand: { entityId: 1, name: 'Acme' }, defaultImage: { url: `https://cdn/s/stencil/500w/products/${id}/${id}00/x.jpg` },
  prices: { basePrice: { value: 5 }, salePrice: null, retailPrice: null },
  categories: { edges: [] },
  customFields: { edges: [{ node: { name: 'Color', value: id % 2 ? 'Red' : 'Blue' } }] },
  ...extra,
});
const cat = { id: 1, name: 'Sofas', path: '/sofas' };

/** The published feed for the same products, written the way the generator writes it: positions are indexes in the full list. */
function publishedLike(nodes, dropped) {
  const ours = buildCategory(cat, nodes);
  const view = nodes.filter((n) => !dropped.includes(n.entityId))
    .map((n) => ({ ...ours.ProductsView.find((p) => p.ID === n.entityId), Image: `https://cdn/products/${n.entityId}/images/${n.entityId}00/x.386.513.jpg?c=1` }));
  const facets = ['Category', 'Brand', 'Color'].map((name) => ({ CustomFieldName: name, CastomFields: [] }));
  nodes.forEach((n, i) => {                                // i = index in the full list, as in the generator
    const product = ours.ProductsView.find((p) => p.ID === n.entityId);
    if (!product) return;
    for (const field of product.CustomField) {
      const facet = facets.find((f) => f.CustomFieldName === field.Name);
      let value = facet.CastomFields.find((v) => v.Name === field.Value);
      if (!value) { value = { Name: field.Value, ProductIds: [] }; facet.CastomFields.push(value); }
      value.ProductIds.push(i);
    }
  });
  return { ...ours, ProductsView: view, CustomFilds: facets };
}

test('imageKey: REST and GraphQL image URLs resolve to the same key', () => {
  assert.equal(imageKey('https://cdn/s-x/products/139495/images/1483636/D615.386.513.jpg?c=1'), '139495/1483636');
  assert.equal(imageKey('https://cdn/s-x/images/stencil/500w/products/139495/1483636/D615.jpg'), '139495/1483636');
});

test('identical data: no differences', () => {
  const nodes = [node(1), node(2), node(3)];
  const r = compareCategory(buildCategory(cat, nodes), publishedLike(nodes, []));
  assert.equal(r.common, 3);
  assert.deepEqual([r.onlyFeed, r.onlyGraphql, [...r.diffs]], [[], [], []]);
});

test('a skipped product shifts the published positions: counted as a feed defect, not as an adapter difference', () => {
  const nodes = [node(1), node(2), node(3), node(4)];
  const published = publishedLike(nodes, [2]);             // product 2 left out of ProductsView, indexes were not recomputed
  const ours = buildCategory(cat, nodes.filter((n) => n.entityId !== 2));

  const defects = feedDefects(published);
  assert.ok(defects.outOfBounds > 0, 'a reference past the end of ProductsView');
  assert.ok(defects.wrongTarget > 0, 'a reference that lands on another product');
  assert.equal(feedDefects(ours).outOfBounds + feedDefects(ours).wrongTarget, 0, 'the adapter output has none');

  const r = compareCategory(ours, published);
  assert.deepEqual([...r.diffs], [], 'matching by ID: nothing to report against the adapter');
  assert.deepEqual([r.onlyFeed, r.onlyGraphql], [[], []]);
});

test('products present on one side only are listed, not mixed into field differences', () => {
  const published = publishedLike([node(1), node(2), node(9)], []);
  const r = compareCategory(buildCategory(cat, [node(1), node(2), node(3)]), published);
  assert.deepEqual(r.onlyFeed, [9]);
  assert.deepEqual(r.onlyGraphql, [3]);
  assert.equal(r.common, 2);
});

test('real field differences are reported with both values', () => {
  const nodes = [node(1), node(2)];
  const published = publishedLike(nodes, []);
  published.ProductsView[0].Name = 'Renamed';
  published.ProductsView[1].SalePrice = 99;
  published.ProductsView[1].CustomField = published.ProductsView[1].CustomField.filter((c) => c.Name !== 'Color');
  const r = compareCategory(buildCategory(cat, nodes), published);
  assert.deepEqual([...r.diffs.keys()].sort(), ['Name', 'SalePrice', 'facet values']);
  assert.deepEqual(r.diffs.get('Name'), [{ id: 1, adapter: 'Product 1', feed: 'Renamed' }]);
});

test('float32 values compare equal to their double form', () => {
  const nodes = [node(1, { prices: { basePrice: { value: 79.99 }, salePrice: null, retailPrice: null } })];
  const published = publishedLike(nodes, []);
  published.ProductsView[0].SalePrice = 79.9899979;
  assert.equal(compareCategory(buildCategory(cat, nodes), published).diffs.has('SalePrice'), false);
});

test('a Category facet naming another real category of the product is accepted, not a difference', () => {
  const nodes = [node(1)];
  const ours = buildCategory(cat, nodes);
  const published = publishedLike(nodes, []);
  published.ProductsView[0].CustomField = published.ProductsView[0].CustomField.map((c) => (c.Name === 'Category' ? { ...c, Value: 'King' } : c));

  const valid = new Map([[1, new Set(['Sofas', 'King'])]]);
  const accepted = compareCategory(ours, published, valid);
  assert.equal(accepted.diffs.has('facet values'), false);
  assert.deepEqual(accepted.acceptedCategory, [{ id: 1, adapter: 'Category=Sofas', feed: 'Category=King' }]);

  const unknown = compareCategory(ours, published, new Map([[1, new Set(['Sofas'])]]));
  assert.equal(unknown.diffs.has('facet values'), true, 'a category the product is not in stays a difference');
  assert.deepEqual(unknown.acceptedCategory, []);
});

test('a Category pick is not accepted when another facet differs too', () => {
  const nodes = [node(1)];
  const published = publishedLike(nodes, []);
  published.ProductsView[0].CustomField = published.ProductsView[0].CustomField.map((c) => (c.Name === 'Category' ? { ...c, Value: 'King' } : c.Name === 'Color' ? { ...c, Value: 'Green' } : c));
  const r = compareCategory(buildCategory(cat, nodes), published, new Map([[1, new Set(['Sofas', 'King'])]]));
  assert.equal(r.diffs.has('facet values'), true);
});
