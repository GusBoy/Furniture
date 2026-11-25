# Design

## Context

Зачем это нужно, описано в proposal.md, требования — в `specs/storefront-category-search/spec.md` и `specs/storefront-search-stop-words/spec.md`. Здесь только то, что определяет подход. Все пути ниже относятся к `FurnitureFilter/Scripts/storefront/src`.

- `app.js` `mountFilters({ products, settings, searchTerm, searchPartial })`:
  - на странице категории `searchTerm === null`, `products` — `feed.ProductsView` из файла категории, это неизменяемая константа замыкания;
  - `render()` идёт по цепочке `computeView(products, …)` → `sortProducts` → `clampPage` → `renderFacets` → `renderChips` → `writeUrlState` → `loadCards`;
  - границы диапазонов считаются через `productsWithout(products, …)`;
  - все изменения проходят через `change(apply)`: `apply()`, затем `page = 1` и `render()`.
- `search/query.js`:
  - `queryWords` разбивает и чистит слова;
  - `searchCatalog(index, products, phrase, { synonyms })` возвращает `{ products, partial }`: сначала AND, при пустом результате и больше чем одном слове — OR с `partial: true`;
  - пустой список слов даёт все товары.
- `search/index.js`: `buildSearchIndex(products)` синхронный, поля `name, sku, brand, category, facets`; кэш `search:<build>:v<N>` есть только для файла всех товаров.
- `view/facets.js`: поле «Refine Search…» живёт внутри `#filterDiv`, а `renderFacets` перерисовывает `#filterDiv` целиком через `innerHTML` и восстанавливает фокус только своих полей.
- `view/style.js`: каждое правило должно быть ограничено `#filterDiv`, `#activeFilters`, `#search-results-heading` или классом `.of-…`, это проверяет тест.
- `urlstate.js`: `RESERVED = ['arg','pageCount','page','search_query','search_query_adv']`; остальные параметры адреса считаются фасетами, если такое значение известно.
- Тестов DOM нет: проверяются чистые функции, а у `window` и `history` заглушки.

## Goals / Non-Goals

**Goals:**
- Одна функция отбора для категории, которую можно проверить без DOM. `app.js` только вызывает её.
- Стоп-слова живут в одном месте (`queryWords`) и действуют сразу на страницу поиска и на категорию.
- Ни одной правки сервера, конфиг-публикатора, генератора или формата индекса.

**Non-Goals:**
- Отдельная сортировка по релевантности в категории.
- Подсветка найденного слова в карточках (карточки рисует тема).
- Кэш индекса категории между страницами.

## Decisions

### 1. Слово отбирает товары до `computeView`
В `state` добавляется `keyword: ''`. В начале `render()`:

```
const base = state.keyword ? keywordFilter(state.keyword) : products;
```

Дальше вместо `products` используется `base`: в `computeView` и в `productsWithout` для границ диапазонов. Состав фасетов, счётчики и диапазоны пересчитываются сами. `knownValues` (какие значения фасетов из адреса считать известными) остаётся по всем товарам категории: тогда общая ссылка `?q=…&Color=…` не теряет фасет молча, а показывает пустой результат.

Значения фасетов, которых нет в `base`, пропадают, как и сейчас при сужении другими фасетами. Уже выбранное значение остаётся выбранным (`computeView` так и работает).

Отвергнуто: накладывать слово после фасетов. Тогда счётчики фасетов показывали бы числа всей категории, а не найденных товаров, и это противоречит требованию «Keyword works together with facets».

### 2. Строгий режим в `searchCatalog`, а не новая функция
У `searchCatalog` появляется опция `{ partial: false }`. При ней нет запасного OR: если по AND ничего не нашлось, возвращается `{ products: [], partial: false }`. Страница поиска опцию не передаёт, и для неё ничего не меняется.

Порядок `searchCatalog` по оценке в категории не используется. Сортировку задаёт `sortProducts(view.products, state.sort)`, а в категории `relevance` нет. Поэтому отбор сохраняет порядок файла: товары берутся из `products` по множеству найденных ID, и любая сортировка, включая «Featured» (`SortOrder`), работает как без слова.

Отвергнуто: включать «Relevance» в категории, когда введено слово. Это меняет требование `storefront-search` «На странице категории "Relevance" MUST NOT появляться» из незаархивированного изменения, а сортировка, сама меняющаяся при вводе, сбивает покупателя.

### 3. Индекс категории строится в памяти при первом вводе
`keywordFilter` лениво вызывает `buildSearchIndex(products)` один раз за страницу и держит индекс в замыкании `mountFilters`. В IndexedDB индекс не кладётся. Сборка для 829 товаров занимает десятки миллисекунд (для 2022 товаров файла всех товаров — 81–277 мс по замерам в `search-compare-orange5.md`), а ключ кэша по build и категории усложнил бы `loadSearchIndex` ради небольшого выигрыша.

Отвергнуто: строить индекс при открытии категории. Это тормозило бы каждую категорию ради тех немногих, кто будет вводить слово (требование «Category keyword search stays fast»).

### 4. Стоп-слова в `queryWords`
В `config.js` появляется `STOP_WORDS`: `a, an, and, the, for, with, of, in, on, to, by, or, &`, рядом с `SEARCH_BOOST` («Tuned on real queries: change here»).

`queryWords(phrase)` после разбиения убирает слова из списка. Если после этого ничего не осталось, функция возвращает исходные слова (требование «A query of only stop words is kept»). Признак «последнее слово — начало» строится в `buildQuery` по позиции в уже очищенном списке, поэтому начало слова само переходит на последнее оставшееся слово.

Индекс не меняется, `SEARCH_INDEX_FORMAT` не повышается: стоп-слова остаются в индексе, их просто нет в запросе. `&` уже сейчас пропадает, потому что `queryWords` срезает знаки по краям слова. В списке он для ясности.

Отвергнуто:
- вырезать стоп-слова из индекса: пришлось бы поднять формат и пересобрать кэш, а выигрыша нет;
- список стоп-слов от мерчанта в FilterAppWeb: это правка сервера, формы и проверок конфига (`ConfigPublisherChecks` проверяет точный список ключей). Отложено, пока нет просьбы.

### 5. Поле вне `#filterDiv`
В `view/sidebar.js` в `panelHtml` перед `#filterDiv` ставится:

```html
<div class="of-keyword"><input type="search" id="of-keyword" placeholder="Search in this category…" autocomplete="off"></div>
```

Это выше фасетов, а на телефоне внутри шторки `.content1`, потому что `panelHtml` попадает туда же. Поле не перерисовывается вместе с `#filterDiv`, поэтому фокус и курсор не теряются, и логику восстановления фокуса трогать не нужно.

Событие `input` на `#of-keyword` обрабатывается в `app.js` с задержкой 150 мс: `change(() => { state.keyword = value.trim(); })`. Стили `.of-keyword …` идут в `view/style.js` в общем стиле `.of-search`.

На странице поиска (`searchTerm !== null`) и при `settings.categorySearch === false` поля нет.

### 6. Адрес, чип, пустое состояние
- **`urlstate.js`:** `q` добавляется в `RESERVED`. `readUrlState` возвращает `keyword: params.get('q') ?? ''`. `writeUrlState` пишет `q` только для непустого слова, иначе удаляет параметр.
- **`engine/chips.js`:** `activeChips(selection, ranges, keyword)` первым кладёт `{ type: 'keyword', label: '"<слово>"' }`.
- **`view/chips.js`:** ветка с `data-action="chip-keyword"`. В `app.js` обработчик очищает слово и поле. Обработчик `data-action="clear"` («Clear all» и «Clear») сбрасывает и `keyword`.
- **Видимость:** `filtered` (видимость «Clear» и скрытие плиток подкатегорий) учитывает и слово.
- **Пустой результат:** если `base` пуст, вместо загрузки карточек в сетку ставится `<p class="of-keyword-empty">No products in this category match "…" <a href="#" data-action="chip-keyword">Clear search</a></p>`. Пагинация прячется. Текст слова экранируется.

### 7. Настройка `categorySearch`
`settingsFromConfig` добавляет `categorySearch: cfg.categorySearch !== false`, то есть поле показывается по умолчанию. Мерчант отключает его, когда в конфиг тега попадёт `false`. Это можно сделать вручную в теге или через переопределение в расширении Orange Filters Dev. Флаг в форме FilterAppWeb отложен вместе со стоп-словами мерчанта.

## Risks / Trade-offs

- [Поле появится на всех магазинах после выкладки 1.7.0] → выкладка, как и раньше, только с разрешения владельца, сначала orange5. Отключение — `categorySearch: false` в конфиге. Откат — прежний файл клиента под тем же именем (rollback-копия `1.6.0`).
- [`in` и `on` — ещё и единицы и слова в названиях (`36 in`, `Slip On`)] → они убираются только из запроса, товары с ними находятся по остальным словам. Если на реальных запросах это мешает, список правится в одном месте, `config.js`.
- [Строгий режим без частичных может дать пустой результат там, где на странице поиска что-то нашлось бы] → сообщение с кнопкой «Clear search», а сам поиск по всему каталогу остаётся в шапке темы.
- [Расхождение счётчиков и шапки «N products» темы] → клиент и сейчас управляет сеткой и пагинацией сам, отдельный счётчик темы не трогается (как при фасетах).
- [Тестов `mountFilters` нет] → логика выносится в чистые функции (`keywordFilter` в `search/category.js`, `activeChips`, `readUrlState`/`writeUrlState`, `queryWords`) с тестами. Склейка в `app.js` проверяется в браузере через расширение Orange Filters Dev.

## Migration Plan

1. Собрать `orange-filters-1.7.0.js` (`npm run storefront`), прогнать `npm test`.
2. Проверить на orange5 через расширение Orange Filters Dev: категория, телефон, адрес с `q`, пустой результат, `categorySearch: false`.
3. С разрешения владельца залить на WebDAV под именем страницы (`orange-filters-1.2.1.js`). Откат — файл `1.6.0` под тем же именем.

## Open Questions

- Нужен ли счётчик «N products match» рядом с полем? Его можно добавить позже без изменения требований.
- Порог показа поля (например, только в категориях больше одной страницы) пока не вводится. Решается после взгляда на реальные категории.
