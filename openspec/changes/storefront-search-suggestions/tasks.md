# Tasks

Задачи, которые меняют прод, выполняются только с явного разрешения владельца.

## 1. Генератор: названия категорий в оглавлении

- [x] 1.1 `FurnitureFeed/FeedPublisher.cs`: в записи оглавления добавить `name` (название категории). У записей, перенесённых из прошлой сборки, брать название из старой записи, если оно там есть (design, решение 7). Проверка: проверки в `FurnitureService.Checks/FeedPublisherChecks.cs` — у записи есть `name`; у перенесённой записи `name` из старого оглавления; `format` и `signature` прежние. `dotnet run` зелёный

## 2. Клиент: словарь и исправление фразы

- [x] 2.1 Новый `src/search/suggest.js`: `buildVocabulary(products)` (слова полей name, brand, category и facets, тот же токенизатор, частоты) и `correctPhrase(phrase, vocabulary)` (Дамерау–Левенштейн, до 2 правок до 7 букв, до 3 от 8, частое при равенстве, короткие и стоп-слова не трогаются) (design, решение 5). Проверка: тесты в новом `test/storefront-suggest.test.js` — `drser` → `dresser`, `nitestand` → `nightstand`, `gray reclnr` → `gray recliner`, `zzqx` без изменения, слово из словаря не меняется, при двух кандидатах на одном расстоянии побеждает частое
- [x] 2.2 `src/search/page.js`, `src/view/heading.js`, `src/search/analytics.js`: при 0 товаров повтор по исправленной фразе, строка «No results for '…'. Showing results for '…'», заголовок с числом по исправленной фразе, `corrected_term` в событии `search` при `results_count: 0`. Проверка: тесты в `test/storefront-search.test.js` (повтор только при пустом результате; без изменения фразы повтора нет) и разметки в `test/storefront-panel.test.js` (строка есть только при исправлении), тест события с `corrected_term`

## 3. Клиент: подсказки под полем поиска

- [x] 3.1 `src/feeds.js`: вынести `loadAllProducts({ feedsUrl }, { cache })` (оглавление → `all-products.json`, тот же кэш), путь страницы поиска перевести на неё; `src/config.js`: `searchSuggestions: cfg.searchSuggestions === true` (design, решения 2 и 6). Проверка: тесты в `test/storefront-feeds.test.js` (страница поиска получает те же товары, второй вызов берёт из кэша) и `test/storefront-engine.test.js` (`searchSuggestions` по умолчанию `false`, `true` только при `true`)
- [x] 3.2 Новый `src/view/suggestions.js`: разметка панели (категории до 4 из записей оглавления с `name`, товары до 5 с картинкой, подсветкой, ценой и ссылкой, «All results (N)», «Searching…», «Did you mean …?»), стили `.of-suggest` в `src/view/style.js`, роли combobox и listbox (design, решение 4). Проверка: тесты разметки в новом `test/storefront-suggestions.test.js` — блоки и ограничения по числу, экранирование, оглавление без `name` даёт только товары, подсказка «Did you mean» при пустом результате
- [x] 3.3 Подключение в `src/main.js`: поиск поля (`input[data-search-quick]`, иначе `input[name="search_query"]` в форме поиска), загрузка по первому фокусу, задержка ввода 150 мс, клавиатура (стрелки, Enter, Esc), `stopPropagation` на `input` поля и класс на `<html>`, прячущий `.quickSearchResults` (не весь `.dropdown--quickSearch`: поле лежит внутри него); при ошибке загрузки или поиска обработчики снимаются и тема работает как раньше, ошибка уходит в журнал (design, решения 1 и 3). Проверка: тесты в `test/storefront-suggestions.test.js` с поддельным полем (без включателя поле не трогается; Enter без выделения не перехватывается; ошибка загрузки снимает обработчик), `npm test` зелёный

## 4. Конфиг магазина

- [x] 4.1 `FurnitureCommon/Filters/FilterSettings.cs`: `SearchSuggestions` (bool); `FurnitureService/Filter/FilterConfigPublisher.cs`: `searchSuggestions: true` в теге, только когда признак включён (design, решение 6). Проверка: проверки в `FurnitureService.Checks/ConfigPublisherChecks.cs` — старый `settings.json` без поля читается как `false` и тег без поля; с `true` в теге `"searchSuggestions":true`. `dotnet run` зелёный

## 5. Проверка и выкладка

- [x] 5.1 Собрать клиент `npm run storefront -- 1.9.0`. Проверка: `syntax ok`, `npm test` зелёный, `test/storefront-bundle.test.js` проходит
- [x] 5.2 Проверка на orange5 подменой в Playwright (клиент 1.9.0, конфиг с `searchSuggestions: true`), десктоп и телефон. Сценарии: `sof`, `couch` с синонимом в подменённом конфиге, `B742`, `drser` в панели и на странице поиска, стрелки и Enter, Enter без выделения, нет запросов `search.php` при вводе, оверлей темы не открывается, без включателя тема работает как раньше, файл всех товаров не запрашивается до фокуса. Замер: время от фокуса до первых подсказок на холодном и тёплом кэше. Проверка: итог и замеры записаны в `check-orange5.md`, скриншоты в `screenshots/`
- [x] 5.3 С разрешения владельца: перепубликовать файлы orange5 с названиями категорий (`LivePublish`, `FILTER_PUBLISH_LEGACY=no`). Проверка: в живом `feeds/index.json` новая сборка с `name` у записей; живой клиент 1.8.0 работает (`browser-check-feeds.mjs --live --tree`)
- [x] 5.4 С разрешения владельца: залить клиент 1.9.0 под именем `orange-filters-1.2.1.js`, копия 1.8.0 для отката. Проверка: файл совпадает побайтно; живая проверка `--live` и поиск `drser` на живой странице показывает исправленную выдачу
- [ ] 5.5 С разрешения владельца: включить `SearchSuggestions` в настройках orange5 и добавить `searchSuggestions: true` в живой тег `OrangeFilterConfig` (Script Manager, `PUT` только поля `html`, остальное не трогать). Проверка: в коде живой страницы признак есть; Playwright без подмены — подсказки на `sof` и `drser`, оверлей темы не открывается; итог в `check-orange5.md`

## Workflow follow-up

- Архивировать после выкладки, вместе с `storefront-fuzzy-search` и `files-only-filters` (их требования здесь дополняются).
