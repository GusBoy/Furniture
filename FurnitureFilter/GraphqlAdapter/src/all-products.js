/**
 * `AllProducts/ProductsViewAll.json`: every product of the store once, in the product format of the
 * category feeds. The client's search page filters this list by name, SKU, brand and category URL.
 *
 * Same rule as the generator: walk the categories in order, the first category that holds a product
 * decides its `CategoryUrl`; later copies are dropped. Pass every category, including those loaded
 * by other means, otherwise products that live only there are missing from search.
 *
 * @param {object[]} feeds category feeds from buildCategory
 */
export function buildProductsViewAll(feeds) {
  const seen = new Set();
  const all = [];
  for (const feed of feeds) {
    for (const product of feed.ProductsView) {
      if (seen.has(product.ID)) continue;
      seen.add(product.ID);
      all.push(product);
    }
  }
  return all;
}

/** `AllProducts/stats.json`: when the data was generated, as System.Text.Json writes a local DateTime. */
export function buildStats(now = new Date()) {
  const pad = (n, width = 2) => String(n).padStart(width, '0');
  const offsetMinutes = -now.getTimezoneOffset();
  const sign = offsetMinutes >= 0 ? '+' : '-';
  const offset = `${sign}${pad(Math.floor(Math.abs(offsetMinutes) / 60))}:${pad(Math.abs(offsetMinutes) % 60)}`;
  const local = `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}T${pad(now.getHours())}:${pad(now.getMinutes())}:${pad(now.getSeconds())}.${pad(now.getMilliseconds(), 3)}0000`;
  return { Updated: local + offset };
}
