# Parity report: https://orange5.mybigcommerce.com

Generated 2026-11-10T17:32:37.475Z in 190 s. Products are matched by ID.

## Summary

- categories with products: 126; compared: 120; skipped (too large): 2; no published feed: 4; errors: 0
- categories with field or facet differences on common products: **0** of 120
- products in both: 4261; only in the published feed: 119; only in GraphQL: 4
- field differences by field: none

## Feed defects (not adapter differences)

- published facet references: 23749; outside ProductsView: 3297 (13.9%); pointing at a product without that value: 6360 (26.8%)
- categories whose published feed has at least one such reference: 104 of 120
- feeds older than 48 h: 120 of 120 (oldest published 10/28/2026 7:26:37 AM)

- products whose Category facet names another valid category than the published one: 43 (accepted, see below)

## Not compared on purpose

- `SortOrder`, `TotalSold`: the platform has no such fields; the adapter writes ranks from its FEATURED / BEST_SELLING order.
- Image URL: compared by product id and image id, the URL shape differs between REST and GraphQL.
- Empty facets (names without values) are not compared; the generator writes a facet name for every custom field of every category.
- `Category` facet of a product that sits in several categories of the subtree: the published feeds pick one of them inconsistently (the same pair of candidates gives King for one product and Cal King for the next); a pick that is another real category of the product is counted as accepted, not as a difference.

## Skipped and failed

| category | products | status | reason |
|---|---:|---|---|
| /bedroom | 662 | skipped | over 500 products stays on feeds |
|  | 3 | no-feed | no published feed for this category |
|  | 1 | no-feed | no published feed for this category |
|  | 3 | no-feed | no published feed for this category |
| /living-room | 853 | skipped | over 500 products stays on feeds |
|  | 3 | no-feed | no published feed for this category |
