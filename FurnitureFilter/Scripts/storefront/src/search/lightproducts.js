// The light file of the suggestions (feeds/<build>/suggest.json.gz, written by the generator: FurnitureFeed/SuggestFile.cs), unpacked:
//   { format, generatedAt, signature, fields: ['id', 'name', ...], products: [[...], [...], ...] }
// One array per product, values in the order of `fields`. Turned back here into ordinary products with the members the search index
// (index.js fieldOf), the dictionary (suggest.js) and the panel (view/suggestions.js) read, so none of them knows the file exists.
// Names in `fields` this client does not know are skipped: the file can grow without a new client.

/** Field of the file -> member of the product. `categories` and `facets` become CustomField entries (below). */
const MEMBERS = {
  id: 'ID',
  name: 'Name',
  sku: 'Sku',
  brand: 'BrandName',
  category: 'Category',
  categoryUrl: 'CategoryUrl',
  image: 'Image',
  salePrice: 'SalePriceStr',
  price: 'PriceStr',
  url: 'DetailsUrl',
};

/**
 * Custom field names the values come back under: `Category` is the one fieldOf puts in the category field; any other name that is
 * not Brand or a NON_FACET_FIELDS name counts as a facet value, and `Facet` is none of those.
 */
export const CATEGORY_FIELD = 'Category';
export const FACET_FIELD = 'Facet';
const LISTS = { categories: CATEGORY_FIELD, facets: FACET_FIELD };

/**
 * @param {object} file   the unpacked light file
 * @returns {object[]} products in the file's order, with ID, Name, Sku, BrandName, Category, CategoryUrl, CustomField, Image,
 *   SalePriceStr, PriceStr, DetailsUrl (those of them the file has)
 * @throws {Error} when the file is not of that shape (no `fields` list, no `products` list, a product that is not an array, a list
 *   value that is not an array): the caller then takes the file of all products
 */
export function lightProducts(file) {
  if (!file || typeof file !== 'object') throw new Error('light file: not an object');
  const { fields, products } = file;
  if (!Array.isArray(fields) || !fields.every((f) => typeof f === 'string')) throw new Error('light file: no fields');
  if (!fields.includes('id')) throw new Error('light file: no id field');
  if (!Array.isArray(products)) throw new Error('light file: no products');

  const plan = fields.map((name, i) => ({ i, member: MEMBERS[name], list: LISTS[name] })).filter((f) => f.member || f.list);
  return products.map((row, n) => {
    if (!Array.isArray(row)) throw new Error(`light file: product ${n} is not an array`);
    const product = {};
    const custom = [];
    for (const { i, member, list } of plan) {
      const value = row[i];
      if (member) { product[member] = value; continue; }
      if (value === null || value === undefined) continue;
      if (!Array.isArray(value)) throw new Error(`light file: product ${n} has no list in ${fields[i]}`);
      for (const v of value) custom.push({ Name: list, Value: v });
    }
    // each group keeps its order, which is all fieldOf reads (it picks the values by name)
    product.CustomField = custom;
    return product;
  });
}
