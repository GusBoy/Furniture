import { CATEGORY_PRICE_RANGE_QUERY, CATEGORY_TOTAL_QUERY } from './query.js';

/**
 * Starting price ranges (the last one has no upper bound). Ranges that turn out to hold many products
 * are split further, so these only need to be a sensible first guess, not tuned per store.
 */
export const DEFAULT_PRICE_EDGES = [0, 25, 50, 100, 200, 400, 800, 1600, 3200, 6400];

/**
 * Loads every product of a category by splitting it into price ranges and loading the ranges in
 * parallel. The platform pages a single listing strictly one page after another (about 0.9 s per 50
 * products), so a category of 800 products takes ~17 s in one listing and ~2 s in ten ranges.
 *
 * Correctness does not depend on the ranges: the result is checked against the category total and,
 * if anything is missing (a product without a price, a range the platform treats differently), the
 * caller's sequential loader is used instead. Products that land in two ranges are merged by id.
 *
 * @param {(query:string, variables:object) => Promise<object>} request
 * @param {number} categoryId
 * @param {object} [options]
 * @param {() => Promise<object[]>} [options.fallback] sequential loader used when the ranges miss products
 * @param {number[]} [options.edges]      starting range boundaries
 * @param {number} [options.splitAbove]   a range with more products than this is split in four
 * @param {number} [options.concurrency]  ranges loaded at the same time
 * @param {number} [options.maxRanges]    upper bound on ranges, against runaway splitting
 * @param {{rangeQuery:string,totalQuery:string,variables:object}} [options.scope] another listing than a category
 * @returns {Promise<{nodes:object[], total:number, ranges:number, requests:number, fallback:boolean}>}
 */
export async function loadInPriceRanges(request, categoryId, {
  fallback,
  edges = DEFAULT_PRICE_EDGES,
  splitAbove = 150,
  concurrency = 10,
  maxRanges = 64,
  scope = null,
} = {}) {
  // What is being loaded: a category (default) or any other listing with the same price-range shape, e.g. a search.
  const { rangeQuery, totalQuery, variables: scopeVariables } = scope
    ?? { rangeQuery: CATEGORY_PRICE_RANGE_QUERY, totalQuery: CATEGORY_TOTAL_QUERY, variables: { categoryId } };
  let requests = 0;
  const ask = (query, variables) => { requests++; return request(query, variables); };

  // Products are kept per range and put together in price order at the end: the order of the result must not
  // depend on which response arrived first (it decides the order of facets and the SortOrder ranks).
  const buckets = [];
  const queue = edges.map((lo, i) => ({ min: lo, max: i + 1 < edges.length ? edges[i + 1] : null }));
  let ranges = queue.length;

  async function loadRange(range) {
    const bucket = { min: range.min, max: range.max ?? Infinity, nodes: [] };
    buckets.push(bucket);
    let cursor = null;
    let first = true;
    for (;;) {
      const data = await ask(rangeQuery, { ...scopeVariables, min: range.min, max: range.max, cursor });
      const products = data.site?.search?.searchProducts?.products;
      if (!products) throw new Error('graphql response has no products');
      for (const edge of products.edges) bucket.nodes.push(edge.node);

      if (first) {
        first = false;
        // Split in four at once: every split costs one more round trip, so few deep splits beat many halvings.
        const parts = splitInFour(range);
        if ((products.collectionInfo?.totalItems ?? 0) > splitAbove && parts && ranges + parts.length - 1 <= maxRanges) {
          ranges += parts.length - 1;
          queue.push(...parts); // the first page is kept; the parts load their own pages
          return;
        }
      }
      if (!products.pageInfo.hasNextPage) return;
      const next = products.pageInfo.endCursor;
      if (!next || next === cursor) throw new Error('graphql paging did not advance');
      cursor = next;
    }
  }

  const totalPromise = ask(totalQuery, scopeVariables)
    .then((d) => d.site?.search?.searchProducts?.products?.collectionInfo?.totalItems ?? null);

  // A small worker pool: each worker takes the next range until none are left. Splitting adds ranges
  // to the queue while others are still running, so workers wait for those that might still split.
  let active = 0;
  await new Promise((resolve, reject) => {
    let failed = false;
    const pump = () => {
      if (failed) return;
      while (active < concurrency && queue.length > 0) {
        const range = queue.shift();
        active++;
        loadRange(range).then(() => { active--; pump(); }, (error) => { failed = true; reject(error); });
      }
      if (active === 0 && queue.length === 0) resolve();
    };
    pump();
  });

  const total = await totalPromise;
  // Lowest price first; a range comes before the parts it was split into (same start, wider end).
  buckets.sort((a, b) => a.min - b.min || b.max - a.max);
  const byId = new Map();
  for (const bucket of buckets) {
    for (const node of bucket.nodes) if (!byId.has(node.entityId)) byId.set(node.entityId, node);
  }
  const nodes = [...byId.values()];
  if (total != null && nodes.length < total && fallback) {
    return { nodes: await fallback(), total, ranges, requests, fallback: true };
  }
  return { nodes, total: total ?? nodes.length, ranges, requests, fallback: false };
}

/** Four parts of a price range (halves of halves), or null when it cannot be split. */
export function splitInFour(range) {
  const halves = split(range);
  if (!halves) return null;
  return halves.flatMap((h) => split(h) ?? [h]);
}

/** Two halves of a price range, or null when it cannot be split any further. */
export function split({ min, max }) {
  if (max == null) {
    const mid = min > 0 ? min * 2 : 1;
    return [{ min, max: mid }, { min: mid, max: null }];
  }
  if (max - min < 0.02) return null;
  const mid = Math.round(((min + max) / 2) * 100) / 100;
  return [{ min, max: mid }, { min: mid, max }];
}
