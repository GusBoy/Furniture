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

## Tests (2026-12-17, 23:55, .NET SDK 10.0.116 from the Ubuntu archive, minisearch from the lockfile)
- Storefront and adapter JS: 507 pass, 0 fail (node --test "test/**/*.test.js"); the 5 MiniSearch files now run and pass.
- FurnitureService.Checks (net10.0): ALL PASSED, 327 checks, including the 16 rules checks; live checks skipped (no env vars).
- FilterApp.slnx and FurnitureWorker.slnx build. FilterApp.Specs 12, FilterApp.Tests 95, FurnitureWorker.Specs 14 pass;
  FurnitureWorker.Tests 170 pass (one timing test, WorkerOrchestratorTests start jobs, timed out once on a cold run and passed on two
  reruns; it is the port's, not touched here).
- The xUnit v3 test projects don't run with plain `dotnet test` on SDK 10 (VSTest is refused); run them with `dotnet run --project <test project>`
  or opt in to the new dotnet test experience in global.json.

## Left
- Host wiring (Q-1): which admin host writes rules.json to WebDAV, and the rules form in FilterApp.Web. Until then rules go into
  settings.json by hand. The filter-only .NET 10 port (Filters.slnx) is not on a pushed branch yet; wire there once it is.
- Next stage, needs a server: see arch doc, "Следующий этап: нужен свой сервер".
- Left to feature/filter-analytics: owner analytics tab, A-01..A-08, the shared cross-client CRM.
