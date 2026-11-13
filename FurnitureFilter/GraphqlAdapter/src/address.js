// Page addresses: the two spellings of a path and the key of a category. Pure, no requests, so the storefront client can use it
// without pulling in the GraphQL code of route.js.

const KEY_PREFIX = 'orangeFilters.category:';

/**
 * The two spellings of a page address, or null for the home page (never a category).
 * Query string and fragment are not part of a route.
 */
export function pathVariants(address) {
  let path = String(address ?? '').split('#')[0].split('?')[0].trim();
  if (!path.startsWith('/')) path = `/${path}`;
  const base = path.replace(/\/+$/, '');
  if (base === '') return null;
  return { withoutSlash: base, withSlash: `${base}/` };
}

/** Same key for `/bedroom/beds` and `/bedroom/beds/`, whatever the letter case. */
export function cacheKey(address) {
  const variants = pathVariants(address);
  return variants ? KEY_PREFIX + variants.withoutSlash.toLowerCase() : null;
}
