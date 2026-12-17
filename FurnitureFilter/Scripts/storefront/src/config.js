// Constants and the page settings (window.OrangeFiltersConfig, written by the Script Manager tag).

export const PAGE_SIZE = 12;
/** A facet with more values than this shows them as a scrolling list (the search box comes with any facet that has text values). */
export const FACET_SCROLL_MIN = 10;
/** Values drawn in a facet; the rest are reached through "Show More". */
export const FACET_VISIBLE_LIMIT = 200;
export const DEFAULT_SORT = 'featured';
/** Where the generator publishes its files; used when the page config (an older one) does not say. */
export const DEFAULT_FEEDS_URL = '/content/OrangeFilters/feeds';
export const ERROR_LOG_URL = 'https://bigapp.orange5.com/Home/LogFiltersError';
export const THEME_CSS_PATH = '/content/OrangeFilters/css/filterApp2.css';
export const ASSETS_PATH = '/content/OrangeFilters/img';

/** Product custom fields that are not facets (dimensions have their own range blocks). */
export const NON_FACET_FIELDS = new Set(['Dimensions', 'Dimesnions', 'Weight']);

/** Pages where the filters never run. */
export const EXCLUDED_URLS = ['https://shop.therainbowserpent.org/'];

/** Range blocks: `field` is the numeric product field, `textField` its display string. */
export const RANGES = [
  { name: 'price', label: 'Price', field: 'SalePrice', textField: 'SalePriceStr', prefix: '$' },
  { name: 'width', label: 'Width', field: 'Width', textField: 'WidthStr', prefix: '' },
  { name: 'height', label: 'Height', field: 'Height', textField: 'HeightStr', prefix: '' },
  { name: 'depth', label: 'Depth', field: 'Depth', textField: 'DepthStr', prefix: '' },
  { name: 'weight', label: 'Weight', field: 'Weight', textField: 'WeightStr', prefix: '' },
];

export const SORTS = [
  { value: 'bestselling', title: 'Best Selling' },
  { value: 'featured', title: 'Featured Items' },
  { value: 'alphaasc', title: 'A to Z' },
  { value: 'alphadesc', title: 'Z to A' },
  { value: 'priceasc', title: 'Price: Ascending' },
  { value: 'pricedesc', title: 'Price: Descending' },
];

/** The search page's own sort and its default: the order of the search (best match first). Never offered on a category page. */
export const RELEVANCE = 'relevance';
const RELEVANCE_SORT = { value: RELEVANCE, title: 'Relevance' };

/** Sorts offered on a page: the theme's, and on the search page "Relevance" first. */
export const sortsFor = (search) => (search ? [RELEVANCE_SORT, ...SORTS] : SORTS);

// ---- search page (src/search). Tuned on real queries: change here, not in the search code.

/** Weight of a match per indexed field: name and SKU above brand, brand above category and facet values. */
export const SEARCH_BOOST = { name: 3, sku: 3, brand: 2, category: 1, facets: 1 };
/** A word of the query forgives one typo in a product name from this length on, two typos from SEARCH_FUZZY_TWO on. */
export const SEARCH_FUZZY_ONE = 4;
export const SEARCH_FUZZY_TWO = 8;
/**
 * Words of the query that take no part in the search (spec storefront-search-stop-words): `chair for bedroom` is `chair bedroom`.
 * Whole words only (`ford`, `theater` are not stop words); a query made of nothing else keeps its words.
 */
export const STOP_WORDS = new Set(['a', 'an', 'and', 'the', 'for', 'with', 'of', 'in', 'on', 'to', 'by', 'or', '&']);
/** The keyword box of a category page waits this long after the last keystroke before it narrows the products. */
export const KEYWORD_DELAY_MS = 150;
/** The search phrase sent to the store analytics is cut to this length. */
export const SEARCH_TERM_MAX = 100;
/**
 * Also send the search through `gtag` when the page has it (off if the store already reports searches itself).
 * Checked on orange5 (search-compare-orange5.md, task 4.2): no GA there at all, nobody sends `search`, so on.
 */
export const SEND_GTAG = true;

/**
 * Synonym groups from the page config: kept only when the value is an array of arrays of strings, anything else means
 * "no synonyms". Words are trimmed and lower-cased, groups of fewer than two distinct words are dropped.
 * @returns {string[][]}
 */
export function synonymsFromConfig(value) {
  if (!Array.isArray(value) || !value.every((g) => Array.isArray(g) && g.every((w) => typeof w === 'string'))) return [];
  return value
    .map((group) => [...new Set(group.map((w) => w.trim().toLowerCase().replace(/\s+/g, ' ')).filter(Boolean))])
    .filter((group) => group.length >= 2);
}

const OUT_OF_STOCK_MODES = new Set(['end', 'hide', 'off']);
export const DEFAULT_OUT_OF_STOCK_LABEL = 'Out of stock';
const OUT_OF_STOCK_LABEL_MAX = 40;

/** A non-blank string, cut to 40 characters; anything else (missing, not a string, blank) falls back to the default label. */
function outOfStockLabelFromConfig(value) {
  if (typeof value !== 'string' || !value.trim()) return DEFAULT_OUT_OF_STOCK_LABEL;
  return value.slice(0, OUT_OF_STOCK_LABEL_MAX);
}

/**
 * @returns {{ on: boolean, sort: string, hiddenFacets: Set<string>, tickedRanges: Set<string>, synonyms: string[][], categorySearch: boolean,
 *   searchSuggestions: boolean, loadMore: boolean, outOfStock: 'end'|'hide'|'off', outOfStockLabel: string }}
 * Only the ranges ticked in the app settings are shown; a facet is hidden only when the merchant unticked it.
 */
export function settingsFromConfig(cfg) {
  const sort = SORTS.some((s) => s.value === cfg.sorting) ? cfg.sorting : DEFAULT_SORT;
  return {
    on: cfg.On === true,
    sort,
    hiddenFacets: new Set(cfg.hiddenFacets || []),
    tickedRanges: new Set((cfg.ranges || []).map((r) => String(r).trim().toLowerCase())),
    synonyms: synonymsFromConfig(cfg.synonyms),
    // the keyword box of a category page is on unless the config says `false` (nothing else, so a stray "false" string keeps it on)
    categorySearch: cfg.categorySearch !== false,
    // suggestions under the theme's search box: off unless the config says `true` (switched on store by store, spec storefront-search-suggestions)
    searchSuggestions: cfg.searchSuggestions === true,
    // "Load more" instead of page numbers: off unless the config says `true` (spec storefront-product-grid)
    loadMore: cfg.loadMore === true,
    // out-of-stock products: `end` (default) moves them after the rest, `hide` drops them, `off` leaves them as they are
    outOfStock: OUT_OF_STOCK_MODES.has(cfg.outOfStock) ? cfg.outOfStock : 'end',
    outOfStockLabel: outOfStockLabelFromConfig(cfg.outOfStockLabel),
  };
}

// ---- filter analytics (src/track, spec filter-analytics). No address is built into the code: without `endpoint` nothing is sent.
const ANALYTICS_MODES = new Set(['off', 'counts', 'full']);

/**
 * The `analytics` block of the page config: `mode` (off | counts | full), `key` (the store's ingest key), `endpoint` (https address of
 * the ingest) and `sample` (share of sessions collected, 0..1). Anything unexpected turns collection off rather than guessing.
 * @returns {{ mode: 'off'|'counts'|'full', key: string, endpoint: string, sample: number }}
 */
export function analyticsFromConfig(cfg) {
  const a = cfg && typeof cfg.analytics === 'object' && cfg.analytics ? cfg.analytics : {};
  const key = typeof a.key === 'string' ? a.key.trim() : '';
  const endpoint = typeof a.endpoint === 'string' && /^https:\/\/[^\s/]+\//.test(a.endpoint) ? a.endpoint : '';
  const sample = typeof a.sample === 'number' && a.sample >= 0 && a.sample <= 1 ? a.sample : 1;
  const mode = ANALYTICS_MODES.has(a.mode) && key && endpoint ? a.mode : 'off';
  return { mode, key, endpoint, sample };
}
