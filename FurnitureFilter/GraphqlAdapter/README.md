# GraphQL adapter

Builds the files the live filter client (`FurnitureFilter/Scripts/live/filterOrangeAppCat5.js`) reads, from
BigCommerce Storefront GraphQL instead of the generator's REST crawl and WebDAV upload:

| Client reads | Built by |
|---|---|
| `Category/<slug>.json` | `buildCategory` (via `client.loadCategory`) |
| `AllProducts/ProductsViewAll.json` | `buildProductsViewAll` |
| `AllProducts/stats.json` | `buildStats` |

No dependencies, plain ES modules, runs in Node 20+ and in a browser. Nothing here is wired into the stores yet.

```
npm test                                         # unit tests, real data as fixtures
node tools/parity.mjs --store <url> --token-file <file> [--category /path] [--out report.md]
node tools/make-fixtures.mjs                     # refresh test/fixtures from live data
npm run bundle                                   # dist/adapter.bundle.js, one file for the browser console
```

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

The storefront token comes from `settings.json` (`StorefrontToken`), which the daily run keeps fresh
(`FurnitureService/Filter/StorefrontTokenService.cs`).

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
| `test/fixtures/` | real data, see its README |
