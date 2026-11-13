import { fillProduct } from './fillProduct.js';

const byName = (a, b) => String(a.Name).localeCompare(String(b.Name), 'en');

const norm = (path) => String(path).toLowerCase().replace(/\/+$/, '');

const inside = (node, category) => {
  const root = norm(category.path);
  return (node.categories?.edges ?? []).map((e) => e.node)
    .filter((c) => c && c.path && (norm(c.path) === root || norm(c.path).startsWith(`${root}/`)));
};

/** Names of every category of the subtree that holds the product: all of them are valid `Category` values. */
export function subtreeCategoryNames(node, category) {
  return new Set(inside(node, category).map((c) => c.name));
}

/**
 * Which category name the product's `Category` facet value carries.
 *
 * The generator merged subcategory products into the parent and tagged each with the name of the
 * category it came from. For a product that sits in several categories of the subtree the published
 * feeds are not consistent (checked on orange5: the same pair of candidates gives King for one product
 * and Cal King for the next), so no rule can reproduce them. This one is deterministic and matches
 * the page being built: the category itself when the product sits there, otherwise the first
 * descendant in URL order.
 */
export function resolveCatName(node, category) {
  const candidates = inside(node, category);
  if (candidates.some((c) => c.entityId === category.id)) return category.name;
  candidates.sort((x, y) => norm(x.path).localeCompare(norm(y.path), 'en'));
  return candidates.length > 0 ? candidates[0].name : category.name;
}

/** C# `DateTime.ToString()` in en-US: "11/10/2026 7:27:35 AM". */
export function formatUpdated(date) {
  const h = date.getHours();
  const pad = (n) => String(n).padStart(2, '0');
  return `${date.getMonth() + 1}/${date.getDate()}/${date.getFullYear()} ${h % 12 === 0 ? 12 : h % 12}:${pad(date.getMinutes())}:${pad(date.getSeconds())} ${h < 12 ? 'AM' : 'PM'}`;
}

/**
 * Builds one category feed (`Category/<slug>.json`) from the GraphQL products of that category.
 *
 * `ProductIds` are positions in `ProductsView`, assigned only after a product has been accepted, so
 * a skipped product can never shift or orphan the indexes that follow it.
 *
 * @param {{id:number,name:string,path:string}} category
 * @param {object[]} nodes GraphQL product nodes of the category (descendants included, as the platform returns them)
 * @param {object} [settings] filterList, dontAddCatsToFilter, dontLoadProductsFromSubCats, includeOptions, includePriceRange,
 *   categoryOf(node) -> {name, url} to give every product its own category instead of the one being built
 * @param {Date} [now]
 * @param {{sortOrder?:Map<number,number>,totalSold?:Map<number,number>}} [ranks] product id -> rank, see ranks.js
 */
export function buildCategory(category, nodes, settings = {}, now = new Date(), ranks = {}) {
  const url = String(category.path).toLowerCase();
  const facets = new Map();
  const facetFor = (name) => {
    if (!facets.has(name)) facets.set(name, { CustomFieldName: name, values: new Map() });
    return facets.get(name);
  };
  // Same facet order as the generator: Category and Brand first, then custom fields as they appear.
  facetFor('Category');
  facetFor('Brand');

  const view = [];
  const seenSku = new Set();

  for (const node of nodes) {
    if (settings.dontLoadProductsFromSubCats) {
      const direct = (node.categories?.edges ?? []).some((e) => e.node?.entityId === category.id);
      if (!direct) continue;
    }

    // A listing without one category (search) names each product's category itself.
    const own = settings.categoryOf?.(node);

    const product = fillProduct(node, {
      categoryName: own ? own.name : category.name,
      catName: own ? own.name : resolveCatName(node, category),
      filterList: settings.filterList ?? [],
      dontAddCatsToFilter: settings.dontAddCatsToFilter,
      includeOptions: settings.includeOptions,
      includePriceRange: settings.includePriceRange,
      sortOrder: ranks.sortOrder?.get(node.entityId),
      totalSold: ranks.totalSold?.get(node.entityId),
    });
    if (!product) continue;

    // The first product with a given SKU wins. An empty SKU is not a key: such products are kept
    // (the client looks them up by name), where the generator kept only one of them.
    if (product.Sku !== '') {
      if (seenSku.has(product.Sku)) continue;
      seenSku.add(product.Sku);
    }

    const position = view.length;
    product.CategoryUrl = own ? own.url : url;
    view.push(product);

    for (const field of product.CustomField) {
      if (field.Value == null || String(field.Value) === '') continue;
      const facet = facetFor(field.Name);
      const key = String(field.Value).toLowerCase();
      let value = facet.values.get(key);
      if (!value) {
        value = { Name: field.Value, Count: 0, ProductIds: [], ProductInventoryListAll: [] };
        facet.values.set(key, value);
      }
      if (value.ProductIds[value.ProductIds.length - 1] !== position) value.ProductIds.push(position);
    }
  }

  return {
    Updated: formatUpdated(now),
    CategoryName: category.name,
    CategoryUrl: url,
    CustomFilds: [...facets.values()].map((f) => ({
      CustomFieldName: f.CustomFieldName,
      CastomFields: [...f.values.values()].sort(byName),
    })),
    Products: [],
    ProductsView: view,
    Filters: [],
  };
}

/** First category of a product: its name and lower-case address, or empty values when it has none. */
export function firstCategoryOf(node) {
  const first = (node.categories?.edges ?? []).map((e) => e.node).find((c) => c && c.name);
  return first ? { name: first.name, url: String(first.path ?? '').toLowerCase() } : { name: '', url: '' };
}

/**
 * The feed for a search phrase, same shape as a category feed (and `ProductsView` is the flat product list the
 * search page reads). There is no single category, so each product carries its first category: that is also the
 * value of the `Category` facet.
 */
export function buildSearch(term, nodes, settings = {}, now = new Date(), ranks = {}) {
  const pseudo = { id: 0, name: String(term), path: '/search.php' };
  const feed = buildCategory(pseudo, nodes, { ...settings, categoryOf: firstCategoryOf, dontLoadProductsFromSubCats: false }, now, ranks);
  feed.CategoryUrl = '';
  return feed;
}
