# FurnitureFeed

Server side of the filters: turns a store's catalog into the files the storefront client reads. The whole picture (data path, file layout,
client behaviour, how to run and check) is in `FurnitureFilter/GraphqlAdapter/README.md`, section "Data path today"; the decisions are in
`openspec/changes/files-only-filters/`.

## What is here and what is not

This library is pure: no network, no database, no `BcApi`. `FurnitureService` supplies the two ends.

| Here (`FurnitureFeed`) | In `FurnitureService/Filter` |
|---|---|
| `ICatalogSource`, `IFeedStore` (the two ends) | `RestCatalogSource` (REST Admin API over `BcApi`, retries, paging) |
| `FeedMapper`: products -> filter data (rules of the adapter), category file, all-products | `WebDavFeedStore` (Digest, retries, folders) |
| `FeedPublisher`: build folder, `index.json` last, cleanup, carried-over files | `FeedJob` (one store), `FeedRunner` (all stores, isolated), `FeedRun` (production wiring) |
| `FeedLayout`: file names, `Signature`, `Format` | `LegacyFeedFiles` (the old client's files) |
| `LocalFeedStore` (a folder: checks, parity run) | |
| `RunReport` (what a run did, saved as JSON in the store's record) | |

## Rules worth knowing

- `ProductIds` of a facet value are positions in `ProductsView` of the same file, assigned after a product is accepted (no picture, no name or a
  repeated SKU drops a product *before* it gets a position).
- A category file holds its own products and those of every category below it **by `parent_id`** (not by the start of the address), each product once;
  `DontLoadProductsFromSubCats` keeps only its own. A parent is not built when any category of its subtree could not be read.
- The generator never writes to the shop. Products without a SKU stay in the files and are named in the report.
- An answer with no categories, or a run in which no category could be read, publishes nothing: the files in place stay.
- Store-specific behaviour is a setting (`SkipCategories`, `DontLoadProductsFromSubCats`, `DontAddCatsToFilter`, `FilterList`, `LegacyFiles`), never a
  check of the store's name.
- Product options (Size, ...) become facets for every store, except a store with a whitelist (`FilterList`), which gets only the listed custom fields.
  (The old generator did it only for a store without a name, so installed stores never had Size.)

## Run and check

```
cd FurnitureService.Checks && dotnet run          # all checks (the database ones need LocalDB, the browser ones live in GraphqlAdapter)
FEED_PARITY_OUT=<folder> dotnet run               # also writes orange5's saved categories as files into <folder> (parity run)
msbuild FurnitureService\FurnitureService.csproj -restore -p:RestorePackagesConfig=true "-p:SolutionDir=<repo>\"   # the service itself
```

Database: run `FilterAppSettingsFeedColumns.sql` (repository root) once before deploying a service that reads the new columns.
