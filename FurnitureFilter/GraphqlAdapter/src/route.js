import { CATEGORY_TOTAL_QUERY } from './query.js';

/** One request, two aliases: the platform distinguishes `/a/b` from `/a/b/`, the shopper's address can be either. */
export const CATEGORY_BY_PATH_QUERY = `
  query CategoryByPath($withSlash: String!, $withoutSlash: String!) {
    site {
      withSlash: route(path: $withSlash) { node { __typename ... on Category { entityId name } } }
      withoutSlash: route(path: $withoutSlash) { node { __typename ... on Category { entityId name } } }
    }
  }`;

export { pathVariants, cacheKey } from './address.js';
import { pathVariants, cacheKey } from './address.js';

// Storage can be missing, blocked or full (private mode, site settings): every access is allowed to fail.
function readEntry(storage, key) {
  try {
    const raw = storage?.getItem(key);
    if (!raw) return null;
    const entry = JSON.parse(raw);
    return Number.isInteger(entry?.id) && typeof entry.name === 'string' ? entry : null;
  } catch { return null; }
}

function writeEntry(storage, key, entry) {
  try { storage?.setItem(key, JSON.stringify(entry)); } catch { /* works without the cache */ }
}

/** Drops a remembered address, e.g. when its category no longer exists. */
export function forgetCategory(address, storage) {
  const key = cacheKey(address);
  if (!key) return;
  try { storage?.removeItem(key); } catch { /* nothing to do */ }
}

/**
 * Category of a page address as `{ id, name, productCount, fromCache }`, or null when the address is not a category.
 * A remembered address makes no request. `productCount` is the platform's total for the category including its
 * subcategories (the number that decides between plain and parallel loading), not just products attached directly.
 * Failures of the platform are thrown, not turned into "not a category".
 *
 * @param {Function} request  `createClient(...).request`
 * @param {string} address    `location.pathname`
 * @param {{storage?: Storage, refresh?: boolean}} [options]
 */
export async function resolveCategory(request, address, { storage, refresh = false } = {}) {
  const variants = pathVariants(address);
  if (!variants) return null;

  const key = cacheKey(address);
  if (!refresh) {
    const cached = readEntry(storage, key);
    if (cached) return { id: cached.id, name: cached.name, productCount: cached.productCount ?? 0, fromCache: true };
  }

  const site = (await request(CATEGORY_BY_PATH_QUERY, variants)).site ?? {};
  const hit = [site.withSlash, site.withoutSlash].map((r) => r?.node).find((node) => node?.__typename === 'Category' && Number.isInteger(node.entityId));
  if (!hit) {
    forgetCategory(address, storage);
    return null;
  }

  const total = await request(CATEGORY_TOTAL_QUERY, { categoryId: hit.entityId });
  const productCount = total.site?.search?.searchProducts?.products?.collectionInfo?.totalItems ?? 0;

  const name = typeof hit.name === 'string' ? hit.name : '';
  writeEntry(storage, key, { id: hit.entityId, name, productCount });
  return { id: hit.entityId, name, productCount, fromCache: false };
}
