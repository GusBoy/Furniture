# GraphQL adapter

> **Status (change `files-only-filters`).** The storefront client (`Scripts/storefront`, built by `npm run storefront`) no longer talks to
> Storefront GraphQL and needs no token: it reads the files the server generator publishes. This adapter stays in the repository as the
> **reference of the transformation rules** (`fillProduct`, `dimensions`, `category`, `all-products`), which the server generator
> (`FurnitureFeed`) ports and is compared with (`tools/parity-generator.mjs`), and as a GraphQL client for those comparisons.
> What the client still takes from here: `feedfile.js` (file names), `address.js` (page addresses), `cache.js` (IndexedDB).

## Data path today

```
REST Admin API  ->  FeedJob (FurnitureService)  ->  WebDAV  content/OrangeFilters/feeds/  ->  storefront client
 (app token)         RestCatalogSource                         index.json                      loadFeeds (feeds.js)
                     FeedMapper (FurnitureFeed)                <build>/<category>.json
                     FeedPublisher, RunReport                  <build>/all-products.json
```

**Files** (written under the store's WebDAV folder `.../content/OrangeFilters/`; the page reads them at `/content/OrangeFilters/feeds/`):

| File | Content |
|---|---|
| `feeds/index.json` | `{ format, generatedAt, build, signature, categories: [{ path, file, products }] }`, written **last** |
| `feeds/<build>/<file>.json` | `{ format, generatedAt, signature, category, feed }`, one per category page with products; `<file>` is `feedFileName(address)` (`/Bedroom/Beds/` -> `bedroom__beds.json`) |
| `feeds/<build>/all-products.json` | `{ format, generatedAt, signature, products }`, every visible product once, for the search page |

A run writes a new `<build>` folder, then `index.json`, then removes folders older than the previous build, so a run that breaks halfway
leaves the client on the previous build. A category that could not be collected keeps its previous file (`"stale": true` in the index).
For a store with `LegacyFiles` the old client's files are written as well (`Category/<address with _>.json`, `AllProducts/ProductsViewAll.json`,
`stats.json`, and `settings.json` on the first build only), from the same data.

**Client:** reads `index.json` (never from the browser cache), then the one file of the page (cached in IndexedDB per build, so a
return visit loads nothing); the search page filters `all-products.json` by name, category address, brand and SKU. No file, a file in
another format, or no answer in 4 seconds: the filters do not start and the theme's page stays. Old files are used whatever their age;
the age is in `window.OrangeFiltersResult.ageHours`. The page config is `window.OrangeFiltersConfig = { On, hiddenFacets, ranges,
sorting, feedsUrl, version }`, no token (`FilterConfigPublisher`).

**Running the generator:** `FeedRun.Start()` from the service's timer (`Orange5FilterAPI` in `app.config`, a time of day; empty = no scheduled
run) and from `GET api/Work/RunFilter/<storeId>` (a store's own login; status: `StatusFilter`). One store after another, each in its own
`try`. Per store the record gets `CurrentStatus`, `LastRunReport` (JSON: time, build, files, products, categories skipped or not collected,
products without SKU, error) and `LastSync`, which moves only after a run that published everything. The generator never writes to the shop;
products without a SKU are only reported. The per-store switches `SkipCategories` and `LegacyFiles` are set by an administrator in the database
(`FilterAppSettingsFeedColumns.sql` adds the columns; run it before deploying). The service reads the shop through REST only.

**Checks:** `npm test` here (loader, search, bundle without GraphQL and token, the adapter's own tests);
`dotnet run` in `FurnitureService.Checks` (mapper, REST source over a local stub, publisher, WebDAV store with Digest, jobs, database, config tag);
`node tools/parity-generator.mjs` (generator against this adapter on a live store; the generator's files come from
`FEED_PARITY_OUT=<folder> dotnet run` in `FurnitureService.Checks`); `node tools/browser-check-feeds.mjs` (headless Chrome on a live store with
the generator's files put in place of the store's own, see its header). Reports for orange5 are in
`openspec/changes/files-only-filters/` (`parity-generator-orange5.md`, `browser-check-orange5.md`).

Builds, from BigCommerce Storefront GraphQL, the files the old filter client (`FurnitureFilter/Scripts/live/filterOrangeAppCat5.js`) reads (the reference
for the server generator, which does the same from the REST Admin API and uploads to WebDAV):

| Client reads | Built by |
|---|---|
| `Category/<slug>.json` | `buildCategory` (via `client.loadCategory`) |
| `AllProducts/ProductsViewAll.json` | `buildProductsViewAll` |
| `AllProducts/stats.json` | `buildStats` |

Plain ES modules, runs in Node 20+ and in a browser. The storefront client does not use the GraphQL part. One dependency, `minisearch`
(exact version, MIT), and only for the storefront client's search page: run `npm ci` before `npm run storefront`.

```
npm test                                         # unit tests, real data as fixtures
node tools/parity.mjs --store <url> --token-file <file> [--category /path] [--out report.md]
node tools/make-fixtures.mjs                     # refresh test/fixtures from live data
npm run bundle                                   # dist/adapter.bundle.js, one file for the browser console
npm run storefront [-- 1.5.0]                    # dist/orange-filters-<version>.js: the storefront client (reads published files)
npm run console                                  # dist/console.js and dist/console-check.js (paste into a store page)
node tools/mock-store/server.mjs [port]          # local stand-in store (GraphQL, Script Manager, a bare page)
node tools/parity-generator.mjs --store <url> --token-file <file> --feeds <folder>   # server generator against this adapter
node tools/browser-check-feeds.mjs --store <url> --feeds <folder> --client dist/orange-filters-1.5.0.js   # live page with the generator's files
                                                 #   [--shots <folder>] [--mobile]: screenshots, phone emulation
```

`npm run storefront` builds the one file a store loads through its `OrangeFilter` tag: esbuild bundles the storefront
client `FurnitureFilter/Scripts/storefront/src/main.js` (no GraphQL, no token: `test/storefront-bundle.test.js` checks it). It prints the file
name, version and size and fails when the result does not parse. The version comes from `package.json` unless one is
given (`1.4.0` is the first version without GraphQL, `1.5.0` is the first with the refreshed panel, `1.6.0` the first with the word search).

The panel (change `filters-ui-refresh`, client `1.5.0`) is drawn and styled by the client alone; the store's `filterApp2.css` needs no change
(`view/style.js` ships the rules, all scoped under `#filterDiv` / `#activeFilters` / `#search-results-heading`):

- compact facets: upper-case heading with a collapse arrow, the count of a value as a badge;
- a facet with more than ten values gets a "Refine Search..." box and a scrolling list instead of the "Show More" window (that window remains only
  beyond 200 values); the typed text is kept in `view/facets.js` and survives the redraw after each selection;
- chips for every selected value and range above the grid (inside the drawer on a phone) with "Clear all": `engine/chips.js` + `view/chips.js`;
- Color values the name of which is a known color (`view/swatch.js`: furniture names, CSS names, `A/B` as a two-colour circle) are circles, an unknown
  one (`Two-tone`) stays a checkbox row; a Size facet of short values is a row of buttons. All of them are the same `input[data-facet]`;
- order of values (`engine/order.js`): sizes XXS..XXXL by size, everything else natural and case-insensitive (`2 in` before `10 in`), Category by its
  digit prefix. Sets of products and counts are unchanged (checked on 122 orange5 files, 4736 selections).

Tests: `test/storefront-panel.test.js` (order, colours, chips), `test/storefront-facet-markup.test.js` (the markup as a string, scoped CSS).

The search page (change `storefront-fuzzy-search`, client `1.6.0`) picks and orders products itself, in `Scripts/storefront/src/search/`:

- words in any order; the last word also matches word beginnings (`gray nightst`), earlier words only whole words (`red` does not find
  `Redwood`); typos forgiven in product names, one from 4 letters (`sofs`), two from 8, none below 4; the SKU only whole or by its beginning;
- indexed: name and SKU (weight 3), brand (2), category and the facet values (1), so `gray sofa` finds a sofa that is Gray only in Color;
- all words first; when no product has every word, products with any word and the note "Showing partial matches" under the heading;
- the sort "Relevance" (best match first) is offered only there and is its default; the other sorts and every filter work on the results;
- merchant synonyms (`window.OrangeFiltersConfig.synonyms`, the "Search synonyms" field of the app settings, one group per line) widen a word
  to its group; a config without them is a search without synonyms;
- one GA4 `search` event per page (`search_term`, `results_count` before filters) in `window.dataLayer`, and through `gtag` when the page has it;
- the index is built in the browser from `all-products.json` with MiniSearch (bundled, about +32 KB) and kept in IndexedDB per build;
- if the new search fails, the old whole-phrase search picks the products (`OrangeFiltersResult.searchFallback`) and the error is logged.
  `OrangeFiltersResult` also has `searchMs`, `searchPartial` and `searchIndexFromCache`.

Weights and typo thresholds are constants in `config.js`. `node tools/search-compare.mjs <all-products.json> <queries.txt>` compares the old and the
new search on a real file (report for orange5: `openspec/changes/storefront-fuzzy-search/search-compare-orange5.md`).
Tests: `test/storefront-search.test.js`.

The client is split by job: `engine/` is pure logic (facet counts, ranges, sort, paging; tested in
`test/storefront-engine.test.js`), `view/` only touches the DOM, `urlstate.js` keeps the filter state in the address
bar, `app.js` holds the state and one `render()`, `feeds.js` loads the files, `main.js` reads `window.OrangeFiltersConfig` and calls `loadFeeds`.
It replaces the old copy of `filterOrangeAppCat5.js` (which stays in `Scripts/live/` for reference; rollback is to the previous version of this client).

`tools/live-check.js` (inside `dist/console-check.js`) is a read-only check of the new module on a real store page:
category lookup, product count, cold build and return visit, comparison with the published feed, search.

`tools/live-probe.js` runs the unchanged live client on adapter output in the DevTools console of a store page
(steps are in its header). Run in Chrome on orange5: the client drew the same filters and results as with the
published feed.

On Windows with Git Bash run `MSYS_NO_PATHCONV=1 node tools/parity.mjs --category /bedroom ...`, otherwise the
shell rewrites `/bedroom` into a Windows path.

## Use

```js
import { createClient } from './src/client.js';
import { buildProductsViewAll, buildStats } from './src/all-products.js';

// On a storefront '/graphql' is the same origin; elsewhere pass the absolute URL.
const client = createClient({ endpoint: 'https://shop.example.com/graphql', token });

const tree = await client.loadCategoryTree();               // [{ id, name, path, productCount }]
const feeds = [];
for (const category of tree.filter((c) => c.productCount > 0)) {
  const result = await client.loadCategory(category, {
    filterList: [],                // store whitelist of custom field names, [] = all
    includeOptions: true,          // product options become facets
    dontAddCatsToFilter: false,
    dontLoadProductsFromSubCats: false,
  });
  if (result.tooLarge) continue;   // see "Limits"
  feeds.push(result.feed);         // result.warnings lists products whose lists hit the 50-item limit
}
const all = buildProductsViewAll(feeds);
```

The storefront token (for this adapter's own comparisons only; the client needs none) can be read from the config the store's pages carry.

## Limits found on a live store

- **50 items per list**, nested lists included (`first: 100` is rejected). A category is paged with cursors.
- **Query complexity 10000**: the category tree is fetched three levels per request and deeper branches by
  `rootEntityId`; the full product query fits at 50 per page.
- **Speed**: one listing is paged strictly one page after another, about 0.9 s per 50 products. With
  `loadCategory(..., { parallel: true })` a category above two pages is split into price ranges loaded at the same
  time (ranges holding more than 150 products are split in four; the result is checked against the category total and
  falls back to the plain listing if anything is missing). On orange5, inside a real page: `/living-room` (829) in
  1.6 s instead of ~17 s, `/bedroom` (588) in 1.9 s; same products as the plain listing in 13 of 13 big categories.
  The FEATURED order is then kept only inside each range. Categories above `maxProducts` (default 500) are not
  downloaded unless the limit is raised: `loadCategory` returns `{ tooLarge: true, productCount }`.
- The platform has no `sort_order`, `total_sold`, inventory levels or `is_featured`. `SortOrder` and `TotalSold` are
  ranks taken from the platform's FEATURED and BEST_SELLING order (one extra ids-only pass); the others are omitted
  because the client never reads them.

## What matches the generator and what does not

("The generator" here is the old `FilterBuilder`. The new server generator `FurnitureFeed` follows this adapter's rules; its differences from the adapter are in
`openspec/changes/files-only-filters/design.md`, section "Отличия от эталона".)

Everything the client reads matches on orange5 (4261 products in 120 categories, no differences in fields or facets,
see `openspec/changes/storefront-graphql-adapter/parity-orange5.md`). Differences on purpose are listed in that
change's `design.md`, section "Parity results". The main ones:

- `ProductIds` are positions in `ProductsView`, assigned after a product is accepted. The published feeds have
  13.9% references past the end and 26.8% pointing at another product; this output has none.
- `Category` facet of a product in several categories, `SortOrder`/`TotalSold`, empty SKUs, unparsable `weight` and
  `monthly price`: deterministic rules instead of the generator's accidents.
- The generator's `fillProduct`/`setDimensions` quirks that decide real values (`Width` text parsing, `*Str` fields
  formatted before the overrides, whitelist also hiding `Dimensions`) are reproduced on purpose.

## Layout

| Path | |
|---|---|
| `src/format.js` | C#-compatible number formatting and parsing |
| `src/dimensions.js` | port of `setDimensions` |
| `src/fillProduct.js` | port of `fillProduct`: GraphQL product -> feed product |
| `src/category.js` | `buildCategory`: facets, positions, SKU dedup, subcategory name |
| `src/ranks.js` | ranks from platform order |
| `src/all-products.js` | `ProductsViewAll`, `stats.json` |
| `src/query.js`, `src/client.js` | queries, paging, limits, errors (never a partial category) |
| `src/parity.js`, `tools/parity.mjs` | comparison with published feeds |
| `tools/parity-generator.mjs` | comparison of the server generator's files with this adapter |
| `tools/browser-check-feeds.mjs` | the new client on a live page with the generator's files put in place |
| `src/address.js`, `src/feedfile.js`, `src/cache.js` | page addresses, file names, IndexedDB cache: used by the storefront client |
| `test/fixtures/` | real data, see its README |
