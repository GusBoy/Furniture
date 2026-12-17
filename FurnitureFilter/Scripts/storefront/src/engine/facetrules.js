// The merchant's facet options (rules.json `facets`, design AD-24): merged values and the virtual On Sale / In Stock facets are made once
// on the loaded products, before the facets, the URL values and the counts; the order of facets and of values is applied by computeView.
import { t } from '../view/text.js';
import { compareValues } from './order.js';
import { isOutOfStock } from './stock.js';

/** Custom field names of the virtual facets: never a name a store uses, and readable in the URL. */
export const ON_SALE_FACET = '__onSale';
export const IN_STOCK_FACET = '__inStock';
const FACET_LABELS = new Map([[ON_SALE_FACET, 'Sale'], [IN_STOCK_FACET, 'Availability']]);

/** The heading of a facet: the merchant's text for a virtual facet, the field name for the rest. */
export const facetLabel = (name) => (FACET_LABELS.has(name) ? t(FACET_LABELS.get(name)) : name);

/** facet -> (value -> new value) applied to copies; a value merged into one already there is kept once. No map: the same list. */
export function mergeValues(products, merge) {
  if (!(merge instanceof Map) || merge.size === 0) return products;
  return products.map((product) => {
    const fields = product.CustomField || [];
    if (!fields.some((f) => merge.get(f.Name)?.has(f.Value))) return product;
    const seen = new Set();
    const merged = [];
    for (const f of fields) {
      const value = merge.get(f.Name)?.get(f.Value) ?? f.Value;
      const key = `${f.Name}\u0000${value}`;
      if (seen.has(key)) continue;
      seen.add(key);
      merged.push(value === f.Value ? f : { ...f, Value: value });
    }
    return { ...product, CustomField: merged };
  });
}

const money = (text) => Number(String(text ?? '').replace(/[^0-9.]/g, ''));

/** The price the shopper pays is below the base price (PriceStr is the base price in the feed, SalePrice the final one). */
export function isOnSale(product) {
  const base = money(product.PriceStr);
  const sale = Number(product.SalePrice);
  return base > 0 && Number.isFinite(sale) && sale < base;
}

/** Adds the On Sale and In Stock values as custom fields where the merchant switched them on. Nothing switched on: the same list. */
export function virtualFacets(products, { onSale = false, inStock = false } = {}) {
  if (!onSale && !inStock) return products;
  const saleText = t('On Sale');
  const stockText = t('In Stock');
  return products.map((product) => {
    const extra = [];
    if (onSale && isOnSale(product)) extra.push({ Name: ON_SALE_FACET, Value: saleText });
    if (inStock && !isOutOfStock(product)) extra.push({ Name: IN_STOCK_FACET, Value: stockText });
    return extra.length ? { ...product, CustomField: [...(product.CustomField || []), ...extra] } : product;
  });
}

/** Merge, then the virtual facets: the products every later step works on. No facet rules: the same list. */
export const prepareProducts = (products, rules) => virtualFacets(mergeValues(products, rules?.facets?.merge), rules?.facets ?? {});

/** The facets shown first by default, in this order; the rest follow in order of appearance. */
export const LEADING_FACETS = ['Category', 'Size'];

/** The merchant's order first (names not on the page are skipped), then the default order for the rest. */
export function orderFacetNames(names, order = []) {
  const first = order.filter((n) => names.includes(n));
  const rest = names.filter((n) => !first.includes(n));
  return [...first, ...LEADING_FACETS.filter((n) => rest.includes(n)), ...rest.filter((n) => !LEADING_FACETS.includes(n))];
}

const byName = (facet) => (a, b) => compareValues(facet, a.name, b.name);
const collator = new Intl.Collator('en', { numeric: true, sensitivity: 'base' });

/**
 * The order of the values of one facet. `default`: as given (computeView's natural/size order); `alpha`: by name; `count`: most products
 * first, ties by name; `custom`: the merchant's list first, in its order, then the rest as given.
 */
export function sortFacetValues(values, option, facet = '') {
  const sort = option?.sort ?? 'default';
  if (sort === 'alpha') return [...values].sort((a, b) => collator.compare(a.name, b.name) || byName(facet)(a, b));
  if (sort === 'count') return [...values].sort((a, b) => b.count - a.count || collator.compare(a.name, b.name));
  if (sort === 'custom') {
    const rank = new Map((option.values || []).map((v, i) => [v, i]));
    return [...values].sort((a, b) => (rank.get(a.name) ?? Infinity) - (rank.get(b.name) ?? Infinity) || values.indexOf(a) - values.indexOf(b));
  }
  return values;
}

const folder = (path) => {
  const text = String(path ?? '').trim().toLowerCase();
  return text.endsWith('/') ? text : `${text}/`;
};

/**
 * The facets hidden on this page: the store's hidden facets plus each facet the merchant hides in a category path (rules.json
 * facets.hideIn, facet -> paths) that this page is or is under. Case and a missing end slash do not matter. Nothing to add: `base` itself.
 */
export function hiddenFacetsFor(pathname, hideIn, base = new Set()) {
  if (!(hideIn instanceof Map) || hideIn.size === 0) return base;
  const here = folder(pathname);
  const extra = [...hideIn].filter(([, paths]) => paths.some((p) => here.startsWith(folder(p)))).map(([name]) => name);
  return extra.length ? new Set([...base, ...extra]) : base;
}

/** A category page without the products the merchant excluded (rules.json facets.excludeProducts). None excluded: the same list. */
export function excludeFromCategory(products, ids) {
  if (!Array.isArray(ids) || ids.length === 0) return products;
  const out = new Set(ids);
  return products.filter((p) => !out.has(p?.ID));
}
