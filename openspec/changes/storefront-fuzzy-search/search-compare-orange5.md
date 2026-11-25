# Поиск на orange5: сравнение, замер, проверки

Данные: опубликованный файл orange5 `feeds/20261112174637/all-products.json` (2022 товара), скачан 2026-11-13. Запросы: `search-queries-orange5.txt`. Отчёт ниже сделан командой

```
node tools/search-compare.mjs <all-products.json> ../../openspec/changes/storefront-fuzzy-search/search-queries-orange5.txt
```


File: `orange5/all-products.json`. Index built in 81 ms (2022 documents).

| Query | Old | New | Partial | New: first 5 | Only old | Only new |
|---|---:|---:|:-:|---|---:|---:|
| `sofa` | 198 | 202 |  | Ashley Stonemeade Taupe Queen Sofa Sleeper; Ashley Stonemeade Nutmeg Queen Sofa Sleeper; Ashley Valerano Parchment Queen Sofa Sleeper; Ashley Shawnalore Whitewash Sofa/Console Table; Ashley Warnerton Chocolate Sofa and Recliner | 0 | 4 |
| `sectional` | 91 | 94 |  | Ashley Stupendous Alloy 4-Piece Sectional; Ashley Stupendous Alloy 3-Piece Sectional; Ashley Sophie Gray 5-Piece Sectional; Ashley Sophie Gray 3-Piece Sectional; Ashley Sophie Gray 2-Piece Sectional | 0 | 3 |
| `recliner` | 85 | 87 |  | Ashley Warnerton Chocolate Sofa and Recliner; Ashley Scranto Brindle Recliner; Ashley Scranto Oak Recliner; Ashley Stonemeade Taupe Recliner; Ashley Stonemeade Nutmeg Recliner | 0 | 2 |
| `nightstand` | 234 | 235 |  | Ashley Rowanbeck Black Nightstand; Ashley Stelsie White Nightstand; Benchcraft Sturlayne Brown Nightstand; Ashley Shallifer Brown Nightstand; Ashley Surancha Gray Nightstand | 0 | 1 |
| `dresser` | 409 | 409 |  | Ashley Rowanbeck Black Dresser; Ashley Socalle Black Dresser; Ashley Stelsie White Dresser; Benchcraft Sturlayne Brown Dresser; Ashley Shallifer Brown Dresser | 0 | 0 |
| `mattress` | 51 | 56 |  | Ashley Wynnlow Gray Queen Panel Bed with Mattress; Ashley Willowton Whitewash Queen Panel Bed with Mattress; Ashley Ultra Luxury PT with Latex White King Mattress; Ashley Ultra Luxury ET with Memory Foam White King Mattress; Ashley Ultra Luxury ET with Memory Foam White Queen Mattress | 0 | 5 |
| `loveseat` | 163 | 166 |  | Benchcraft Rilynn Linen Loveseat; Ashley Soletren Ash Loveseat; Ashley Soletren Stone Loveseat; Ashley Stonemeade Taupe Loveseat; Ashley Stairatt Gravel Loveseat | 0 | 3 |
| `ottoman` | 103 | 103 |  | Coaster OTTOMAN Black; Coaster OTTOMAN White; Ashley Stairatt Gravel Ottoman; Ashley Stairatt Anchor Ottoman; Benchcraft Shewsbury Pewter Ottoman | 0 | 0 |
| `mirror` | 309 | 340 |  | Ashley Stelsie White Dresser and Mirror; Benchcraft Sturlayne Brown Dresser and Mirror; Ashley Schoenberg White Dresser and Mirror; Ashley Surancha Gray Dresser and Mirror; Ashley Russelyn Gray Dresser and Mirror | 0 | 31 |
| `headboard` | 97 | 97 |  | Ashley Surancha Gray Queen/Full Panel Headboard; Coaster Zyla Woven Rattan Eastern King Panel Headboard Kubu Grey; Coaster Zyla Woven Rattan California King Panel Headboard Kubu Grey; Ashley Socalle Black Queen Panel Headboard; Ashley Trinell Brown Queen Panel Headboard | 0 | 0 |
| `benchcraft` | 58 | 58 |  | Benchcraft Sturlayne Brown Dresser; Benchcraft Sturlayne Brown Nightstand; Benchcraft Shewsbury Pewter Chair; Benchcraft Venaldi Gunmetal Chair; Benchcraft Traemore River Chair | 0 | 0 |
| `coaster` | 5 | 5 |  | Coaster OTTOMAN Black; Coaster OTTOMAN White; Coaster COFFEE TABLE  Brown; Coaster Zyla Woven Rattan Eastern King Panel Headboard Kubu Grey; Coaster Zyla Woven Rattan California King Panel Headboard Kubu Grey | 0 | 0 |
| `sierra sleep` | 8 | 8 |  | Ashley Ultra Luxury Firm Tight Top with Memory Foam White Mattress with Adjustable Base M571/41/M8X1/42; Ashley Ultra Luxury ET with Memory Foam White Mattress with Adjustable Base; Ashley Ultra Luxury ET with Memory Foam White Mattress with Adjustable Base M572/41/M8X1/42; Ashley Ultra Luxury PT with Latex White Mattress with Adjustable Base; Ashley Ultra Luxury PT with Latex White Mattress with Adjustable Base M573/41/M8X1/42 | 0 | 0 |
| `B742-46` | 1 | 1 |  | Ashley Robbinsdale Antique White 5 Drawer Chest | 0 | 0 |
| `A1000420` | 1 | 1 |  | Ashley Sweed Valley Natural/White Pouf | 0 | 0 |
| `2740314` | 1 | 1 |  | Benchcraft Traemore Linen Ottoman | 0 | 0 |
| `P802-702` | 1 | 1 |  | Ashley Visola Gray Outdoor End Table | 0 | 0 |
| `B1145` | 39 | 39 |  | Ashley Surancha Gray Queen/Full Panel Headboard; Ashley Surancha Gray Nightstand; Ashley Surancha Gray Chest of Drawers; Ashley Surancha Gray Dresser; Ashley Surancha Gray Dresser and Mirror | 0 | 0 |
| `sofs` | 0 | 198 |  | Ashley Soletren Ash Sofa; Ashley Soletren Stone Sofa; Benchcraft Rilynn Linen Sofa; Ashley Stonemeade Taupe Sofa; Ashley Stonemeade Nutmeg Sofa | 0 | 198 |
| `reclinr` | 0 | 85 |  | Ashley Scranto Brindle Recliner; Ashley Scranto Oak Recliner; Ashley Stonemeade Taupe Recliner; Ashley Stonemeade Nutmeg Recliner; Ashley Soundwave Chocolate Recliner | 0 | 85 |
| `nightstnad` | 0 | 118 |  | Ashley Trinell Brown King/California King Panel Headboard with Dresser, Chest and Nightsand; Ashley Rowanbeck Black Nightstand; Ashley Stelsie White Nightstand; Benchcraft Sturlayne Brown Nightstand; Ashley Shallifer Brown Nightstand | 0 | 118 |
| `matress` | 0 | 51 |  | Ashley Trinell Brown Twin Panel Bed with Mattress; Ashley Shawburn Whitewash Full Platform Bed with Mattress; Ashley Shawburn Whitewash Queen Platform Bed with Mattress; Ashley Trinell Brown Full Panel Bed with Mattress; Ashley Wynnlow Gray Queen Panel Bed with Mattress | 0 | 51 |
| `sectinal` | 0 | 91 |  | Ashley Stupendous Alloy 4-Piece Sectional; Ashley Stupendous Alloy 3-Piece Sectional; Ashley Sophie Gray 5-Piece Sectional; Ashley Sophie Gray 3-Piece Sectional; Ashley Sophie Gray 2-Piece Sectional | 0 | 91 |
| `gray sofa` | 4 | 21 |  | Ashley Sethlen Gray Black Console Sofa Table; Ashley Shybourne Gray Aged Bronze Sofa Table; Ashley Tulen Gray Reclining Sofa; Ashley Tulen Gray Sofa and Loveseat; Ashley Tulen Gray Sofa, Loveseat and Recliner | 0 | 17 |
| `queen bed` | 0 | 209 |  | Ashley Shawburn Whitewash Queen Platform Bed; Ashley Stelsie White Queen Panel Bed; Ashley Shallifer Brown Queen Canopy Bed; Ashley Schoenberg White Queen Panel Bed; Ashley Russelyn Gray Queen Storage Bed | 0 | 209 |
| `white dresser` | 8 | 96 |  | Ashley Stelsie White Dresser; Ashley Schoenberg White Dresser; Ashley Robbinsdale Antique White Dresser; Ashley Stelsie White Dresser and Mirror; Ashley Schoenberg White Dresser and Mirror | 0 | 88 |
| `leather recliner` | 0 | 87 | yes | Ashley Warnerton Chocolate Sofa and Recliner; Ashley Scranto Brindle Recliner; Ashley Scranto Oak Recliner; Ashley Stonemeade Taupe Recliner; Ashley Stonemeade Nutmeg Recliner | 0 | 87 |
| `counter height` | 77 | 77 |  | Ashley Rokane Brown Counter Height Dining Table; Ashley Wilinruck Brown Black Counter Height Dining Table; Ashley Valebeck White Brown Counter Height Dining Table; Ashley Torjin Brown Gray Counter Height Dining Table; Ashley Robbinsdale Antique White Counter Height Dining Extension Table | 0 | 0 |
| `contemporary` | 0 | 572 |  | Ashley Surancha Gray Queen Poster Bed; Ashley Surancha Gray Queen Panel Bed; Ashley Telora Caramel Chair; Ashley Silo Point Brown 6-Piece Outdoor Set; Ashley Silo Point Brown 5-Piece Outdoor Set | 0 | 572 |
| `king bed` | 0 | 200 |  | Trinell Brown King/California King Panel Headboard Bed with Dresser; Ashley Willowton Whitewash King/California King Panel Headboard Bed with Dresser; Ashley Zelen Warm Gray King/California King Panel Headboard Bed with Dresser; Ashley Willowton Whitewash King/California King Panel Headboard Bed with Mirrored Dresser; Ashley Stelsie White King Panel Bed | 0 | 200 |

Slowest query: 8.4 ms.

### Found only by the new search (not partial): why

The matched word of the product, as MiniSearch reports it, and up to three names.

`sofa` (+4):
- sofa (category): 4 (e.g. Ashley Sommerford Brown 62" TV Stand with Electric Infrared Fireplace; Ashley Trinell Brown 63" TV Stand with Electric Fireplace; Ashley Traleena Silver Finish Coffee Table with 2 End Tables)

`sectional` (+3):
- sectionals (category): 3 (e.g. Benchcraft Venaldi Gunmetal Sofa Chaise, Chair, and Ottoman; Ashley Tibbee Slate Sofa, Loveseat and Chaise; Ashley Tibbee Slate Sofa and Chaise)

`recliner` (+2):
- recliners (category): 2 (e.g. Ashley The Man-Den Gray 3-Piece Home Theater Seating; Ashley Warnerton Chocolate 3-Piece Home Theater Seating)

`nightstand` (+1):
- nightsand (name): 1 (e.g. Ashley Trinell Brown King/California King Panel Headboard with Dresser, Chest and Nightsand)

`mattress` (+5):
- mattresses (category): 5 (e.g. Ashley Zephyr 2.0 Dark Gray Graphene Curve Pillow; Ashley Zephyr 2.0 White Pillow (Set of 2)(9/Case) (Set of 9); Ashley Zephyr 2.0 White Huggable Comfort Pillow)

`loveseat` (+3):
- loveseats (category): 3 (e.g. Ashley Silo Point Brown 6-Piece Outdoor Set; Ashley Silo Point Brown 5-Piece Outdoor Set; Ashley Silo Point Brown 4-Piece Outdoor Sectional)

`mirror` (+31):
- mirrors (category): 31 (e.g. Ashley Rowanbeck Black Dresser; Ashley Robbinsdale Antique White Dresser; Ashley Robbinsdale Antique White 7 Drawer Dresser)

`sofs` (+198):
- sofa (name): 198 (e.g. Ashley Soletren Ash Sofa; Ashley Soletren Stone Sofa; Benchcraft Rilynn Linen Sofa)

`reclinr` (+85):
- recliner (name): 85 (e.g. Ashley Scranto Brindle Recliner; Ashley Scranto Oak Recliner; Ashley Stonemeade Taupe Recliner)

`nightstnad` (+118):
- nightstand (name): 117 (e.g. Ashley Rowanbeck Black Nightstand; Ashley Stelsie White Nightstand; Benchcraft Sturlayne Brown Nightstand)
- nightsand (name): 1 (e.g. Ashley Trinell Brown King/California King Panel Headboard with Dresser, Chest and Nightsand)

`matress` (+51):
- mattress (name): 51 (e.g. Ashley Trinell Brown Twin Panel Bed with Mattress; Ashley Shawburn Whitewash Full Platform Bed with Mattress; Ashley Shawburn Whitewash Queen Platform Bed with Mattress)

`sectinal` (+91):
- sectional (name): 91 (e.g. Ashley Stupendous Alloy 4-Piece Sectional; Ashley Stupendous Alloy 3-Piece Sectional; Ashley Sophie Gray 5-Piece Sectional)

`gray sofa` (+17):
- gray (facets), sofa (name): 14 (e.g. Ashley Tulen Gray Reclining Sofa; Ashley Visola Gray Outdoor Sofa and Loveseat; Ashley Visola Gray Outdoor Sofa with Cushion)
- gray (facets), sofa (category): 3 (e.g. Ashley Sethlen Gray Black Console Sofa Table; Ashley Shybourne Gray Aged Bronze Sofa Table; Ashley Todoe Gray 65" TV Stand with Electric Fireplace)

`queen bed` (+209):
- queen (category), bed (name), bedroom (category): 158 (e.g. Ashley Shawburn Whitewash Queen Platform Bed; Ashley Stelsie White Queen Panel Bed; Ashley Shallifer Brown Queen Canopy Bed)
- queen (name), bed (name): 22 (e.g. Ashley Robbinsdale Antique White Queen Sleigh Bed; Ashley Robbinsdale Antique White Queen Panel Storage Bed; Ashley Shawburn Whitewash Queen Platform Bed with Mattress)
- queen (category), bedroom (category): 16 (e.g. Ashley Socalle Black Queen Panel Headboard; Ashley Trinell Brown Queen Panel Headboard; Ashley Willowton Whitewash Queen Panel Headboard)
- queen (name), bedroom (category): 7 (e.g. Ashley Surancha Gray Queen/Full Panel Headboard; Ashley Surancha Gray Queen/Full Panel Headboard with Mirrored Dresser; Ashley Surancha Gray Queen/Full Panel Headboard with Mirrored Dresser and Nightstand)
- queen (category), bed (name): 4 (e.g. Ashley Wynnlow Gray Queen Panel Bed with Mattress; Ashley Willowton Whitewash Queen Panel Bed with Mattress; Ashley Wynnlow Gray Queen Panel Bed with Chime 10 Inch Hybrid Mattress)
- queen (name), bed (name), bedroom (category): 2 (e.g. Ashley Surancha Gray Queen Poster Bed; Ashley Surancha Gray Queen Panel Bed)

`white dresser` (+88):
- white (facets), dresser (name): 85 (e.g. Ashley Schoenberg White King Panel Bed with Dresser; Ashley Schoenberg White Queen Panel Bed with Dresser; Ashley Stelsie White Twin Panel Bed with Dresser)
- white (facets), dresser (name), dressers (category): 3 (e.g. Benchcraft Shaybrock Antique White Brown Dresser; Ashley Robbinsdale Antique White 7 Drawer Dresser; Ashley Robbinsdale Antique White 6 Drawer Dresser and Mirror)

`contemporary` (+572):
- contemporary (facets): 572 (e.g. Ashley Surancha Gray Queen Poster Bed; Ashley Surancha Gray Queen Panel Bed; Ashley Telora Caramel Chair)

`king bed` (+200):
- king (category), bed (name), bedroom (category): 175 (e.g. Trinell Brown King/California King Panel Headboard Bed with Dresser; Ashley Willowton Whitewash King/California King Panel Headboard Bed with Dresser; Ashley Zelen Warm Gray King/California King Panel Headboard Bed with Dresser)
- king (name), bed (name): 12 (e.g. Ashley Robbinsdale Antique White King Sleigh Bed; Ashley Zyniden Silver King Upholstered Panel Bed; Ashley Robbinsdale Antique White King Panel Storage Bed)
- king (category), bedroom (category): 11 (e.g. Ashley Willowton Whitewash King/California King Panel Headboard; Ashley Trinell Brown King/California King Panel Headboard; Ashley Trinell Brown King/California King Panel Headboard with Dresser, Chest and Nightsand)
- king (name), bedroom (category): 2 (e.g. Coaster Zyla Woven Rattan Eastern King Panel Headboard Kubu Grey; Coaster Zyla Woven Rattan California King Panel Headboard Kubu Grey)

## Выводы (задача 2.4)

- **Ни один товар не находит только старый поиск** (колонка «Only old» — везде 0). Совпадение с серединой слова, которое теряется в теории (design, «Risks»), на этих 30 запросах не встретилось: каждое слово запроса здесь стоит в начале слова товара.
- **Опечатки:** `sofs`, `reclinr`, `matress`, `sectinal` — было 0, стало столько же, сколько у правильного слова (198/85/51/91). У `nightstnad` (перестановка `an`→`na` в слове из 10 букв, 2 правки) найдено 118 из 235: исправлены `Nightstand`, но не `Nightstands` (3 правки).
- **Два слова в любом порядке:** `queen bed` 0 → 209, `king bed` 0 → 200, `gray sofa` 4 → 21, `white dresser` 8 → 96. Первые пять — именно кровати, диваны и комоды нужного цвета.
- **Характеристики:** `contemporary` 0 → 572 (значение Style), `gray`/`white` находятся по Color.
- **Лишнее у нового поиска** — товары, у которых слово есть только в категории (`mirror` +31: комоды из категории Mirrors; `sofa` +4: ТВ-тумбы и столики из категорий со словом Sofa). Так и задумано в design (категория весит 1): они стоят ниже товаров, где слово есть в названии, и на первую страницу не попадают.
- **`leather recliner`** — единственный запрос с частичными совпадениями: ни у одного кресла в orange5 нет слова Leather ни в названии, ни в характеристиках, поэтому показаны все кресла.
- **Колонка «why»:** MiniSearch для каждого слова показывает одно (последнее) совпавшее поле, хотя очки складываются по всем полям. Поэтому `queen (category)` у кровати с Queen в названии — особенность отчёта, а не отбора.

Кандидаты на подстройку после месяца событий `search` (спеку не меняют, пороги и веса в `config.js`):
1. Перестановка двух соседних букв как одна правка (сейчас по Левенштейну это две). Для слов 4–7 букв (`dinnig` → `dining`) это самая частая опечатка, и сейчас она не прощается.
2. Начало слова последнего слова по категории даёт `bed` → `bedroom`: в `queen bed` попадают изголовья и комоды из спальни (ниже кроватей). Можно искать начало слова только в названии.

## Замер на большом каталоге (задача 2.5)

20 000 товаров, размноженных из 2022 товаров orange5 (новые `ID` и SKU, к названию копии добавлено `EditionN`), Node 20 на машине разработчика, медиана из 5 прогонов (`scratchpad/bench.mjs`, не в репозитории):

| | 2022 товара (orange5) | 20 000 товаров |
|---|---:|---:|
| Файл всех товаров | 2,0 МБ | 19,7 МБ |
| Сборка индекса | 81 мс | 557 мс |
| `JSON.stringify` индекса (для кэша) | — | 311 мс |
| `loadJSON` (из кэша) | — | 199 мс |
| Индекс в IndexedDB | — | 4,7 МБ |
| Запрос из слов (`sofa`, `gray sofa`, `queen bed`, `white dresser with mirror` ...) | ≤ 9 мс | 10–30 мс |
| Запрос из одной буквы (`a`) | 15 мс | 100 мс |

- Сборка индекса укладывается в 1 с, запросы из слов — в 50 мс.
- **Однобуквенный запрос** на 20 000 товаров — 100 мс: одна буква как начало слова совпадает почти со всем словарём. Что делаем: пока ничего. Таких каталогов у нас сейчас нет (orange5 — 2022 товара, 15 мс), а запрос из одной буквы на странице результатов редок. Если появится магазин на 10 000+ товаров, предложим начало слова только с 2 букв. Это меняет требование «The last word matches word beginnings», поэтому решение за владельцем.
- **Найдено замером и исправлено:** сохранение индекса в кэш (`JSON.stringify`, 311 мс на 20 000 товаров) задерживало показ результатов. Теперь `loadSearchIndex` отдаёт индекс сразу, а сохраняет его после (`setTimeout`), тест «a built index is stored only after the answer».
- Кэш индекса окупается: `loadJSON` в 2,8 раза быстрее сборки (199 мс против 557 мс).

## Аналитика на странице поиска orange5 (задача 4.2)

Проверено 17.11.2026 в headless Chrome на живой витрине, без подмен: `https://orange5.mybigcommerce.com/search.php?search_query=sofa` и главная страница, 15 с после загрузки (клиент `1.5.1`).

- `window.dataLayer` нет, `window.gtag`, `window.ga`, `window.google_tag_manager` не определены. Скриптов gtag.js или GTM на странице нет, встроенного кода с `gtag(`/`dataLayer` тоже.
- Ни одного запроса к `google-analytics.com`, `googletagmanager.com`, `analytics.google.com`, `doubleclick.net` (97 запросов на странице поиска).
- BigCommerce шлёт только свой маяк посещения `POST bes.gcp.data.bigcommerce.com/nobot` (`store_id`, `visit_id`, `channel_id`, время). События поиска и фразы в нём нет.
- Баннера согласия на cookie нет, то есть аналитика не ждёт согласия: её просто нет.

**Вывод.** На orange5 событие `search` сейчас не отправляет никто, двойного счёта в GA4 быть не может. `SEND_GTAG` остаётся `true`: на магазинах с gtag.js без GTM событие дойдёт до GA4 без настройки, на orange5 вызова `gtag` просто не будет, событие ляжет в созданный клиентом `window.dataLayer`.

**Что остаётся проверить по магазинам.** `SEND_GTAG` — константа сборки, общая для всех магазинов. Перед переводом на `1.6.0` магазина со встроенной интеграцией BigCommerce с GA4 (или с темой, которая сама шлёт `search`) повторить эту проверку на его `search.php`. Если `search` там уже уходит, это повод сделать флаг настройкой магазина (отдельная задача), а не выключать `gtag` всем.

## Проверка в браузере на orange5 (задача 6.2)

17.11.2026, клиент `1.6.0` подставлен локально (`tools/browser-check-feeds.mjs`, магазин не менялся), файлы сборки `20261112174637`. Команда: `--scenario search:sofa --scenario search:sofs --scenario search:B742-46 --scenario "search:gray sofa" --scenario "search:leather recliner"`, на компьютере (плюс категория `/living-room`) и с `--mobile`.

| Запрос | Найдено | Что проверено |
|---|---:|---|
| `sofa` | 202 | как в отчёте сравнения (202) |
| `sofs` | 198 | опечатка: было 0, стало 198 |
| `B742-46` | 1 | SKU целиком |
| `gray sofa` | 21 | слова из разных полей |
| `leather recliner` | 87 | нет товара с обоими словами: пометка `Showing partial matches` |

Результат: компьютер 94 из 94, телефон 67 из 67, ошибок скрипта на страницах нет, запросов к `/graphql` от клиента нет. Для каждого запроса: числа совпадают с отчётом сравнения, выбрана «Relevance» (первая в списке), первая страница карточек совпадает с порядком движка, после «Price: Ascending» порядок по цене и `arg=priceasc` в адресе, ровно одно событие `search` в `dataLayer` (смена сортировки новых не добавляет), пометка есть только у `leather recliner`. Повторный поиск в той же сборке просит у сервера только `index.json`: файл и индекс поиска берутся из IndexedDB (`searchIndexFromCache: true`), поиск занимает 26–95 мс вместе с отрисовкой.

Скриншоты: `screens-1.6.0/` (компьютер для всех запросов, телефон для `sofs` и `leather recliner`).

## Выкладка на orange5 (задача 6.3)

2026-11-17, с разрешения владельца. Файл `orange-filters-1.6.0.js` (97857 байт) выложен на WebDAV и под именем `orange-filters-1.2.1.js`, которое грузит страница (тег не менялся). Перед выкладкой живой файл совпал с копией `orange-filters-1.5.1.js`.
Откат: скопировать `orange-filters-1.5.1.js` (63056 байт) под имя `orange-filters-1.2.1.js`; копия `1.5.0` тоже на месте.
Проверка на живой странице без подмены (`--live`): 44 из 50. Все 6 ошибок относятся к известным ограничениям режима `--live` (журнал запросов, локальная папка без файла king, страница без файла теперь имеет файл). Поиск `sofa`: 202 товара, одно событие `search` в dataLayer, «Relevance» первой, сортировка и адрес верны, ошибок скрипта и запросов клиента к `/graphql` нет.

## Форма синонимов на локальном запуске (задача 5.4)

2026-11-23. FilterAppWeb запущен в IIS Express на этой машине. База — LocalDB `FilterAppLocal` с одной записью магазина `localtest` без `AccessToken`, папка настроек — временная. Без токена и без ключей `FilterScript*` сохранение ничего не отправляет в BigCommerce, живой магазин не затронут. `Web.config` менялся только на время проверки и возвращён.
Форма отправлялась так же, как браузер: все поля страницы и текст синонимов. Результат: 13 из 13.

- `couch, sofa, loveseat` сохраняется в `settings.json`, форма показывает текст после перезагрузки, остальные настройки (On, сортировка, галочки) не меняются.
- Три группы с пустой строкой сохраняются как введены; ровно 200 групп сохраняются; пустое поле убирает синонимы.
- 201 группа: форма возвращается с «The settings were not saved.» и причиной `at most 200 groups (one group per line), now 201`, текст продавца остаётся в поле, `settings.json` не меняется.
- Слово длиннее 50 символов отклоняется с причиной, файл не меняется.

Публикация тега с синонимами на этом запуске не проверялась (её покрывают проверки `ConfigPublisherChecks`). На orange5 синонимы появятся после выкладки FilterAppWeb и сохранения формы.

## Сравнение с Freshclick (partyfc.co.uk)

Freshclick — приложение поиска и фильтров для BigCommerce, на него мы равнялись в `filters-ui-refresh`. Каталоги разные (у нас мебель, у partyfc товары для праздников), поэтому сравниваем поведение на одинаковых типах запросов, а не число результатов. Функции Freshclick, которые ниже названы без проверки, взяты из его рекламы (страница приложения в BigCommerce App Marketplace и freshclick.co.uk) и помечены «по рекламе».

**Наша сторона.** Файл `feeds/20261112174637/all-products.json` (2022 товара), скачан 2026-11-24. Синонимы: `[["couch","sofa","loveseat"]]` (на orange5 их пока нет, форма в FilterAppWeb не выложена). Запросы в `search-queries-freshclick.txt`. Команда:

```
node tools/search-compare.mjs <all-products.json> ../../openspec/changes/storefront-fuzzy-search/search-queries-freshclick.txt --synonyms <couch-sofa.json>
```

Индекс собран за 277 мс, самый медленный запрос 13 мс.

**Сторона partyfc.** Запросы из правого столбца вводит человек в обычном браузере (автоматический обход сайта за Cloudflare не делаем). Для каждого запроса записать:
- число найденных товаров;
- первые 3 названия;
- исправлена ли опечатка;
- был ли «Did you mean?»;
- появлялись ли подсказки при вводе;
- что показано, когда ничего не нашлось.

| # | Сценарий | orange5: запрос → результат | partyfc: запрос | partyfc: результат | Кто лучше |
|---|---|---|---|---|---|
| 1 | простое слово | `sofa` → 266 (198 со словом sofa и 68 по синониму loveseat); сверху наборы «Sofa and Loveseat» | `balloon` | | |
| 2 | множественное число | `sofas` → 198, все диваны (старый поиск: 0) | `balloons` | | |
| 3 | опечатка: одна буква | `sofs` → 198 диванов | `ballon` | | |
| 4 | опечатка: перестановка | `nightsatnd` → 118, тумбы (Nightstand) | `baloon` | | |
| 5 | недописанное слово | `gray sof` → 21; первыми идут «Gray … Sofa Table», серые диваны ниже | `gold ball` | | |
| 6 | два слова, порядок | `king bed` → 200, `bed king` → 187; сверху наборы «King/California King Panel Headboard Bed with Dresser», сами кровати King ниже | `gold balloon` / `balloon gold` | | |
| 7 | синоним | `couch` → 266, те же диваны и лавсиды (старый поиск: 0) | `serviettes`, `fancy dress` | | |
| 8 | частичное совпадение | `sofa dresser` → 675, пометка «Showing partial matches» | `balloon tablecloth` | | |
| 9 | стоп-слова | `chair for bedroom` → 1, `Ashley Telora Caramel Chair`, без пометки partial (до стоп-слов было 862 частичных, сверху зеркала; исправлено изменением `category-keyword-search`, задача 1.2) | `balloons for birthday` | | |
| 10 | число в запросе | `3 seat sofa` → 539, частичные (`3` и `seat` в названиях почти не встречаются) | `30th birthday` | | |
| 11 | SKU | `B742-46` → 1, нужный комод | код товара с карточки | | |
| 12 | одна буква | `s` → 1690 из 2022 | `b` | | |
| 13 | бессмыслица | `zzqx` → 0, без подсказки «Did you mean?» | `zzqx` | | |
| 14 | цвет | `gray recliner` → 9, серые реклайнеры (Gray из характеристики Color); старый поиск: 1 | `pink plates` | | |

### Что видно уже по нашей стороне

- Сильные места: множественное число, опечатки, синонимы, порядок слов, цвет из характеристик и SKU работают. Старый поиск на сценариях 2, 3, 4, 6, 7 и 14 находил 0 или 1 товар.
- Слабые места, которые Freshclick по рекламе закрывает:
  - ~~**стоп-слова** (сценарий 9)~~ — закрыто в `category-keyword-search` (встроенный список): `chair for bedroom` теперь ищет `chair bedroom`;
  - **«Did you mean?»** (сценарий 13): при пустом результате мы ничего не подсказываем.
- Слабые места порядка выдачи (сценарии 5 и 6): совпадение в адресе категории и в составных названиях наборов поднимает наборы и «Sofa Table» выше самих диванов и кроватей. Это вопрос весов, к Freshclick отношения не имеет.
- Одна буква (сценарий 12) отдаёт почти весь каталог. Это уже открытый вопрос владельцу выше.

### Что умеет Freshclick по его документации

Источник: документация Freshclick (`freshclick.co.uk/docs/product-filter-search.html`, `filter-search.html`), прочитана 2026-11-24. Сам их поиск не проверяли. Автоматический прогон на partyfc.co.uk не делали: в его `robots.txt` для всех роботов закрыт `/search.php`, а ИИ-боты перечислены отдельно.

- **Поиск по словам внутри категории:** готовый фильтр «Search» («Keyword search within the current category»). Обновляется ли сетка при вводе, в документации не сказано.
- **Подсказки при вводе в главном поиске** («Automatic Search searches as the customer types»). В выпадающем списке: товары, категории, подсказки слов, популярные и недавние запросы, бренды.
- **Опечатки:** «Search Precision» из 11 шагов, от полной терпимости к опечаткам до точного совпадения. Если ничего не нашлось, поиск повторяется с вероятным написанием, и покупателю сообщают, что искали вместо этого. Функции под названием «Did you mean?» в документации нет.
- **Синонимы** (с импортом и выгрузкой CSV) и **слова, которые поиск пропускает** («ignore words»).
- **Редиректы** запроса на страницу, страница для пустого результата.
- **Настройки релевантности:** «Prefer Exact Name Matches», приоритетные категории, закрепление товаров по запросу, минимальная релевантность.
- **Фильтры на странице результатов поиска** — как у нас.

У нас этого нет: поиска по словам внутри категории (наш «Refine Search…» ищет только по значениям фасета), подсказок при вводе, стоп-слов, редиректов, повтора с исправленным написанием. Первые два пункта, которые проще всего сделать в браузере (поиск в категории и стоп-слова), оформлены отдельным изменением `category-keyword-search`.

### Итог

Будет заполнен после того, как появится столбец partyfc.
