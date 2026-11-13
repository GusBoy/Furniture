import { buildCategory, buildSearch } from './category.js';
import { bestSellingRanks, featuredRanks } from './ranks.js';
import { loadInPriceRanges } from './parallel.js';
import {
  BOUNDED_LISTS,
  CATEGORY_ORDER_QUERY,
  CATEGORY_PRODUCTS_QUERY,
  CATEGORY_TREE_DEPTH,
  CATEGORY_SUBTREE_QUERY,
  CATEGORY_TREE_QUERY,
  PAGE_SIZE,
  SEARCH_PRICE_RANGE_QUERY,
  SEARCH_PRODUCTS_QUERY,
  SEARCH_TOTAL_QUERY,
} from './query.js';

/** The platform refused or failed a request. Never swallowed: a partial category is not returned as complete. */
export class GraphqlError extends Error {
  constructor(message, { status = 0, errors = [] } = {}) {
    super(message);
    this.name = 'GraphqlError';
    this.status = status;
    this.errors = errors;
  }
}

/** Products over this count stay on the feeds: at 50 per request and ~0.8 s each they take too long. */
export const DEFAULT_MAX_PRODUCTS = 500;

/** A search with more matches than this gets no filters: it is a vague phrase, and loading it would take too long. */
export const DEFAULT_MAX_SEARCH_PRODUCTS = 2000;

/**
 * Thin Storefront GraphQL client plus the category loaders.
 * @param {object} options
 * @param {string} [options.endpoint]  '/graphql' on a storefront, absolute URL elsewhere
 * @param {string} options.token       Storefront API token
 * @param {Function} [options.fetchImpl]
 */
export function createClient({ endpoint = '/graphql', token, fetchImpl = globalThis.fetch } = {}) {
  async function request(query, variables = {}) {
    let response;
    try {
      response = await fetchImpl(endpoint, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
        body: JSON.stringify({ query, variables }),
      });
    } catch (cause) {
      throw new GraphqlError(`graphql request failed: ${cause.message}`);
    }

    let body = null;
    try { body = await response.json(); } catch { /* reported below */ }

    const errors = body?.errors ?? [];
    if (!response.ok || errors.length > 0 || !body?.data) {
      const reason = errors.map((e) => e.message).join('; ') || `HTTP ${response.status}`;
      throw new GraphqlError(`graphql error: ${reason}`, { status: response.status, errors });
    }
    return body.data;
  }

  /**
   * Flat list of `{ id, name, path, productCount }`; parents come before their children.
   * One request covers CATEGORY_TREE_DEPTH levels; branches that go deeper are fetched one by one.
   */
  async function loadCategoryTree(maxRequests = 500) {
    const roots = (await request(CATEGORY_TREE_QUERY)).site.categoryTree ?? [];

    // Nodes on the last level that still have children: those children carry only ids so far.
    const deeper = (nodes, depth, found = []) => {
      for (const n of nodes) {
        if (depth === CATEGORY_TREE_DEPTH) {
          if ((n.children?.length ?? 0) > 0) found.push(n);
        } else {
          deeper(n.children ?? [], depth + 1, found);
        }
      }
      return found;
    };

    const pending = deeper(roots, 1);
    for (let requests = 1; pending.length > 0; requests++) {
      if (requests > maxRequests) throw new GraphqlError('category tree needs too many requests');
      const node = pending.shift();
      const branch = (await request(CATEGORY_SUBTREE_QUERY, { root: node.entityId })).site.categoryTree?.[0];
      if (!branch) throw new GraphqlError(`category ${node.entityId} disappeared while loading the tree`);
      node.children = branch.children ?? [];
      pending.push(...deeper([branch], 1));
    }

    const flat = [];
    const walk = (node) => {
      flat.push({ id: node.entityId, name: node.name, path: node.path, productCount: node.productCount ?? 0 });
      for (const child of node.children ?? []) walk(child);
    };
    roots.forEach(walk);
    return flat;
  }

  /** Every page of a listing, following the cursor; a page that fails or does not advance is an error, never a short result. */
  async function pageThrough(query, variables, { label, maxPages = 1000 }) {
    const nodes = [];
    let cursor = null;
    for (let page = 0; page < maxPages; page++) {
      const data = await request(query, { ...variables, cursor });
      const products = data.site?.search?.searchProducts?.products;
      if (!products) throw new GraphqlError('graphql response has no products');

      for (const edge of products.edges) nodes.push(edge.node);
      if (!products.pageInfo.hasNextPage) return nodes;

      const next = products.pageInfo.endCursor;
      if (!next || next === cursor) throw new GraphqlError('graphql paging did not advance');
      cursor = next;
    }
    throw new GraphqlError(`${label} has more than ${maxPages} pages`);
  }

  /** All products of a category, page by page, in the platform's order for `sort`. */
  function loadCategoryProducts(categoryId, { sort = 'FEATURED', maxPages = 1000 } = {}) {
    return pageThrough(CATEGORY_PRODUCTS_QUERY, { categoryId, sort }, { label: `category ${categoryId}`, maxPages });
  }

  /** Product ids of a category in the platform's order for `sort` (ids only: a cheap request). */
  async function loadCategoryOrder(categoryId, sort, { maxPages = 1000 } = {}) {
    const ids = [];
    let cursor = null;
    for (let page = 0; page < maxPages; page++) {
      const data = await request(CATEGORY_ORDER_QUERY, { categoryId, cursor, sort });
      const products = data.site?.search?.searchProducts?.products;
      if (!products) throw new GraphqlError('graphql response has no products');

      for (const edge of products.edges) ids.push(edge.node.entityId);
      if (!products.pageInfo.hasNextPage) return ids;

      const next = products.pageInfo.endCursor;
      if (!next || next === cursor) throw new GraphqlError('graphql paging did not advance');
      cursor = next;
    }
    throw new GraphqlError(`category ${categoryId} has more than ${maxPages} pages`);
  }

  /**
   * One category as a feed object. Categories above `maxProducts` are not downloaded: the caller
   * gets `{ tooLarge: true, productCount }` and decides where their data comes from.
   * @returns {Promise<{tooLarge:true,productCount:number}|{feed:object,warnings:object[],nodes:object[]}>}
   */
  async function loadCategory(category, settings = {}, { maxProducts = DEFAULT_MAX_PRODUCTS, now, ranks = true, parallel = false } = {}) {
    if ((category.productCount ?? 0) > maxProducts) {
      return { tooLarge: true, productCount: category.productCount };
    }
    // Products come in FEATURED order, which already gives SortOrder; BEST_SELLING needs one more (ids only) pass.
    // parallel: big categories in price ranges at once (~2 s instead of ~17 s for 800 products). The
    // FEATURED order is then kept only inside each range, so SortOrder ranks become approximate.
    // One or two pages are faster as a plain listing than as ten ranges.
    const nodes = parallel && (category.productCount ?? 0) > PAGE_SIZE * 2
      ? (await loadInPriceRanges(request, category.id, { fallback: () => loadCategoryProducts(category.id, { sort: 'FEATURED' }) })).nodes
      : await loadCategoryProducts(category.id, { sort: 'FEATURED' });
    // ranks: true = both, 'featured' = only SortOrder (free), false = none. BEST_SELLING is the slow pass
    // (about 4 s extra for 155 products on orange5, against 0.8 s for the products themselves).
    const rankMaps = {};
    if (ranks) rankMaps.sortOrder = featuredRanks(nodes.map((n) => n.entityId));
    if (ranks === true) rankMaps.totalSold = bestSellingRanks(await loadCategoryOrder(category.id, 'BEST_SELLING'));
    return { feed: buildCategory(category, nodes, settings, now, rankMaps), warnings: truncationWarnings(nodes), nodes };
  }

  /**
   * Products matching a search phrase as a feed (see buildSearch). A phrase with more than `maxProducts` matches is
   * not downloaded: the caller gets `{ tooLarge: true, productCount }` and leaves the platform's own search page alone.
   * Results over two pages load in parallel price ranges; the order is the platform's relevance inside each range.
   * @returns {Promise<{tooLarge:true,productCount:number}|{feed:object,warnings:object[],nodes:object[],productCount:number}>}
   */
  async function loadSearch(term, settings = {}, { maxProducts = DEFAULT_MAX_SEARCH_PRODUCTS, now } = {}) {
    const phrase = String(term ?? '').trim();
    if (phrase === '') return { feed: buildSearch(phrase, [], settings, now), warnings: [], nodes: [], productCount: 0 };

    const totalData = await request(SEARCH_TOTAL_QUERY, { term: phrase });
    const productCount = totalData.site?.search?.searchProducts?.products?.collectionInfo?.totalItems;
    if (!Number.isInteger(productCount)) throw new GraphqlError('graphql response has no search total');
    if (productCount > maxProducts) return { tooLarge: true, productCount };

    const sequential = () => pageThrough(SEARCH_PRODUCTS_QUERY, { term: phrase, sort: 'RELEVANCE' }, { label: `search "${phrase}"` });
    const nodes = productCount > PAGE_SIZE * 2
      ? (await loadInPriceRanges(request, null, {
        scope: { rangeQuery: SEARCH_PRICE_RANGE_QUERY, totalQuery: SEARCH_TOTAL_QUERY, variables: { term: phrase } },
        fallback: sequential,
      })).nodes
      : await sequential();

    const ranks = { sortOrder: featuredRanks(nodes.map((n) => n.entityId)) };
    return { feed: buildSearch(phrase, nodes, settings, now, ranks), warnings: truncationWarnings(nodes), nodes, productCount };
  }

  return { request, loadCategoryTree, loadCategoryProducts, loadCategoryOrder, loadCategory, loadSearch };
}

/** Products where a list hit the 50-item limit, so some of its values never reached the adapter. */
export function truncationWarnings(nodes) {
  const warnings = [];
  for (const node of nodes) {
    const fields = BOUNDED_LISTS.filter((name) => node[name]?.pageInfo?.hasNextPage);
    for (const option of node.productOptions?.edges ?? []) {
      if (option.node?.values?.pageInfo?.hasNextPage) fields.push(`productOptions.${option.node.displayName}.values`);
    }
    if (fields.length > 0) warnings.push({ productId: node.entityId, fields });
  }
  return warnings;
}

export { PAGE_SIZE };
