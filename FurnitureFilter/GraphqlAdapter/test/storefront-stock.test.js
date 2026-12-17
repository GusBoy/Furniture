import { test } from 'node:test';
import assert from 'node:assert/strict';
import { isOutOfStock, applyStock, orderStock } from '../../Scripts/storefront/src/engine/stock.js';
import { sortProducts } from '../../Scripts/storefront/src/engine/sort.js';

const product = (ID, tracking, level) => ({ ID, Name: `P${ID}`, SalePrice: ID * 10, Inventory_tracking: tracking, Inventory_level: level });

test('isOutOfStock: none is never out of stock; product/variant tracking with a level at or below zero is', () => {
  assert.equal(isOutOfStock(product(1, 'none', 0)), false);
  assert.equal(isOutOfStock(product(2, 'none', -5)), false);
  assert.equal(isOutOfStock(product(3, 'product', 0)), true);
  assert.equal(isOutOfStock(product(4, 'product', -2)), true);
  assert.equal(isOutOfStock(product(5, 'variant', 0)), true);
  assert.equal(isOutOfStock(product(6, 'product', 5)), false);
  assert.equal(isOutOfStock(product(7, undefined, 0)), false);
  assert.equal(isOutOfStock(product(8, '', 0)), false);
});

test('orderStock: end moves out-of-stock to the end for any sort, keeping each part\'s own order; off and hide leave the list as it is', () => {
  const list = [product(1, 'product', 5), product(2, 'product', 0), product(3, 'product', 3), product(4, 'product', 0)];
  const byPriceAsc = sortProducts(list, 'priceasc'); // already 1,2,3,4 by rising price
  assert.deepEqual(orderStock(byPriceAsc, 'end').map((p) => p.ID), [1, 3, 2, 4]);
  const byPriceDesc = sortProducts(list, 'pricedesc'); // 4,3,2,1
  assert.deepEqual(orderStock(byPriceDesc, 'end').map((p) => p.ID), [3, 1, 4, 2]);
  assert.deepEqual(orderStock(byPriceAsc, 'off').map((p) => p.ID), byPriceAsc.map((p) => p.ID));
  assert.deepEqual(orderStock(byPriceAsc, 'hide').map((p) => p.ID), byPriceAsc.map((p) => p.ID), 'hide does its work in applyStock, not here');
});

test('applyStock: hide drops out-of-stock products before anything else sees them; off and end leave the list as it is', () => {
  const list = [product(1, 'product', 5), product(2, 'product', 0), product(3, 'variant', -1)];
  assert.deepEqual(applyStock(list, 'hide').map((p) => p.ID), [1]);
  assert.deepEqual(applyStock(list, 'off').map((p) => p.ID), [1, 2, 3]);
  assert.deepEqual(applyStock(list, 'end').map((p) => p.ID), [1, 2, 3], 'end reorders later, in orderStock');
});

test('a store that does not track stock at all (orange5 today): nothing is ever out of stock', () => {
  const list = [product(1, 'none', 0), product(2, 'none', -3)];
  assert.ok(list.every((p) => !isOutOfStock(p)));
  assert.deepEqual(orderStock(list, 'end').map((p) => p.ID), [1, 2]);
  assert.deepEqual(applyStock(list, 'hide').map((p) => p.ID), [1, 2]);
});
