---
title: "Orange Filters: возможности FreshClick, волна 1"
template: arch-epic
label: "Epic Technical Design"
version: 1.0.0
category: delivery
status: draft
created: "2026-12-17"
updated: "2026-12-17"
author: "Winston (bmad-agent-architect), headless"
sources:
  - _bmad-output/freshclick-parity/research-competitive-freshclick.md (Mary, тот же день)
  - FurnitureFilter/Scripts/storefront/src/** (клиент 1.11.0)
  - FurnitureCommon/Filters/FilterSettings.cs, SearchSynonymParser.cs
  - FurnitureService/Filter/FilterConfigPublisher.cs, FeedRunner.cs, WebDavFeedStore.cs
  - _bmad-output/migration-plan-dotnet10/migration-plan-dotnet10.md (AD-1..AD-19, только чтение)
---

# Orange Filters: возможности FreshClick, волна 1

## Table of Contents

1. Context and inherited spine
2. Codebase grounding
3. Story seam contracts
4. Data schema and migrations
5. Component and state flows
6. Invariants and decisions
7. Stack
8. Spine impact and deferred
9. Open questions

## Context and inherited spine

Эпик закрывает пункты волны 1 из [разбора Mary](research-competitive-freshclick.md): поиск для владельца (S-05..S-13, S-17, S-18), настройки фильтров (F-11..F-18, F-25, F-28) и их публикацию (D-09). Пункты аналитики (A-01..A-08) принадлежат ветке `feature/filter-analytics` и здесь не делаются.

Наследуемые решения из плана перехода на .NET 10 (только чтение): AD-3 (библиотеки `net48;net10.0`), AD-15..AD-19 (FilterApp на ASP.NET Core). Своей «спины» у Orange Filters нет, поэтому парадигма задаётся здесь:

- витрина: всё считается в браузере из опубликованных файлов, без API и без токена (как сейчас);
- сервер только публикует: настройки в тег конфига, данные в файлы;
- что угодно новое отсутствует или сломано → витрина работает как в 1.11.0.

Номера решений этого эпика идут с AD-20, выше плана перехода, чтобы в репозитории не было двух AD-15.

## Codebase grounding

- `Scripts/storefront/src/main.js` читает `window.OrangeFiltersConfig`, грузит файлы (`feeds.js`), на странице поиска вызывает `runSearch` (`search/page.js`), затем `mountFilters` (`app.js`).
- `config.js`: `settingsFromConfig` разбирает конфиг с безопасными значениями по умолчанию. Это образец для новых полей.
- Поиск: `search/query.js` (`queryWords`, `synonymMap`, `searchCatalog`), стоп-слова зашиты в `STOP_WORDS`.
- Фасеты: `engine/facets.js` (`computeView`: ИЛИ внутри фасета, счёт без своего фасета), порядок `LEADING_FACETS`, значения `engine/order.js`.
- Отрисовка: `view/facets.js` (чекбоксы, размеры, свотчи), `view/frame.js` (заголовок фасета, сворачивание).
- Тексты витрины разбросаны по `view/*.js` строками на английском.
- Сервер: `FilterConfigPublisher.BuildConfigJson` пишет тег конфига; `FeedRunner` пишет файлы через `IFeedStore` (WebDAV) в папку `feeds`.
- Тесты: `node --test` в `GraphqlAdapter/test/storefront-*.test.js` (чистые функции, без DOM), C#: проверки в `FurnitureService.Checks`, на ветке порта xUnit + Reqnroll.

## Story seam contracts

### Файл правил `rules.json`

Списки владельца не помещаются в тег конфига (у тега Script Manager есть предел размера, а переадресаций и закреплений может быть сотни). Поэтому они идут отдельным файлом рядом с файлами каталога: `{feedsUrl}/rules.json`. В конфиге только его версия: `rulesVersion` (первые 12 символов SHA-256 содержимого). Клиент берёт файл как `{feedsUrl}/rules.json?v={rulesVersion}` и только когда `rulesVersion` есть.

```json
{
  "format": 1,
  "search": {
    "ignoreWords": ["cheap", "best"],
    "oneWaySynonyms": [{ "from": "sofa", "to": ["couch", "sectional"] }],
    "redirects": [{ "terms": ["returns", "return policy"], "url": "/returns/" }],
    "skuRedirect": true,
    "categoryRedirect": false,
    "excludeProducts": [123, 456],
    "excludeCategories": ["/clearance/"],
    "pins": [{ "term": "sofa", "products": [101, 102] }],
    "hides": [{ "term": "sofa", "products": [205] }],
    "emptyPage": "/search-tips/",
    "emptyPopular": [101, 102, 103]
  },
  "facets": {
    "order": ["Category", "Brand", "Color"],
    "options": {
      "Color": { "match": "any", "select": "multi", "collapsed": false, "collapsedMobile": true, "sort": "count" },
      "Size": { "match": "all", "sort": "custom", "values": ["S", "M", "L", "XL"] }
    },
    "merge": { "Color": { "Grey": "Gray", "gray": "Gray" } },
    "onSale": true,
    "inStock": false
  },
  "grid": { "perPage": 24 },
  "texts": { "Show More": "Показать ещё", "Clear All": "Сбросить" }
}
```

Контракт разбора (клиент, `rules.js`):

- Любое поле, не прошедшее проверку типа, считается отсутствующим. Ошибка в одном поле не ломает остальные.
- Пределы: 500 переадресаций, 500 закреплений и скрытий, 2000 исключённых товаров, 200 синонимов, 200 слов-исключений, 100 значений на фасет в `values`, 300 текстов, `perPage` от 4 до 100.
- Адрес переадресации: относительный путь, начинающийся с `/` (не `//`), или `https://`. Иначе правило отбрасывается. `javascript:` и прочее не проходят никогда.
- Слова и термины: обрезаны, в нижнем регистре, пробелы схлопнуты (как `synonymsFromConfig`).

### Новые поля тега конфига

| Поле | Тип | По умолчанию | Смысл |
|---|---|---|---|
| `rulesVersion` | строка `[0-9a-f]{12}` | нет | есть файл правил этой версии |

Остальные настройки волны 1 живут в `rules.json`, тег почти не растёт.

### Поиск: порядок шагов

`search/rules.js` экспортирует чистые функции; `search/page.js` вызывает их в таком порядке:

1. `redirectFor(phrase, rules, { categories, skuIndex })` → адрес или `null`. Порядок: переадресация владельца, точный SKU (если `skuRedirect`), имя категории (если `categoryRedirect`). Первое совпадение выигрывает.
2. Если адрес есть и он не текущая страница: `location.replace(url)`, поиск не выполняется. Флаг в `sessionStorage` не даёт зациклиться: тот же запрос второй раз за 10 секунд не переадресуется.
3. `queryWords` получает дополнительные слова-исключения из `ignoreWords`.
4. Односторонние синонимы добавляются к карте синонимов только в сторону `from → to`.
5. После `searchCatalog`: `applySearchRules(products, phrase, rules)` убирает исключённые товары и категории, убирает скрытые для запроса, ставит закреплённые первыми в заданном порядке (если товар есть в каталоге, даже если поиск его не нашёл).
6. Пусто после всего: `emptyPage` → переадресация; иначе `emptyPopular` → эти товары с пометкой `fallback: 'popular'` и текстом «ничего не нашлось, вот популярное».

Подсказки под строкой поиска используют шаги 3–5 (без переадресаций: переадресация срабатывает только по Enter, когда браузер уже на странице поиска).

### Фильтры: опции фасета

`engine/facetrules.js`:

- `mergeValues(products, merge)` → копии товаров с заменёнными значениями (до `computeView`, один раз на загрузку).
- `virtualFacets(products, { onSale, inStock, texts })` → добавляет значения «On Sale» и «In Stock» как custom fields `__onSale`, `__inStock` с подписью из текстов. Товар со скидкой: `SalePrice < цена без скидки` (поля `PriceStr`/`RetailPriceStr` из файла); в наличии: не `isOutOfStock`.
- `orderFacetNames(names, order)` и `sortFacetValues(values, option)`.
- `computeView` получает `options`: для `match: 'all'` товар проходит, только если у него есть **все** выбранные значения; счёт значения при `all` считается вместе со своим фасетом (сужает).
- `select: 'single'`: в `app.js` выбор значения снимает остальные значения этого фасета; в разметке `type="radio"`.

### Тексты

`view/text.js`: `t(key)` возвращает текст владельца или английский по умолчанию. Ключи = английские строки, как они сейчас в коде. Все `view/*.js` берут строки через `t`.

## Data schema and migrations

Базы данных эпик не трогает. Меняется файл настроек магазина (JSON в хранилище FilterApp):

- `FilterSettings.Rules` (новый объект `MerchantRules`, сериализуется как есть). Старые файлы без поля читаются с `null` → нет правил, `rulesVersion` не пишется.
- `MerchantRulesBuilder.Build(MerchantRules)` → `{ json, version }`: нормализует, применяет пределы, сериализует без отступов, версия = 12 hex SHA-256.
- Откат: удалить поле в настройках; клиент без `rulesVersion` работает как раньше. Старый клиент `rules.json` не читает.

## Component and state flows

```mermaid
sequenceDiagram
  participant P as Страница поиска
  participant C as Клиент
  participant F as feeds/
  C->>F: index.json, all-products.json (как сейчас)
  C->>F: rules.json?v=… (если rulesVersion)
  F-->>C: правила или ошибка
  Note over C: ошибка/таймаут правил → правила пустые, поиск как в 1.11.0
  C->>C: redirectFor
  alt есть адрес
    C->>P: location.replace
  else
    C->>C: searchCatalog + applySearchRules
    C->>P: mountFilters
  end
```

Таймаут на файл правил: тот же, что на файлы каталога, и грузится параллельно; ждать правила дольше каталога нельзя.

## Invariants and decisions

### AD-20 — списки владельца в отдельном файле
- **Binds:** S-05..S-13, S-17, S-18, F-11..F-18, F-25, F-28.
- **Prevents:** рост тега конфига сверх предела Script Manager и перезапись тега на каждую правку.
- **Rule:** Списки владельца публикуются в `{feedsUrl}/rules.json`. Тег конфига содержит только `rulesVersion`.
- **Why:** файл кэшируется браузером по версии; тег остаётся маленьким.

### AD-21 — правила не ломают витрину
- **Binds:** все правила.
- **Prevents:** пустую или сломанную страницу из-за плохого правила или недоступного файла.
- **Rule:** Ошибка загрузки или разбора правил даёт пустые правила. Неверное поле отбрасывается, остальные действуют. Ошибка идёт в журнал клиента (`reportError`), страница работает как в 1.11.0.

### AD-22 — переадресация только на безопасный адрес и один раз
- **Binds:** S-07, S-08, S-09, S-17.
- **Prevents:** открытую переадресацию на чужие схемы и петли.
- **Rule:** Адрес начинается с `/` (не `//`) или с `https://`. Тот же запрос не переадресуется второй раз за 10 секунд в одной вкладке.

### AD-23 — закрепление сильнее поиска, исключение сильнее закрепления
- **Binds:** S-10..S-13.
- **Prevents:** закреплённый товар, который владелец же исключил из поиска.
- **Rule:** Порядок: исключения (товары, категории) → скрытия по запросу → закрепления. Исключённый товар не возвращается закреплением.

### AD-24 — значения сливаются до подсчёта
- **Binds:** F-16, F-11, F-15.
- **Prevents:** разные счётчики у «Grey» и «Gray» и ссылки в адресе на исчезнувшее значение.
- **Rule:** `mergeValues` работает один раз до `knownValues` и `computeView`. Адрес со старым значением приводится к новому через ту же карту.

### AD-25 — тексты по английскому ключу
- **Binds:** F-28.
- **Prevents:** расхождение ключей и текстов при правке разметки.
- **Rule:** Ключ текста равен английской строке по умолчанию. Неизвестный ключ в правилах игнорируется.

### AD-26 — по умолчанию поведение 1.11.0
- **Binds:** все.
- **Prevents:** изменение живых магазинов без действия владельца.
- **Rule:** Каждая новая возможность выключена, пока владелец её не задал. `perPage` по умолчанию 12, все фасеты ИЛИ, мультивыбор, раскрыты.

## Stack

Новых зависимостей нет. Клиент: тот же esbuild 0.25.0, MiniSearch 7.2.0, тесты `node --test`. Сервер: Newtonsoft.Json (уже есть), `System.Security.Cryptography.SHA256`.

## Spine impact and deferred

- План перехода: не меняется. Форма настроек в админке делается в `FilterApp/FilterApp.Web` (ASP.NET Core) после слияния порта; в этой ветке только модель, сборщик и публикация.
- Аналитика: вкладка владельца и отчёты в `feature/filter-analytics`. Совместимость: события трекера должны знать о виртуальных фасетах `__onSale`, `__inStock` и о переадресации поиска; это записано как вопрос для той ветки.
- Волна 2 (без сервера) сделана на витрине: точный артикул первым, скрытые счётчики, цвета образцов владельца, заглавные буквы в значениях,
  фасеты, скрытые в разделах каталога (`facets.hideIn`), исключённые из категорий товары (`facets.excludeProducts`), CSS владельца
  (`css`, текстом в `<style id="of-merchant-css">`, без `<`), ссылки владельца в подсказках (`search.links`), популярные запросы
  (`search.popularSearches`) и недавние запросы покупателя (`search.recentSearches`, только в его браузере, ключ `of-recent`, 5 штук),
  подписи «от» / «до» у диапазонов через тексты.

### Следующий этап: нужен свой сервер

Без своего сервера это не сделать: данные или вычисления живут не в браузере и не в WebDAV магазина.

| Возможность | Почему нужен сервер | Где делать |
|---|---|---|
| ИИ-поиск (смысл запроса, а не слова) | модель и ключи нельзя отдавать в браузер | отдельный сервис поиска |
| Поиск на сервере для больших каталогов | весь каталог в браузере тяжёл на десятках тысяч товаров | тот же сервис |
| Рейтинги и отзывы как фасет | данные отзывов в BigCommerce API, не в фиде | FurnitureService: добавить в фид |
| Метаполя и свои поля товара как фасеты | читаются через API с токеном | FurnitureService: добавить в фид |
| Конструктор фильтров (Filter Builder) в админке | форма и проверка правил | FilterApp.Web после порта |
| Обновление по вебхукам вместо расписания | приёмник вебхуков BigCommerce | FurnitureService / FilterApp.Web |
| Популярные, трендовые и пустые запросы по факту | нужна статистика запросов | ветка feature/filter-analytics (приём событий) |

Аналитика владельца (вкладка, отчёты A-01..A-08) и общая CRM по всем клиентам остаются в ветке `feature/filter-analytics`.

## Open questions

- Q-1 (Гус): кто пишет `rules.json` сразу после сохранения настроек? Сейчас файлы пишет задача FurnitureService по расписанию. Вариант по умолчанию: публикация при следующем запуске задачи и кнопка «Опубликовать сейчас» в админке.
- Q-1a: пока формы нет, правила кладутся в `settings.json` магазина вручную (поле `Rules`).
- Q-2 (Гус): тексты витрины по умолчанию английские; нужен ли готовый русский/другой набор?
- Q-3 (ветка аналитики): учесть виртуальные фасеты и переадресации в трекере.
