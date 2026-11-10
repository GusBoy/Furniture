import { fmtCurrency, fmtFloat, parseFloatLike } from './format.js';
import { DIMENSION_FIELD_NAMES, applyDimensions } from './dimensions.js';

/**
 * Port of `FilterBuilder.fillProduct`: one Storefront GraphQL product node -> one feed `ProductsView`
 * entry, or `null` when the product does not belong in the feed (no name, no image).
 *
 * Where the generator would drop the whole product because a number does not parse
 * (`weight`, `monthly price`), the adapter keeps the product and skips that field.
 *
 * @param {object} node GraphQL product (see query.js for the shape)
 * @param {object} ctx
 * @param {string} ctx.categoryName      name of the category being built (goes to `Category`)
 * @param {string} [ctx.catName]         category name used for the `Category` facet (subcategory name for merged products)
 * @param {string[]} [ctx.filterList]    store whitelist of custom field names; empty = no restriction
 * @param {boolean} [ctx.dontAddCatsToFilter]
 * @param {boolean} [ctx.includeOptions] turn product options into facets (the generator does so for new installs)
 * @param {boolean} [ctx.includePriceRange] fill MinPriceStr/MaxPriceStr from variants (off in the current generator)
 * @param {number} [ctx.sortOrder]       rank in the platform's FEATURED order (the platform has no sort_order field)
 * @param {number} [ctx.totalSold]       rank derived from the BEST_SELLING order, larger = sells better
 */
export function fillProduct(node, ctx) {
  const filterList = ctx.filterList ?? [];
  const inFilterList = (name) => filterList.some((f) => f.toLowerCase() === String(name).toLowerCase());

  if (!node || !node.name) return null;
  const image = node.defaultImage?.url;
  if (!image) return null;

  const prices = node.prices ?? {};
  // REST `price` is the base price, `sale_price` the discounted one; GraphQL `price` is already the final price.
  const price = prices.basePrice?.value ?? prices.price?.value ?? 0;
  const sale = prices.salePrice?.value ?? 0;
  const retail = prices.retailPrice?.value ?? 0;
  const salePrice = sale === 0 ? price : sale;

  const brandName = node.brand?.name ?? '';
  const brandId = node.brand?.entityId ?? 0;

  let view = {
    ID: node.entityId,
    Sku: node.sku ?? '',
    Name: node.name,
    Image: image,
    Category: ctx.categoryName,
    CategoryUrl: null,
    SalePrice: salePrice,
    SalePriceStr: fmtFloat(salePrice),
    RetailPriceStr: retail === 0 ? '' : '$' + fmtFloat(retail),
    PriceStr: price === 0 ? '' : '$' + fmtFloat(price),
    MonthlyPrice: null,
    DetailsUrl: node.path ?? '',
    Height: node.height?.value ?? 0,
    Width: node.width?.value ?? 0,
    Depth: node.depth?.value ?? 0,
    Weight: node.weight?.value ?? 0,
    // The generator formats these once, from the product's own values, before Dimensions/weight
    // overrides run, so they can differ from Width/Weight. The client uses them as slider labels.
    HeightStr: fmtFloat(node.height?.value ?? 0),
    WidthStr: fmtFloat(node.width?.value ?? 0),
    DepthStr: fmtFloat(node.depth?.value ?? 0),
    WeightStr: fmtFloat(node.weight?.value ?? 0),
    BrandID: brandId,
    BrandName: brandName,
    Dimensions: null,
    MaxPriceStr: null,
    MinPriceStr: null,
    CustomField: [],
  };

  if (ctx.includePriceRange) {
    const variantPrices = (node.variants?.edges ?? [])
      .map((e) => e.node?.prices?.price?.value)
      .filter((v) => typeof v === 'number');
    if (variantPrices.length > 1) {
      view.MaxPriceStr = fmtCurrency(Math.max(...variantPrices));
      view.MinPriceStr = fmtCurrency(Math.min(...variantPrices));
    }
  }

  if (!ctx.dontAddCatsToFilter) {
    const catName = ctx.catName ?? ctx.categoryName;
    if (catName) view.CustomField.push({ Name: 'Category', Value: catName, ID: 0 });
  }

  if (brandName !== '') {
    view.CustomField.push({ Name: 'Brand', Value: brandName, ID: brandId });
  }

  // The generator adds option values only when the store has no whitelist: with a whitelist the
  // `else` branch is skipped for every option, so none are added. Reproduced as is.
  if (ctx.includeOptions && filterList.length === 0) {
    for (const option of node.productOptions?.edges ?? []) {
      // GraphQL lists modifiers next to options; the generator reads only REST `options` (variant options).
      if (option.node?.isVariantOption === false) continue;
      const displayName = option.node?.displayName;
      for (const value of option.node?.values?.edges ?? []) {
        const label = value.node?.label;
        if (displayName && label != null) view.CustomField.push({ Name: displayName, Value: label, ID: 0 });
      }
    }
  }

  for (const edge of node.customFields?.edges ?? []) {
    const { name, value } = edge.node ?? {};
    if (name == null) continue;
    if (filterList.length > 0 && !inFilterList(name)) continue;

    const lower = String(name).toLowerCase();
    if (lower === 'style' || lower === 'color' || lower === 'stock') {
      view.CustomField.push({ Name: name, Value: value, ID: 0 });
    } else if (DIMENSION_FIELD_NAMES.includes(lower)) {
      view.Dimensions = value;
      view = applyDimensions(view, value);
    } else if (lower === 'weight') {
      // "10 lbs", "10 lbs.", with stray non-ASCII characters
      const asciiOnly = String(value).replace(/[^\u0000-\u007F]/g, '');
      const w = parseFloatLike(String(value).replace(' lbs', ''))
        ?? NaN;
      const fallback = parseFloatLike(asciiOnly.replace(' lbs.', ''));
      const parsed = Number.isFinite(w) ? w : fallback;
      if (parsed > 0 && view.Weight === 0) view.Weight = parsed;
    } else if (lower === 'monthly price') {
      const m = parseFloatLike(String(value).replace('$', ''));
      view.MonthlyPrice = value;
      if (Number.isFinite(m)) {
        view.SalePrice = m;
        view.SalePriceStr = value;
      }
    } else {
      view.CustomField.push({ Name: name, Value: value, ID: 0 });
    }
  }

  view.SortOrder = ctx.sortOrder ?? 0;
  view.TotalSold = ctx.totalSold ?? 0;
  return view;
}
