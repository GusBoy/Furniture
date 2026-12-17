# FreshClick parity: status (2026-12-17, 23:59)

Paused at 21:10, resumed by Gus at 23:45. Everything is on branch feature/freshclick-parity; no PR, nothing deployed.

## Done
- BMad research and architecture: research-competitive-freshclick.md, arch-epic-freshclick-parity.md (with the next stage that needs a server).
- Wave 1, storefront: rules.json (format 1) loaded by rulesVersion; search redirects, pins, exclusions, hides, one-way synonyms, ignored
  words, empty-result fallback; every shopper text replaceable; facet options (order, value sort, match all, single choice, collapsed /
  collapsed on phones, tooltips, merged values, virtual On Sale / In Stock), products per page.
- Wave 1, server (not built here: no .NET SDK in this container): FilterSettings.Rules, MerchantRulesFile (rules.json + version),
  FilterConfigPublisher rulesVersion, checks in FurnitureService.Checks.
- Wave 2, storefront (tested): exact SKU first, hide counts, merchant swatch colours, capitalised value names, facets hidden per category
  path, products excluded from category pages, merchant CSS, merchant links in suggestions, popular searches and the shopper's recent
  searches in an empty search field, range chip wording through texts.

## Tests
- Storefront: 190 pass. 5 files (category-search, light, search, suggest, suggestions) need the minisearch package, not installed here
  (npm ci waits for Gus's yes); the suggestions panel tests for the new links sit in storefront-suggestions.test.js.

## Left
- Host wiring (Q-1): which admin host writes rules.json to WebDAV, and the rules form in FilterApp.Web. Until then rules go into
  settings.json by hand. The filter-only .NET 10 port (Filters.slnx) is not on a pushed branch yet; wire there once it is.
- Verify: dotnet build + FurnitureService.Checks; npm ci for the MiniSearch test files.
- Next stage, needs a server: see arch doc, "Следующий этап: нужен свой сервер".
- Left to feature/filter-analytics: owner analytics tab, A-01..A-08, the shared cross-client CRM.
