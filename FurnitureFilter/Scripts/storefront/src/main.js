// Entry point of orange-filters-<version>.js: the storefront client, fed only by the files the server publishes.
//  - settings come from window.OrangeFiltersConfig (a Script Manager tag): On, hiddenFacets, ranges, sorting, and feedsUrl (the folder of
//    the files; /content/OrangeFilters/feeds when an older config has none). A token in an older config is ignored. No API, no settings.json request;
//  - the products of a category page come from its file, those of the search page from the file of all products (feeds.js), picked and
//    ordered by the search (src/search: words, typos, synonyms; the old whole-phrase search if that fails), and the search is
//    reported once to the store analytics (a `search` event in dataLayer, and through gtag when the page has it);
//  - nothing on the page is touched before the data is there, and nothing at all when the filters are off, the page is not a
//    category, there is no file for it, or loading fails or is slow: the theme's page stays as it is;
//  - only the ranges ticked in the settings are shown; a facet is hidden only when the merchant unticked it.
import { mountFilters } from './app.js';
import { DEFAULT_FEEDS_URL, EXCLUDED_URLS, settingsFromConfig } from './config.js';
import { loadFeeds } from './feeds.js';
import { EMPTY_RULES, loadRules } from './rules.js';
import { installErrorReporting, reportError } from './report.js';
import { reportSearch } from './search/analytics.js';
import { runSearch } from './search/page.js';
import { searchRedirect } from './search/rules.js';
import { rememberSearch } from './search/recent.js';
import { excludeFromCategory } from './engine/facetrules.js';
import { addMerchantStyle } from './view/style.js';
import { localStore, startSuggestions } from './suggestions.js';
import { setTexts } from './view/text.js';
import { createFeedCache } from '../../../GraphqlAdapter/src/cache.js';

/** sessionStorage, or null where the browser refuses it (private mode, blocked storage): redirects then happen without the repeat guard. */
function sessionStore() {
  try { return window.sessionStorage; } catch { return null; }
}

function searchTermOf(location) {
  if (!location.href.includes('search_query')) return null;
  const params = new URLSearchParams(location.search);
  return params.get('search_query') || params.get('search_query_adv') || '';
}

async function start(config, settings) {
  const searchTerm = searchTermOf(window.location);
  // one cache for the files and the search index
  const cache = createFeedCache();
  const feedsUrl = config.feedsUrl || DEFAULT_FEEDS_URL;
  // the merchant's lists (rules.json) load beside the products; without rulesVersion, or when they fail, everything stays as before
  const rulesLoading = loadRules({ feedsUrl, version: config.rulesVersion }, { report: reportError });
  const result = await loadFeeds({ feedsUrl, pathname: window.location.pathname, searchTerm: searchTerm ?? '' }, { cache });
  const rules = await rulesLoading;
  setTexts(rules.texts);

  // a phrase the merchant sends elsewhere, an exact SKU or a category name opens that page instead of the results (once per phrase)
  if (result.kind === 'search') {
    const target = searchRedirect(result.searchTerm, rules, { products: result.feed.ProductsView, categories: result.categories }, sessionStore());
    if (target) { window.location.replace(target); return; }
  }

  // the search page gets every product of the file; src/search picks and orders them
  const search = result.kind === 'search'
    ? await runSearch({ products: result.feed.ProductsView, searchTerm: result.searchTerm, build: result.build, synonyms: settings.synonyms, rules },
      { cache, report: reportError })
    : null;
  // nothing matched and the merchant set a page for that: go there
  if (search?.empty?.kind === 'page') { window.location.replace(search.empty.url); return; }
  // the merchant keeps recent searches in the shopper's browser (suggestions show them in an empty field)
  if (search && rules.search.recentSearches) rememberSearch(localStore(window), result.searchTerm);
  // a category page drops the products the merchant excluded (rules.json facets.excludeProducts)
  const products = search ? search.products : excludeFromCategory(result.feed?.ProductsView, rules.facets.excludeProducts);
  // once per page, with the count before any filter
  if (search) {
    // a corrected search reports what was typed, with 0 results, and the phrase shown instead
    reportSearch(search.corrected
      ? { searchTerm: result.searchTerm, resultsCount: 0, correctedTerm: search.corrected }
      : { searchTerm: result.searchTerm, resultsCount: search.empty ? 0 : search.products.length });
  }

  window.OrangeFiltersResult = {
    kind: result.kind,
    reason: result.reason || null,
    rulesVersion: rules === EMPTY_RULES ? null : config.rulesVersion, // the merchant's rules in use, if any
    fromCache: Boolean(result.fromCache),
    elapsedMs: result.elapsedMs,
    products: products ? products.length : 0,
    build: result.build || null,
    ageHours: Number.isFinite(result.ageMs) ? Math.round(result.ageMs / 360000) / 10 : null, // how old the data is; it is used whatever its age
    ...(search && {
      searchMs: search.searchMs, // index (built or from the cache) and query
      searchPartial: search.partial, // no product had every word: products with any word are shown
      searchCorrected: search.corrected, // the typed phrase found nothing: the products are those of this corrected phrase
      searchFallback: search.fallback, // the new search failed and the old one picked the products
      searchIndexFromCache: search.indexFromCache,
      searchPopular: search.empty?.kind === 'popular', // nothing matched: the merchant's popular products are shown
    }),
  };
  // no file, too slow, not a category: the theme stays as it is
  if (result.kind !== 'category' && result.kind !== 'search') return;
  // a category file may list its subcategories: the Category facet is then a tree (id and name of the category come with the file)
  const categoryTree = result.kind === 'category'
    ? { rootId: result.category?.id, rootName: result.category?.name ?? result.feed?.CategoryName, subcategories: result.feed?.Subcategories }
    : null;
  mountFilters({
    products, settings, searchTerm, searchPartial: Boolean(search?.partial), searchCorrected: search?.corrected ?? null,
    searchPopular: search?.empty?.kind === 'popular', categoryTree, rules, pathname: window.location.pathname,
  });
  addMerchantStyle(rules.css);
}

// The config tag hides the theme's own facets behind "Loading filters…" (class of-loading on <html>) while the data
// loads; whatever happens next, the page must get its sidebar back.
const endLoading = () => document.documentElement.classList.remove('of-loading');

function main() {
  const config = window.OrangeFiltersConfig;
  if (!config) { endLoading(); return; }
  const settings = settingsFromConfig(config);
  // ?ignore=true is the shopper's (or the developer's) way to see the theme as it is: no filters and no suggestions.
  // The list of excluded pages is for the filters only: the search box is on every page, the suggestions do not depend on the filters.
  const ignored = window.location.href.includes('ignore=true');
  const filters = settings.on && !ignored && !EXCLUDED_URLS.includes(window.location.href);
  const suggestions = settings.searchSuggestions && !ignored;
  if (filters || suggestions) installErrorReporting();
  if (suggestions) startSuggestions({ config, settings, doc: document, win: window }, { report: reportError });
  if (!filters) { endLoading(); return; }
  const run = () => start(config, settings)
    .catch((error) => reportError(error, { stage: 'start' }))
    .finally(endLoading);
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', run); else run();
}

main();
