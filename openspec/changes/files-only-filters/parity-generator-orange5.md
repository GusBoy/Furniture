<!-- Отчёт собран инструментом FurnitureFilter/GraphqlAdapter/tools/parity-generator.mjs (английский текст ниже — его вывод); пояснения на русском — в конце. -->

# Parity report: generator and adapter, https://orange5.mybigcommerce.com

Generated 2026-11-12T16:44:48.462Z in 5 s. Generator build `20261112164306` (REST Admin API, files of FurnitureFeed); reference: the adapter on Storefront GraphQL. Products are matched by ID.

## Summary

- generator files: 5; compared: 5; errors or not found: 0
- categories with a difference (a field, a facet value, or a product on one side only): **2** of 5
- products in both: 1030; only in the generator: 18; only in the adapter: 0
- field differences by field: none
- generator facet references: 3718; outside ProductsView: 0; pointing at a product without that value: 0
- products whose Category facet names another valid category than the adapter's (accepted, the adapter's own rule is only one of the valid picks): 3

## Not compared on purpose

- `SortOrder`, `TotalSold`: the generator writes the platform's `sort_order` and `total_sold`; the adapter writes ranks from its FEATURED / BEST_SELLING order.
- Image URL: compared by product id and image id, the URL shape differs between REST and GraphQL.
- Empty facets (names without values) are not compared.

## Per category

| category | generator | adapter | common | only generator | only adapter | field differences | status |
|---|---:|---:|---:|---:|---:|---|---|
| /bedroom/bedroom-sets/king | 155 | 155 | 155 | 0 | 0 | none | compared |
| /bedroom/headboards | 14 | 14 | 14 | 0 | 0 | none | compared |
| /dining-room/dining-tables | 31 | 29 | 29 | 2 | 0 | none | compared |
| /home-accents/bedding | 3 | 3 | 3 | 0 | 0 | none | compared |
| /living-room | 845 | 829 | 829 | 16 | 0 | none | compared |

## Examples

- only in the generator (/dining-room/dining-tables): 139500, 139506
- Category facet, another valid category (/living-room, product 138406): adapter=Category=Living Room generator=Category=Chaises
- Category facet, another valid category (/living-room, product 138204): adapter=Category=Living Room generator=Category=Chaises
- Category facet, another valid category (/living-room, product 137824): adapter=Category=Living Room generator=Category=Chaises
- only in the generator (/living-room): 139497, 139499, 139510, 139524, 139528, 139516, 139517, 139519, 139522, 139525

## Условия прогона и разбор (пояснения к отчёту)

**Как получены данные.** Генератор (`FeedJob` над `FeedMapper`) собрал файлы в `LocalFeedStore` из сохранённых ответов REST orange5
(`FurnitureService.Checks/Data/orange5-rest`, снимок 2026-11-12 18:31, 5 категорий и их поддеревья), командой
`FEED_PARITY_OUT=<папка> dotnet run` в `FurnitureService.Checks`. Адаптер в ту же минуту собрал те же категории из Storefront GraphQL orange5
токеном, который магазин и так выдаёт каждой странице (`OrangeFiltersConfig.token`). Настройки магазина — как у файлов, что orange5 публикует сегодня:
фасет `Category` включён, товары подкатегорий в родителя, магазин с именем (значит без фасетов из опций; у адаптера `--options` выключен).

**Итог.** Различий в полях и значениях фасетов на 1030 общих товарах нет. Ссылки фасетов: из 3718 ссылок генератора за конец списка и на другой товар — 0
(у опубликованных сейчас файлов это 13,9% и 26,8%). Расхождения трёх видов, все объяснены и записаны в design.md («Отличия от эталона»):

1. **Товары только у генератора: 18** (`/living-room` 16, `/dining-room/dining-tables` 2). Это видимые товары (`is_visible`), которые не привязаны ни к одному каналу продаж
   (у проверенных товаров `GET /v3/catalog/products/channel-assignments` пуст), поэтому витрина и GraphQL их не отдают. Старые файлы orange5 содержали такие же
   (в сверке адаптера: «только в опубликованном файле: 119»).
2. **Фасет `Category` у 3 товаров `/living-room`** (138406, 138204, 137824): генератор — `Chaises`, адаптер — `Living Room`. Обе — настоящие категории товара; в REST у товара нет привязки к самой `/living-room`,
   а GraphQL её показывает. Принято как допустимый выбор.
3. **`SortOrder` и `TotalSold`** не сравнивались: генератор пишет `sort_order` и `total_sold` из REST, адаптер — ранги порядка выдачи.

Расхождений по ценам (в design.md ожидались из-за прайс-листов групп покупателей) на orange5 нет.
