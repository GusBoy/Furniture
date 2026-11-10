/*
 * Runs the LIVE client (filterOrangeAppCat5.js, unchanged) on data built by the adapter, in the DevTools
 * console of a store category page. Nothing is written to the store or to the page's files.
 *
 *   Quick way: npm run console  -> dist/console.js is the bundle plus this probe in one file. Open the page, paste the
 *   whole file into the console, enter the token when asked. The steps below are the same thing done by hand.
 *
 *   1. npm run bundle                   -> dist/adapter.bundle.js (about 20 KB)
 *   2. open a category page of the store, e.g. https://orange5.mybigcommerce.com/bedroom/bedroom-sets/king/
 *   3. DevTools console: paste the whole dist/adapter.bundle.js, press Enter
 *   4. console: TOKEN = '<storefront token of this store>'   (settings.json -> StorefrontToken; the origin of the
 *      page must be in the token's allowed CORS origins)
 *   5. paste this file, press Enter, wait a few seconds for the printed report
 *
 * What it does: builds the category feed from /graphql, makes jQuery answer the client's request for
 * Category/<slug>.json with it, calls the client's own GetProducts() again and reports what the client built.
 * Reload the page afterwards: the first run of the client (on the published feed) already drew its UI once,
 * so the page is in a mixed state after the probe.
 *
 * Run in real Chrome on orange5 /bedroom/bedroom-sets/king (2026-11-10): the client drew the same 155 products, the
 * same 3 filter blocks and checkbox labels as with the published feed, and selecting a Color value gave the same
 * result (24 products). A headless browser gets Cloudflares "Just a moment" page from the store, use a visible one.
 */
(async () => {
  const A = window.OrangeFiltersAdapter;
  if (!A) return console.error('paste dist/adapter.bundle.js first');
  const token = typeof TOKEN !== 'undefined' ? TOKEN : prompt('Storefront token of this store:');
  if (!token) return console.error('no token given');
  if (typeof GetProducts !== 'function' || !window.jQuery) return console.error('the filter client is not on this page');

  const errors = [];
  const onError = (e) => errors.push(e.message || String(e));
  window.addEventListener('error', onError);

  const norm = (p) => p.toLowerCase().replace(/\/+$/, '');
  const client = A.createClient({ endpoint: '/graphql', token });
  const tree = await client.loadCategoryTree();
  const category = tree.find((c) => norm(c.path) === norm(location.pathname));
  if (!category) return console.error('no category for', location.pathname);

  const started = performance.now();
  const result = await client.loadCategory(category, { includeOptions: true }, { maxProducts: 5000, parallel: true, ranks: 'featured' });
  const buildMs = Math.round(performance.now() - started);
  if (result.tooLarge) return console.error('category is too large for the adapter');
  const feed = result.feed;
  console.log(`adapter: ${feed.ProductsView.length} products in ${buildMs} ms, facets ${feed.CustomFilds.filter((f) => f.CastomFields.length).map((f) => `${f.CustomFieldName}(${f.CastomFields.length})`).join(' ')}`);

  const realAjax = jQuery.ajax;
  let served = 0;
  jQuery.ajax = function (options) {
    if (options && typeof options.url === 'string' && /\/Category\/[^/]+\.json/.test(options.url) && !/settings\.json/.test(options.url)) {
      served++;
      setTimeout(() => options.success(JSON.parse(JSON.stringify(feed))), 0);
      return { done() { return this; }, fail() { return this; }, always() { return this; } };
    }
    return realAjax.apply(this, arguments);
  };

  jQuery('#filterDiv').empty();
  GetProducts(location.pathname, jQuery('.productGrid').html(), window.curentSorting || 'featured');

  setTimeout(() => {
    jQuery.ajax = realAjax;
    window.removeEventListener('error', onError);
    const cards = jQuery('.productGrid .product').length;
    const boxes = jQuery('#filterDiv input[type=checkbox]').length;
    console.log(JSON.stringify({
      feedServedToClient: served === 1,
      productCardsDrawn: cards,
      filterCheckboxesDrawn: boxes,
      expectedFirstPageCards: Math.min(feed.ProductsView.length, 12),
      errors,
      verdict: served === 1 && cards > 0 && boxes > 0 && errors.length === 0 ? 'OK' : 'LOOK AT THE NUMBERS',
    }, null, 2));
  }, 5000);
})();
