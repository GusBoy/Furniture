// Pure comparison of an adapter feed with a published feed (used by tools/parity.mjs).
// Products are matched by ID, never by position.
const f32 = Math.fround;
export const imageKey = (url) => (String(url).match(/\/products\/(\d+)\/(?:images\/)?(\d+)\//) ?? []).slice(1).join('/');
const factPairs = (list) => list.map((c) => `${c.Name}=${c.Value}`).sort();

/** How many published ProductIds point outside ProductsView, or at a product that lacks that facet value. */
export function feedDefects(feed) {
  let total = 0; let outOfBounds = 0; let wrongTarget = 0;
  for (const facet of feed.CustomFilds ?? []) {
    for (const value of facet.CastomFields ?? []) {
      for (const position of value.ProductIds ?? []) {
        total++;
        const product = feed.ProductsView[position];
        if (!product) { outOfBounds++; continue; }
        if (!product.CustomField.some((c) => c.Name === facet.CustomFieldName && String(c.Value).toLowerCase() === String(value.Name).toLowerCase())) wrongTarget++;
      }
    }
  }
  return { total, outOfBounds, wrongTarget };
}

/**
 * @param {object} ours      adapter feed
 * @param {object} published feed published by the generator
 * @param {Map<number, Set<string>>} [validCategories] product id -> names of every category the product
 *   belongs to. The published feeds pick one of them inconsistently (and sometimes a sibling of the
 *   category being built), so a different pick is reported as `acceptedCategory`, not as a difference.
 */
export function compareCategory(ours, published, validCategories = new Map()) {
  const mine = new Map(ours.ProductsView.map((p) => [p.ID, p]));
  const theirs = new Map(published.ProductsView.map((p) => [p.ID, p]));
  const onlyFeed = [...theirs.keys()].filter((id) => !mine.has(id));
  const onlyGraphql = [...mine.keys()].filter((id) => !theirs.has(id));
  const diffs = new Map(); // field -> [{ id, adapter, feed }]
  const acceptedCategory = [];
  const note = (field, id, adapter, feed) => {
    if (!diffs.has(field)) diffs.set(field, []);
    diffs.get(field).push({ id, adapter, feed });
  };

  for (const [id, a] of mine) {
    const b = theirs.get(id);
    if (!b) continue;
    for (const k of ['Sku', 'Name', 'DetailsUrl', 'BrandName', 'BrandID', 'SalePriceStr', 'PriceStr', 'RetailPriceStr', 'WidthStr', 'HeightStr', 'DepthStr', 'WeightStr']) {
      if (a[k] !== b[k]) note(k, id, a[k], b[k]);
    }
    for (const k of ['SalePrice', 'Width', 'Height', 'Depth', 'Weight']) {
      if (f32(a[k] ?? 0) !== f32(b[k] ?? 0)) note(k, id, a[k], b[k]);
    }
    if (imageKey(a.Image) !== imageKey(b.Image)) note('Image', id, imageKey(a.Image), imageKey(b.Image));
    // Facet values of the product; empty values never become facets on either side.
    const keep = (list) => factPairs(list.filter((c) => c.Value != null && String(c.Value) !== ''));
    const fa = keep(a.CustomField).join(' | ');
    const fb = keep(b.CustomField).join(' | ');
    if (fa !== fb) {
      const [onlyOurs, onlyTheirs] = [keep(a.CustomField).filter((x) => !keep(b.CustomField).includes(x)), keep(b.CustomField).filter((x) => !keep(a.CustomField).includes(x))];
      const categoryOnly = [...onlyOurs, ...onlyTheirs].every((x) => x.startsWith('Category='));
      const theirPick = onlyTheirs.map((x) => x.slice('Category='.length));
      if (categoryOnly && theirPick.length > 0 && theirPick.every((name) => validCategories.get(id)?.has(name))) {
        acceptedCategory.push({ id, adapter: onlyOurs.join(), feed: onlyTheirs.join() });
      } else {
        note('facet values', id, fa, fb);
      }
    }
  }
  return { onlyFeed, onlyGraphql, diffs, acceptedCategory, common: [...mine.keys()].filter((id) => theirs.has(id)).length };
}
