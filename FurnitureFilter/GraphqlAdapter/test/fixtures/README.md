# Fixtures

Real published data, collected 2026-11-10. Rebuild with `node tools/make-fixtures.mjs` (see the header of that script).

| File | Source | Used for |
|---|---|---|
| `dimensions.json` | `hiltonfurnitureandmattress.com/content/Filter/AllProducts/ProductsViewAll.json` (9292 products, 3671 with `Dimensions`) | 50 distinct `Dimensions` texts (up to 8 per text shape, 14 shapes) with the Width/Height/Depth the generator produced |
| `monthly-price.json` | `bcirents.com/content/Filter/AllProducts/ProductsViewAll.json` (144 products, all with `MonthlyPrice`) | 12 `monthly price` texts with the resulting `SalePrice` / `SalePriceStr` |
| `orange5-products.graphql.json` | Storefront GraphQL on orange5, category `/living-room`, 80 products spread over the category | adapter input |
| `orange5-products.feed.json` | `orange5.mybigcommerce.com/content/OrangeFilters/Category/_living-room.json` (feed `Updated: 10/28/2026`) | what the generator published for the same 80 products |
| `orange5-suggest.sample.json` | built by the C# checks from `orange5-products.feed.json` (`SuggestFileChecks`, `FILTER_WRITE_SUGGEST_SAMPLE=yes` rewrites it): the unpacked light file of the suggestions (`suggest.json.gz`), one product per line | the same file and facet rule on both sides: C# compares its build with it, `storefront-light.test.js` compares the suggestions from it with those from the full products |
| `orange5-living-room.feed.json` | `orange5.mybigcommerce.com/content/OrangeFilters/feeds/20261112174637/living-room.json` (all 829 products of the category, collected 2026-11-24), cut to the fields the search and the sort read (`ID, Name, Sku, BrandName, Category, CategoryUrl, CustomField, SortOrder, SalePrice, TotalSold`) | category keyword search on a real, large category |

Not covered by real data, so written by hand in the tests:

- raw `weight` custom field texts: the feed keeps only the resulting number, not the text;
- products without an image and duplicate SKUs: none exist in the orange5 category (0 of 829).

Notes for whoever compares against these files:

- Hilton and bcirents run an older generator (folder `Filter`, `MinPriceStr`/`MaxPriceStr` filled for products with several variants); orange5 runs the current one, which leaves them `null`.
- `SalePrice` and the size fields are 32-bit floats in the generator, so the feed holds values like `79.9899979`. Compare them with `Math.fround`.
- Image URLs differ in shape (feed: `.../products/<id>/images/<imageId>/<name>.386.513.jpg`, GraphQL: `.../images/stencil/500w/products/<id>/<imageId>/<name>`), so tests compare product id and image id.
- The feed's positional `ProductIds` are unreliable (see proposal.md), so the tests join products by `ID`.
