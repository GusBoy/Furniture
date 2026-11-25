# Tasks

## 1. Стоп-слова

- [x] 1.1 Добавить `STOP_WORDS` в `Scripts/storefront/src/config.js` рядом с `SEARCH_BOOST`: `a, an, and, the, for, with, of, in, on, to, by, or, &`. В `search/query.js` `queryWords` убирает их после разбиения и возвращает исходные слова, если ничего не осталось. Проверка в `GraphqlAdapter/test/storefront-search.test.js`:
  - `queryWords('chair for bedroom')` → `['chair','bedroom']`;
  - `queryWords('The Sofa')` → `['sofa']`;
  - `queryWords('the')` → `['the']`;
  - `queryWords('home theat')` и `queryWords('ford')` слова не теряют;
  - `queryWords('sofa and')` → `['sofa']`, и в `buildQuery` начало слова применяется к `sofa`.
- [x] 1.2 Проверить на настоящем файле orange5 (фикстуры в `storefront-search.test.js`):
  - `searchCatalog` для `chair for bedroom` даёт то же, что `chair bedroom`, и `partial === false`;
  - для `The Sofa` — то же, что `sofa`.

  Перезапустить `node tools/search-compare.mjs` на `search-queries-freshclick.txt` и обновить строку сценария 9 в разделе «Сравнение с Freshclick» файла `storefront-fuzzy-search/search-compare-orange5.md`. Проверка: `npm test` зелёный, в отчёте у `chair for bedroom` нет пометки partial.

## 2. Отбор по слову в категории

- [x] 2.1 Добавить в `searchCatalog` опцию `{ partial: false }`: без запасного OR, при пустом AND ответ `{ products: [], partial: false }`. Без опции поведение прежнее. Проверка в `storefront-search.test.js`:
  - `gray hammock` со строгим режимом даёт пустой список;
  - без опции — прежние частичные совпадения;
  - все существующие тесты поиска проходят.
- [x] 2.2 Написать `Scripts/storefront/src/search/category.js`: `createKeywordFilter(products, { synonyms })` → `(keyword) => products[]`.
  - Индекс строится при первом непустом вызове и переиспользуется.
  - Режим строгий.
  - Порядок товаров — порядок файла.
  - Пустое слово даёт исходный массив без сборки индекса.

  Проверка в новом `GraphqlAdapter/test/storefront-category-search.test.js` на настоящем файле категории orange5 `living-room.json` (положить в `test/fixtures`):
  - `sleeper taupe` = `taupe sleeper`, все товары содержат оба слова (в `living-room` это один диван-кровать `Stonemeade Taupe`);
  - `sleper` (одна правка) и `sleepe` (слово не дописано) находят `Sleeper`;
  - `hammock` → `[]`;
  - порядок — подпоследовательность файла;
  - до первого непустого вызова индекс не строится (счётчик сборок через внедрённую зависимость);
  - сборка индекса не дольше 300 мс, каждый следующий запрос не дольше 50 мс (замер в тесте).

## 3. Настройка и адрес

- [x] 3.1 В `settingsFromConfig` добавить `categorySearch: cfg.categorySearch !== false`. Проверка в `storefront-engine.test.js`: без поля `true`, `false` → `false`, `"false"` и `0` → `true` (выключает только настоящий `false`).
- [x] 3.2 В `urlstate.js`:
  - добавить `q` в `RESERVED`;
  - `readUrlState` возвращает `keyword` (по умолчанию `''`);
  - `writeUrlState` пишет `q` только для непустого слова и удаляет его для пустого.

  Проверка в `storefront-panel.test.js` (заглушка `window`/`history`, как в текущих тестах):
  - `?q=sleeper&Color=Taupe` читается как слово `sleeper` и фасет Color;
  - `q` не попадает в фасеты;
  - запись и удаление `q` не трогают `search_query`, `arg`, `pageCount`;
  - кириллица и пробелы в слове переживают запись и чтение.

## 4. Разметка: поле, чип, пустой результат

- [x] 4.1 В `view/sidebar.js` `panelHtml` получает параметр `keywordBox`. Если он задан, перед `#filterDiv` идёт `<div class="of-keyword"><input type="search" id="of-keyword" placeholder="Search in this category…" autocomplete="off" value="…"></div>`, значение экранировано. В `view/style.js` добавить стили `.of-keyword` в общем стиле `.of-search`. Проверка в `storefront-facet-markup.test.js`:
  - поле есть при `keywordBox` и стоит до `#filterDiv`;
  - без параметра поля нет;
  - `"<b>` в значении экранировано;
  - тест «styles: every rule is scoped» проходит.
- [x] 4.2 Добавить чип слова:
  - `engine/chips.js`: `activeChips(selection, ranges, keyword)` первым кладёт `{ type: 'keyword', label: '"слово"' }`;
  - `view/chips.js`: ветка с `data-action="chip-keyword"`.

  Проверка в `storefront-panel.test.js`:
  - чип есть только для непустого слова и стоит первым;
  - label экранирован в разметке;
  - «Clear all» появляется, даже если выбрано только слово.
- [x] 4.3 Добавить функцию разметки пустого результата `keywordEmptyHtml(keyword)` → `<p class="of-keyword-empty">No products in this category match "…" <a href="#" data-action="chip-keyword">Clear search</a></p>`. Проверка в `storefront-panel.test.js`: текст и ссылка на месте, слово экранировано.

## 5. Склейка в app.js и проверка в браузере

- [x] 5.1 В `app.js` `mountFilters`:
  - `state.keyword` из `readUrlState`;
  - поле только на категории и при `settings.categorySearch`;
  - `base = keywordFilter(state.keyword)` вместо `products` в `computeView`, `productsWithout` и `knownValues`;
  - событие `input` на `#of-keyword` с задержкой 150 мс через `change()`;
  - обработчик `chip-keyword` очищает слово и поле;
  - `clear` сбрасывает и слово;
  - `filtered` учитывает слово;
  - при пустом `base` вместо карточек `keywordEmptyHtml`, пагинация скрыта;
  - `writeUrlState` с `keyword`.

  Проверка: `npm test` зелёный, `npm run storefront -- 1.7.0` собирает файл без ошибок синтаксиса, `storefront-bundle.test.js` проходит.
- [x] 5.2 Написать проверку в браузере `FurnitureFilter/DevExtension/e2e/category-search.mjs` (Playwright из `PLAYWRIGHT_DIR`, как `e2e.mjs`). Локальная страница категории `/living-room/` с конфигом, сеткой `li.product` и настоящим файлом `living-room.json` в `feeds/`, клиент `1.7.0` из `dist`. Живой orange5 не нужен. Сценарии:
  - поле над фасетами;
  - ввод `sleeper taupe` сужает сетку без перезагрузки, в адресе `q=sleeper+taupe` (`URLSearchParams` пишет пробел плюсом);
  - счётчики Color совпадают с числами `createKeywordFilter` + `computeView`;
  - выбранная сортировка сохраняется, в списке нет «Relevance»;
  - страница сбрасывается на 1;
  - чип убирает слово;
  - «Clear all» сбрасывает слово и фасет;
  - `hammock` даёт сообщение и «Clear search»;
  - адрес `?q=sleeper&Color=Taupe` открывается сразу суженным;
  - на ширине телефона поле в шторке;
  - `categorySearch: false` — поля нет;
  - на странице поиска поля нет.

  Проверка: все сценарии PASS, результат записан в `openspec/changes/category-keyword-search/check.md`.

## 6. Версия и проверка на orange5

- [x] 6.1 Поднять версию в `GraphqlAdapter/package.json` до `1.7.0` и собрать `dist/orange-filters-1.7.0.js`. Проверка: файл собран, первая строка содержит версию `1.7.0`, `npm test` зелёный.
- [ ] 6.2 Ручная проверка на orange5 через расширение Orange Filters Dev (владелец или разработчик в своём Chrome):
  - категория `/living-room/` на компьютере и на телефоне (DevTools);
  - ввод, чип, «Clear all», адрес с `q`, пустой результат;
  - `{"categorySearch": false}` через переопределение;
  - страница поиска `chair for bedroom` без пометки partial.

  Результат дописать в `check.md`.

## Workflow follow-up

- Выкладка `1.7.0` на orange5 (WebDAV под именем страницы) — только с явного разрешения владельца. Откат — файл `1.6.0` под тем же именем.
- Архивировать изменение после выкладки и проверки.
- После архивации `storefront-fuzzy-search` и этого изменения решить, сливать ли `storefront-search-stop-words` в `storefront-search`.
