# orange5 REST answers (check data)

Collected 2026-11-12 from the REST Admin API of orange5 (read-only GET requests), for `FeedMapper` and the parity run
(`openspec/changes/files-only-filters`, tasks 1.4, 1.5, 2.4).

| File | What it is |
|---|---|
| `categories.json` | every visible category: `id`, `parent_id` (0 = top level), `name`, `is_visible`, `custom_url`, `sort_order` |
| `brands.json` | every brand: `id`, `name`, `custom_url` |
| `products.json` | `targets` (the five category addresses) and `products`: category id -> the visible products attached directly to that category, for each target and every category below it (50 categories, 1072 rows) |

Targets: `/bedroom/bedroom-sets/king` (155 products, a leaf), `/living-room` (the biggest: 208 direct, 18 subcategories),
`/dining-room/dining-tables` (parent with two subcategories), `/bedroom/headboards` (few own products, four subcategories, one named King),
`/home-accents/bedding` (two own products, one subcategory named King, as under bedrooms).

Rows are the platform's answer to `GET /v3/catalog/products?include=options,custom_fields,images&is_visible=true&categories:in=<id>`
(the request `RestCatalogSource` makes), with what the generator never reads removed to keep the file small:
description and SEO texts, variants, cost and map prices, dates, and every image except the thumbnail and the first by order
(with only `id`, `is_thumbnail`, `sort_order`, `url_standard`).

No tokens, no WebDAV addresses or logins (checked by `FurnitureService.Checks`). Image addresses contain the store's public CDN folder.
Refresh with `refresh.mjs` (same folder; read-only requests, the token comes from the store's XML in the repository and is not saved).
