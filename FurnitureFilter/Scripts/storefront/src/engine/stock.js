// Out-of-stock products (spec storefront-product-grid): a step before and after the usual facet/sort pipeline (design, decision 1).

/** BigCommerce's own rule: tracking is on (by product or by variant) and the level is at or below zero. */
export const isOutOfStock = (p) => Boolean(p.Inventory_tracking) && p.Inventory_tracking !== 'none' && Number(p.Inventory_level) <= 0;

/** `hide`: drops out-of-stock products before the facets and ranges are computed, so nothing counts them. Otherwise unchanged. */
export const applyStock = (products, mode) => (mode === 'hide' ? products.filter((p) => !isOutOfStock(p)) : products);

/** `end`: a stable move of the out-of-stock products to the end of an already-sorted list, keeping each part's own order. Otherwise unchanged. */
export function orderStock(sorted, mode) {
  if (mode !== 'end') return sorted;
  const inStock = [];
  const outOfStock = [];
  for (const p of sorted) (isOutOfStock(p) ? outOfStock : inStock).push(p);
  return [...inStock, ...outOfStock];
}
