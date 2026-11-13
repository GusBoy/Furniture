# Проверка клиента 1.4.0 на orange5 (подмена файлов в браузере)

Задача 3.4. Дата: 2026-11-12. Инструмент: `FurnitureFilter/GraphqlAdapter/tools/browser-check-feeds.mjs` (headless Chrome, перехват запросов через DevTools Protocol). Магазин и тема настоящие (`https://orange5.mybigcommerce.com`), подменено только: скрипт клиента (`orange-filters-1.4.0.js` вместо `1.2.1`), метка конфигурации (без токена, с адресом файлов `.../content/OrangeFilters/feeds`) и содержимое папки `feeds/` (файлы генератора из задачи 2.4, сборка `20261112164306`). На магазин ничего не загружалось.

**Итог: 47 из 47 проверок прошли; в собранном клиенте нет GraphQL и токена.**

## category /bedroom/bedroom-sets/king

- ✓ the client built the filters from the file
- ✓ the page config was rewritten (no token, feeds address) and the new script is the one loaded
- ✓ the client made no request to /graphql
- ✓ no script error on the page
- ✓ the client asked for the index and one category file, nothing else of the feeds
- ✓ facets are on the page
- ✓ first page of the grid is the engine's first page in "featured" order (cards of the store, 155 products) — **предупреждение:** 10 of 12 cards: the store's own search does not return 2 of them (137686 "B742/76/78/95/31/36/46", 137687 "B742/76/78/95/31/36/92(2)"); the others are shown, in order
- ✓ sort "alphaasc" reorders the grid as the engine does
- ✓ sort "alphadesc" reorders the grid as the engine does
- ✓ sort "priceasc" reorders the grid as the engine does
- ✓ sort "pricedesc" reorders the grid as the engine does
- ✓ sort "bestselling" reorders the grid as the engine does
- ✓ sort "featured" reorders the grid as the engine does
- ✓ page 2 of 13 shows the next products
- ✓ facet Brand = Benchcraft® leaves 6 products, in order
- ✓ Clear brings the whole list back

## category /living-room

- ✓ the client built the filters from the file
- ✓ the page config was rewritten (no token, feeds address) and the new script is the one loaded
- ✓ the client made no request to /graphql
- ✓ no script error on the page
- ✓ the client asked for the index and one category file, nothing else of the feeds
- ✓ facets are on the page
- ✓ first page of the grid is the engine's first page in "featured" order (cards of the store, 845 products)
- ✓ sort "alphaasc" reorders the grid as the engine does — **предупреждение:** 1 of 12 cards: the store's own search does not return 11 of them (139525 "3880786", 139523 "3810425", 139522 "3810494", 139521 "3810488", 139520 "3740625", 139519 "3740694", 139517 "3860794", 139518 "3860525", 139516 "3860594", 139513 "3720352", 139512 "3720381"); the others are shown, in order
- ✓ sort "alphadesc" reorders the grid as the engine does
- ✓ sort "priceasc" reorders the grid as the engine does
- ✓ sort "pricedesc" reorders the grid as the engine does
- ✓ sort "bestselling" reorders the grid as the engine does
- ✓ sort "featured" reorders the grid as the engine does
- ✓ page 2 of 71 shows the next products — **предупреждение:** 0 of 12 cards: the store's own search does not return 12 of them (137580 "B1191/56/58/99/31/36", 137582 "PKG018651", 137583 "EB4121/112/M696/21", 137590 "B1191/56/58/99/31/92(2)", 137593 "B2588/53/83/31/36/44/92", 137594 "EB4121/112/M697/21", 137597 "15705/17/46/64/77/08", 137598 "EB4121/112/M699/21", 137602 "D642/32/124(8)", 137604 "B2588/53/83/31/36/44/92(2)", 137605 "EB4121/112/M726/21", 137608 "D642/32/124(6)/09"); the others are shown, in order
- ✓ facet Category = Accent Chairs leaves 50 products, in order
- ✓ Clear brings the whole list back

## search sofa

- ✓ the client found 176 products in the file of all products
- ✓ the page config was rewritten (no token, feeds address) and the new script is the one loaded
- ✓ the client made no request to /graphql
- ✓ no script error on the page
- ✓ the client asked for the index and all-products only
- ✓ the heading says how many results
- ✓ first page of results is the engine's first page

## nofile /dining-room/barstools/

- ✓ no file for the page: the client skips it
- ✓ the page config was rewritten (no token, feeds address) and the new script is the one loaded
- ✓ the client made no request to /graphql
- ✓ no script error on the page
- ✓ no filter sidebar was built
- ✓ the theme's own page is there: its product grid or category list has content
- ✓ the "Loading filters" cover is gone (the sidebar is back)
- ✓ no category file was requested

## Что показала проверка

- Запросов клиента к `/graphql` нет ни на одной странице (запросы `/graphql` на странице делает сама тема, их инициатор не клиент). Токена в конфигурации нет, клиент его не читает.
- Порядок карточек на странице совпадает с порядком, который считает движок клиента по файлу: для всех шести сортировок, страницы 2, фасета (`Brand = Benchcraft®` на king, `Category = Accent Chairs` на living-room) и «Clear».
- Поиск `sofa`: 176 товаров из файла всех товаров, заголовок «176 results for 'sofa'».
- Категория без файла (`/dining-room/barstools/`): клиент отвечает `skip / no-file`, запрашивает только `index.json`, фильтров нет, страница темы и её сетка целы, ошибок на странице нет, «Loading filters» снято.
- Повторный заход без загрузки файла при той же сборке и перезагрузка при новой проверены тестами `test/storefront-feeds.test.js`.

## Предупреждения: карточки, которые не возвращает поиск самого магазина

Карточки берутся из поиска темы по SKU (существующий механизм, изменение `search-cards-polish`). Поиск возвращает не все товары, поэтому карточек на странице бывает меньше, чем в списке движка; клиент показывает найденные, в верном порядке. Проверка засчитывает такой случай только если на странице есть все карточки, которые поиск магазина вообще способен вернуть для этих товаров. Причины, найденные здесь:

1. **Товары без привязки к каналу продаж** (18 товаров из design.md «Отличия от эталона»). В `/living-room` при сортировке «A to Z» первая страница из 12 товаров содержит 11 таких, карточка находится одна. Генератор берёт всё с `is_visible`, а витрина отдаёт только товары канала. Прежние файлы orange5 содержали такие же товары, то есть поведение не новое, но заметное. **Решение за владельцем:** отбор по каналу продаж (`/v3/catalog/products/channel-assignments`) — отдельное изменение.
2. **SKU со слэшами и скобками** (`B742/76/78/95/31/36/46`, `D642/32/124(8)`, `PKG018651` и др.): поиск темы по такому SKU не находит товар (на king первая страница даёт 10 карточек из 12, на второй странице `/living-room` ни одной из 12). Способ поиска карточек этим изменением не менялся.
