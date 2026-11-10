# Spec Delta

## Purpose

Адаптер превращает ответы Storefront GraphQL в формат фида категории и `ProductsViewAll`, который читает живой клиент фильтров, и позволяет проверить совпадение с реальными фидами до любого переключения витрин.

## ADDED Requirements

### Requirement: Feed-compatible category output
Адаптер SHALL принимать товары категории из Storefront GraphQL и возвращать объект с теми же полями верхнего уровня и теми же именами полей товара, что и фид категории: `CategoryName`, `CategoryUrl`, `CustomFilds[].CastomFields[].ProductIds`, `ProductsView[]`.

#### Scenario: Output is readable by the live client
- **WHEN** результат адаптера сериализован в JSON и подан живому клиенту как содержимое `Category/<slug>.json`
- **THEN** клиент строит фильтры и сетку без ошибок и без изменения клиентского кода

#### Scenario: Legacy containers are present and empty
- **WHEN** адаптер формирует результат
- **THEN** `Products` и `Filters` равны пустым массивам, а у каждого значения фасета `Count` равен 0 и `ProductInventoryListAll` равен пустому массиву, потому что клиент обращается к ним без проверки на наличие

### Requirement: ProductIds are positions in ProductsView
Каждый элемент `ProductIds` SHALL быть индексом существующего элемента `ProductsView` той же категории, а `ProductsView` MUST содержать только товары, прошедшие все отбраковки адаптера.

#### Scenario: Skipped products do not shift indexes
- **WHEN** товар исключён из `ProductsView` (нет картинки, пустое имя или дубль SKU)
- **THEN** индексы остальных товаров в `ProductIds` указывают на тех же товаров, что и в `ProductsView`

#### Scenario: No dangling references
- **WHEN** адаптер обработал любую категорию
- **THEN** ни один элемент `ProductIds` не выходит за границы `ProductsView`

### Requirement: Product fields match the generator
Адаптер SHALL вычислять поля товара, которые читает клиент (`ID`, `Sku`, `Name`, `DetailsUrl`, `Image`, `BrandName`, цены и `CustomField`), по тем же правилам, что генератор `FilterBuilder.fillProduct`, включая разбор размеров из custom field `Dimensions` (и его вариантов написания) и подмену цены полем `monthly price`.

#### Scenario: Dimensions from custom field
- **WHEN** у товара custom field `Dimensions` равен `30"W x 20"D x 40"H`
- **THEN** `Width`=30, `Depth`=20, `Height`=40, как у генератора

#### Scenario: Monthly price overrides sale price
- **WHEN** у товара есть custom field `monthly price` со значением `$49.99`
- **THEN** `SalePrice`=49.99, `MonthlyPrice` и `SalePriceStr` содержат исходное значение поля

#### Scenario: Product without image is dropped
- **WHEN** у товара нет изображений
- **THEN** товар не попадает в `ProductsView` и в `ProductIds`

### Requirement: Price and size fields
Адаптер SHALL заполнять `SalePrice`, `SalePriceStr`, `PriceStr`, `RetailPriceStr`, `MonthlyPrice`, `Width`, `Height`, `Depth`, `Weight`, а при нескольких вариантах товара ещё `MaxPriceStr` и `MinPriceStr`. Поля, которые клиент не читает и которых нет в GraphQL (`Inventory_*`, `IsFeatured`, `BrandID`), MAY отсутствовать.

#### Scenario: Several variants
- **WHEN** у товара больше одного варианта с разными ценами
- **THEN** `MinPriceStr` и `MaxPriceStr` содержат наименьшую и наибольшую цену вариантов в формате генератора

#### Scenario: Unused fields absent
- **WHEN** в результате нет `IsFeatured` и `Inventory_level`
- **THEN** живой клиент работает без ошибок

### Requirement: Sort ranks from platform ordering
GraphQL не отдаёт `SortOrder` и `TotalSold`, поэтому адаптер SHALL выдавать их как ранги: `SortOrder` равен позиции товара в выдаче платформы с сортировкой `FEATURED`, `TotalSold` равен обратной позиции в выдаче с сортировкой `BEST_SELLING` (чем лучше продаётся, тем больше значение), чтобы сортировки клиента «Featured» и «Best Selling» сохраняли порядок платформы.

#### Scenario: Featured order preserved
- **WHEN** клиент сортирует по `SortOrder` по возрастанию
- **THEN** товары идут в том же порядке, что и в выдаче платформы с сортировкой `FEATURED`

#### Scenario: Best selling order preserved
- **WHEN** клиент сортирует по `TotalSold` по убыванию
- **THEN** товары идут в том же порядке, что и в выдаче платформы с сортировкой `BEST_SELLING`

### Requirement: Facet construction
Адаптер SHALL строить фасеты `Category` и `Brand`, по одному фасету на каждое имя custom field и по одному на каждое название опции товара, учитывая белый список полей магазина (`FilterList`) и флаг `DontAddCatsToFilter`; значения внутри фасета MUST быть отсортированы по имени.

#### Scenario: Option facets
- **WHEN** у товара есть опция с названием `Size` и значением `Queen`
- **THEN** в фасете `Size` есть значение `Queen`, в котором перечислен этот товар

#### Scenario: Whitelist restricts facets
- **WHEN** для магазина задан `FilterList`, не содержащий поле `Quality`
- **THEN** фасета `Quality` в результате нет

#### Scenario: Products of subcategories
- **WHEN** у магазина не выставлен `DontLoadProductsFromSubCats`
- **THEN** товары подкатегорий входят в родительскую категорию, как у генератора

### Requirement: Product list for search
Адаптер SHALL формировать плоский список `ProductsViewAll` (все товары каталога магазина в формате `ViewProduct` с `CategoryUrl`) в формате, который читает поиск живого клиента.

#### Scenario: Search list is readable by the live client
- **WHEN** результат подан клиенту как `AllProducts/ProductsViewAll.json`
- **THEN** поиск по имени, SKU, бренду и категории возвращает товары без ошибок

### Requirement: Parity report against live feeds
Инструмент сравнения SHALL для заданного магазина получать категорию из GraphQL, прогонять её через адаптер, сравнивать с опубликованным фидом и выводить отчёт о расхождениях по полям товара, составу `ProductsView` и значениям фасетов; сравнение MUST учитывать, что позиции в `ProductIds` опубликованного фида могут быть неверны, и сопоставлять товары по `ID`.

#### Scenario: Identical data
- **WHEN** каталог не менялся между снимком фида и запросом GraphQL
- **THEN** отчёт не содержит расхождений по значениям полей и фасетов у товаров, присутствующих в обоих источниках

#### Scenario: Storefront-visible set is the reference
- **WHEN** фид содержит товары, которые витрина не отдаёт покупателю
- **THEN** отчёт перечисляет их отдельным списком «только в фиде» и не считает расхождением адаптера; товары, присутствующие только в GraphQL, выводятся списком «только в GraphQL»

#### Scenario: Stale feed is reported
- **WHEN** поле `Updated` опубликованного фида старше 48 часов
- **THEN** отчёт сообщает возраст фида, чтобы расхождения по составу можно было отнести к его устареванию

#### Scenario: Known generator defect is not a failure
- **WHEN** в опубликованном фиде `ProductIds` ссылаются на позиции, не совпадающие с `ProductsView`
- **THEN** отчёт помечает это как дефект фида, а не адаптера, и считает расхождения по `ID` товара

#### Scenario: Summary over all categories
- **WHEN** сравнение запущено для всех категорий магазина
- **THEN** отчёт выводит число категорий, число категорий с расхождениями и список расхождений по типам

### Requirement: Adapter respects platform limits
Загрузка категории SHALL идти постранично с курсором, размером не более 50 элементов в любом списке (лимит платформы), и при превышении лимита сложности или ошибке страницы адаптер SHALL сообщать об этом ошибкой, а не возвращать усечённый результат.

#### Scenario: Category paged
- **WHEN** категория содержит больше 50 товаров
- **THEN** адаптер получает все страницы и возвращает полный список

#### Scenario: Limit exceeded
- **WHEN** запрос отклонён платформой из-за сложности или лимита
- **THEN** адаптер возвращает ошибку с причиной и не отдаёт частичный результат как полный

### Requirement: Large categories stay on feeds
Категория, число товаров которой превышает настраиваемый порог (по умолчанию 500), SHALL быть помечена адаптером как «не для GraphQL», и адаптер MUST NOT загружать её полностью; решение об источнике данных для неё остаётся за вызывающим кодом.

#### Scenario: Category over threshold
- **WHEN** `productCount` категории превышает порог
- **THEN** адаптер не запрашивает её товары и возвращает признак «слишком большая» с числом товаров

#### Scenario: Category under threshold
- **WHEN** `productCount` категории не превышает порог
- **THEN** адаптер загружает категорию полностью

### Requirement: Live client source is versioned
Исходник живого клиента `filterOrangeAppCat5.js` SHALL храниться в репозитории и совпадать с файлом, опубликованным на витринах на момент коммита.

#### Scenario: Source matches published file
- **WHEN** сравнить закоммиченный файл с `content/OrangeFilters/img/filterOrangeAppCat5.js` на orange5
- **THEN** содержимое совпадает
