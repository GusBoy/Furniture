# Spec Delta

## Purpose

Как клиент показывает список товаров категории и поиска: сколько найдено, как список догружается и как возвращается к месту, как обходится с товарами, которых нет на складе.

## ADDED Requirements

### Requirement: The number of products is shown above the grid
На странице категории над сеткой SHALL быть строка с числом товаров, прошедших фильтры, поиск в категории и диапазоны: «N products», а при одном товаре «1 product». Строка SHALL обновляться при каждом изменении фильтров. На странице поиска число уже есть в заголовке, и строка MUST NOT дублировать его.

#### Scenario: Filter chosen
- **WHEN** в Living Room отмечен Cocktail Tables
- **THEN** над сеткой написано «26 products»

#### Scenario: Search page
- **WHEN** открыта страница поиска
- **THEN** строки с числом над сеткой нет, число в заголовке «… results for …»

### Requirement: Load more appends the next products when switched on
При `loadMore: true` в конфиге страницы под сеткой SHALL быть кнопка «Load more» вместо номеров страниц. Она добавляет следующие 12 товаров под показанными, не перезагружая и не прокручивая показанные. Строка с числом SHALL говорить «Showing M of N». Когда показаны все товары, кнопки MUST NOT быть. Изменение фильтров, сортировки или поиска SHALL возвращать к первым 12. Без включателя SHALL оставаться нумерация страниц, как сейчас.

#### Scenario: Two clicks
- **WHEN** в категории 40 товаров и покупатель дважды нажимает «Load more»
- **THEN** показаны 36 товаров, строка «Showing 36 of 40», кнопка на месте

#### Scenario: Everything shown
- **WHEN** после ещё одного нажатия показаны все 40
- **THEN** кнопки нет, строка «40 products»

#### Scenario: Filter after loading more
- **WHEN** показаны 36 товаров и покупатель отмечает фильтр
- **THEN** показаны первые 12 подходящих

### Requirement: The list comes back to the same place
При «Load more» адрес страницы SHALL хранить, сколько страниц по 12 показано (`pageCount`). Открытие такого адреса, в том числе возврат кнопкой «Назад» с карточки товара, SHALL показывать столько же товаров. Если покупатель уходил на карточку товара из списка, после загрузки карточек страница SHALL прокручиваться к этому товару.

#### Scenario: Back from a product
- **WHEN** покупатель показал 36 товаров, открыл 30-й и нажал «Назад»
- **THEN** снова показаны 36 товаров, и на экране 30-й

### Requirement: Out-of-stock products go last with a label
Товар SHALL считаться без остатка, если у него включён учёт остатков (`Inventory_tracking` не `none`) и `Inventory_level` не больше 0. По умолчанию (`outOfStock` не задан или `'end'`) такие товары SHALL стоять после всех остальных при любой сортировке, сохраняя порядок сортировки внутри обеих частей, а на их карточке SHALL быть метка с текстом `outOfStockLabel` (по умолчанию «Out of stock»). Счётчики фасетов SHALL считать их как обычно.

#### Scenario: Price ascending
- **WHEN** выбрана сортировка «Price: Ascending», а самый дешёвый товар без остатка
- **THEN** он стоит после всех товаров в наличии, с меткой «Out of stock»

#### Scenario: Store does not track stock
- **WHEN** у всех товаров `Inventory_tracking: none`, как на orange5
- **THEN** порядок и карточки такие же, как без этой возможности

### Requirement: The store can hide out-of-stock products or turn the rule off
При `outOfStock: 'hide'` товары без остатка MUST NOT показываться в списке и MUST NOT учитываться в счётчиках фасетов, числе найденных и границах ползунков. При `outOfStock: 'off'` порядок и карточки SHALL быть такими же, как без этой возможности.

#### Scenario: Hide
- **WHEN** в конфиге `outOfStock: 'hide'`, а в категории 40 товаров, из них 4 без остатка
- **THEN** строка «36 products», и эти 4 нигде не видны
