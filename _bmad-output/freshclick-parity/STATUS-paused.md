# FreshClick parity: paused (2026-12-17)

Gus put this work on hold to save tokens. Everything below is on branch feature/freshclick-parity; no PR, nothing deployed.

## Done
- BMad research and architecture: research-competitive-freshclick.md, arch-epic-freshclick-parity.md.
- Wave 1, storefront: rules.json (format 1) loaded by rulesVersion; search redirects, pins, exclusions, hides, one-way synonyms,
  ignored words, empty-result fallback (page or popular products); all shopper texts replaceable by the merchant; facet options
  (order, value sort, match all, single choice, collapsed / collapsed on phones, tooltips, merged values, virtual On Sale / In Stock),
  products per page.
- Wave 1, server (not built: no .NET SDK here): FilterSettings.Rules, MerchantRulesFile (rules.json + version), FilterConfigPublisher
  rulesVersion, checks in FurnitureService.Checks.
- Wave 2, storefront (tested): exact SKU first, hide counts, merchant swatch colours, capitalised value names, facets hidden per
  category path, products excluded from category pages, merchant CSS. Parser also reads popularSearches, links, recentSearches.

## Left
- Wave 2: show search links, popular searches and recent searches in the suggestions box (parsed, not drawn yet); chips "from"/"up to"
  through texts.
- Host wiring (design Q-1): which admin host writes rules.json to WebDAV; admin form for editing rules (until then rules go into
  settings.json by hand).
- Verify: dotnet build + FurnitureService.Checks; npm ci so the 5 MiniSearch test files run (awaiting Gus's yes to install packages).
- Next stage, needs a server: AI search, server-side search, ratings/reviews and metafield data, Filter Builder, webhooks,
  trending / zero-result searches.
- Left to feature/filter-analytics: owner analytics tab, analytics items A-01..A-08, the shared cross-client CRM.
