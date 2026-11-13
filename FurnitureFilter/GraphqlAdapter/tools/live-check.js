/*
 * READ-ONLY check of the new storefront module on a real store page. It sends only GraphQL queries to the page's own
 * /graphql; it writes nothing to the store, its files or the page, and it keeps its cache in memory only.
 *
 *   1. npm run console            -> dist/console-check.js (the adapter bundle plus this file)
 *   2. open a category page of the store in a normal browser, e.g. https://orange5.mybigcommerce.com/bedroom/beds/
 *   3. DevTools -> Console -> paste the whole dist/console-check.js, press Enter, wait a few seconds
 *
 * The Storefront token is looked for in this order: a global TOKEN you set, window.OrangeFiltersConfig.token, any token
 * embedded in the page (the theme usually has one for its own GraphQL calls), then a prompt. Each candidate is tried
 * with a tiny query before it is used. Tokens are never printed in full.
 *
 * What it settles (each line of the report says PASS, FAIL or INFO):
 *   - does `route` return the category's id AND name for the address, with and without the trailing slash
 *   - is the product count of the route lookup the total incl. subcategories (compared with the category tree)
 *   - how long a cold category build takes, how many requests it needs, and that the return visit needs none
 *   - how the built feed compares with the feed file currently published for this category (by product ID)
 *   - how long a platform search takes and whether the result is within the limit
 * The result is also left in window.OrangeFiltersLiveCheck.
 */
(async () => {
  const A = window.OrangeFiltersAdapter;
  if (!A) return console.error('paste dist/adapter.bundle.js (or dist/console-check.js) first');

  const mask = (t) => `${String(t).slice(0, 6)}...${String(t).slice(-4)} (${String(t).length} chars)`;
  const lines = [];
  const say = (status, text) => { lines.push({ status, text }); console.log(`${status.padEnd(5)} ${text}`); };
  const requestsNow = () => performance.getEntriesByType('resource').filter((e) => /\/graphql/.test(e.name)).length;

  // ---- token
  async function works(token) {
    try {
      const r = await fetch('/graphql', { method: 'POST', headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` }, body: JSON.stringify({ query: '{ site { settings { storeName } } }' }) });
      const body = await r.json();
      return r.ok && !body.errors && Boolean(body.data);
    } catch { return false; }
  }
  const candidates = [typeof TOKEN !== 'undefined' ? TOKEN : null, window.OrangeFiltersConfig?.token,
    ...new Set(document.documentElement.innerHTML.match(/eyJ[\w-]{10,}\.[\w-]{10,}\.[\w-]{10,}/g) ?? [])].filter(Boolean);
  let token = null;
  for (const candidate of candidates) { if (await works(candidate)) { token = candidate; break; } }
  if (!token) { const asked = prompt('Storefront token of this store (read-only):'); if (asked && await works(asked.trim())) token = asked.trim(); }
  if (!token) return console.error('no working Storefront token found: set TOKEN = "..." and run again');
  say('INFO', `using Storefront token ${mask(token)}`);

  const client = A.createClient({ endpoint: '/graphql', token });
  const norm = (p) => String(p).toLowerCase().replace(/\/+$/, '');
  const path = location.pathname;
  const summary = { path, checks: lines };
  window.OrangeFiltersLiveCheck = summary;

  try {
    // ---- 1. route lookup: id and name, both spellings
    const withSlash = await A.resolveCategory(client.request, `${norm(path)}/`, { refresh: true });
    const withoutSlash = await A.resolveCategory(client.request, norm(path), { refresh: true });
    if (!withSlash) { say('FAIL', `route found no category for ${path}: is this a category page?`); return; }
    say(withSlash.id > 0 ? 'PASS' : 'FAIL', `route returns the category id: ${withSlash.id}`);
    say(withSlash.name ? 'PASS' : 'FAIL', `route returns the category name: "${withSlash.name}" (needed for CategoryName and the Category facet)`);
    say(withoutSlash && withoutSlash.id === withSlash.id ? 'PASS' : 'FAIL', `the address with and without the trailing slash find the same category (${withoutSlash ? withoutSlash.id : 'none'})`);
    const missing = await A.resolveCategory(client.request, '/no-such-category-zz9/', { refresh: true });
    say(missing === null ? 'PASS' : 'FAIL', 'an address that is not a category gives no category');

    // ---- 2. is the count the total with subcategories?
    const tree = await client.loadCategoryTree();
    const node = tree.find((c) => norm(c.path) === norm(path));
    if (node) {
      say(node.productCount === withSlash.productCount ? 'PASS' : 'INFO',
        `product count: ${withSlash.productCount} from the lookup, ${node.productCount} in the category tree`);
    } else {
      say('INFO', `product count from the lookup: ${withSlash.productCount} (the category tree has no entry for this path)`);
    }

    // ---- 3. cold build and return visit (in-memory cache, nothing stored in the browser)
    const memory = new Map();
    const cache = { get: async (k) => memory.get(k) ?? null, set: async (k, v) => { memory.set(k, v); return true; } };
    const config = { token, endpoint: '/graphql', page: { pathname: path } };
    const before = requestsNow();
    const cold = await A.loadForPage(config, { cache, report: (e, c) => say('INFO', `report ${c?.stage}: ${e.message}`) });
    const coldRequests = requestsNow() - before;
    if (cold.kind !== 'category') { say('FAIL', `loadForPage did not build the category: ${cold.kind} ${cold.reason ?? cold.error?.message ?? ''}`); return; }
    const feed = cold.feed;
    const facets = feed.CustomFilds.filter((f) => f.CastomFields.length).map((f) => `${f.CustomFieldName}(${f.CastomFields.length})`).join(' ');
    say('PASS', `cold build: ${feed.ProductsView.length} products in ${cold.elapsedMs} ms with ${coldRequests} GraphQL requests`);
    say('INFO', `facets: ${facets}`);
    say(feed.ProductsView.length >= withSlash.productCount * 0.95 ? 'PASS' : 'FAIL', `the feed has ${feed.ProductsView.length} products against ${withSlash.productCount} counted (a gap means missing or hidden products)`);
    const bad = feed.CustomFilds.flatMap((f) => f.CastomFields.flatMap((v) => v.ProductIds)).filter((i) => i < 0 || i >= feed.ProductsView.length);
    say(bad.length === 0 ? 'PASS' : 'FAIL', `every ProductIds entry points inside ProductsView (${bad.length} dangling)`);

    const beforeWarm = requestsNow();
    const warm = await A.loadForPage(config, { cache });
    say(warm.fromCache && requestsNow() === beforeWarm ? 'PASS' : 'FAIL', `return visit: fromCache=${warm.fromCache}, ${requestsNow() - beforeWarm} requests, ${warm.elapsedMs} ms`);
    summary.cold = { products: feed.ProductsView.length, ms: cold.elapsedMs, requests: coldRequests };

    // ---- 4. against the feed file published today (stale feeds are expected to differ)
    try {
      const file = `${norm(path).replace(/\//g, '_')}.json`;
      const response = await fetch(`/content/OrangeFilters/Category/${file}`);
      if (response.ok) {
        const published = await response.json();
        const old = new Set(published.ProductsView.map((p) => String(p.ID)));
        const now = new Set(feed.ProductsView.map((p) => String(p.ID)));
        const onlyFeed = [...old].filter((id) => !now.has(id)).length;
        const onlyGraph = [...now].filter((id) => !old.has(id)).length;
        say('INFO', `published feed (${published.Updated}): ${old.size} products; only in the feed ${onlyFeed}, only in GraphQL ${onlyGraph}, in both ${old.size - onlyFeed}`);
      } else {
        say('INFO', `no published feed for this category at Category/${file} (HTTP ${response.status})`);
      }
    } catch (e) { say('INFO', `could not read the published feed: ${e.message}`); }

    // ---- 5. search
    const phrase = new URLSearchParams(location.search).get('q') || 'bed';
    const searchStarted = performance.now();
    const search = await client.loadSearch(phrase);
    const searchMs = Math.round(performance.now() - searchStarted);
    if (search.tooLarge) say('INFO', `search "${phrase}": ${search.productCount} matches, above the limit of ${A.DEFAULT_MAX_SEARCH_PRODUCTS}: no filters would be built`);
    else say('PASS', `search "${phrase}": ${search.feed.ProductsView.length} products in ${searchMs} ms`);
  } catch (error) {
    say('FAIL', `stopped by an error: ${error.message}${error.status ? ` (HTTP ${error.status})` : ''}`);
  } finally {
    const failed = lines.filter((l) => l.status === 'FAIL').length;
    console.log(failed === 0 ? '--- all checks passed ---' : `--- ${failed} check(s) FAILED ---`);
    summary.failed = failed;
    summary.done = true;
  }
})();
