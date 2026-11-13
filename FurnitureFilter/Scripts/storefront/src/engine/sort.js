import { RELEVANCE, sortsFor } from '../config.js';

// field and direction per sort value of the BigCommerce theme
const ORDER = {
  bestselling: ['TotalSold', 1],
  featured: ['SortOrder', 1],
  alphaasc: ['Name', 1],
  alphadesc: ['Name', -1],
  priceasc: ['SalePrice', 1],
  pricedesc: ['SalePrice', -1],
};

const compare = (a, b) => (a > b ? 1 : a < b ? -1 : 0);

/**
 * A sorted copy. "Relevance" keeps the order the products come in (the search's order, best match first; the facets keep it);
 * an unknown sort keeps the order too.
 */
export function sortProducts(products, sort) {
  const order = sort === RELEVANCE ? null : ORDER[sort];
  if (!order) return products.slice();
  const [field, direction] = order;
  return products.slice().sort((a, b) => direction * compare(a[field], b[field]));
}

/** The sort a page starts with when the address names none: "Relevance" on the search page, the merchant's sort elsewhere. */
export const defaultSortFor = (search, merchantSort) => (search ? RELEVANCE : merchantSort);

/** The sort of the address (`arg`) when the page offers it, otherwise the page's default (`arg=relevance` on a category is ignored). */
export function pickSort(saved, { search, merchantSort }) {
  return sortsFor(search).some((s) => s.value === saved) ? saved : defaultSortFor(search, merchantSort);
}
