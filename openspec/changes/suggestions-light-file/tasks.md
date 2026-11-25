# Tasks

Задачи, которые меняют прод, выполняются только с явного разрешения владельца.

## 1. Хранилище байтов

- [x] 1.1 `FurnitureFeed/Interfaces.cs`: `IFeedStore.WriteBytes(path, byte[], contentType)`; `LocalFeedStore`, `FurnitureService/Filter/WebDavFeedStore.cs` (через существующий `Send`) и тестовые хранилища (`FlakyStore`, `DavStub`) (design, решение 3). Проверка: проверки в `FurnitureService.Checks/FeedPublisherChecks.cs` — записанные байты читаются теми же (в том числе `1f 8b`, без BOM), `DavStub` получает тип `application/octet-stream` и тело без перекодировки, сбой загрузки бросает исключение. `dotnet run` зелёный

## 2. Лёгкий файл в сборке

- [x] 2.1 `FurnitureFeed/FeedLayout.cs`: `SuggestFile = "suggest.json.gz"`; новый сборщик файла подсказок в `FurnitureFeed/`: поля и порядок из design (решение 1), `categories` и `facets` по правилу клиента (без `Brand`, `Dimensions`, `Dimesnions`, `Weight`), сжатие gzip. Проверка: проверки — после распаковки `format`, `signature`, `fields`, столько же товаров в том же порядке и с теми же `id`, что в `all-products`; значения `categories` и `facets` по правилу; файл на 2022 товарах orange5 из фикстуры не больше 200 КБ
- [x] 2.2 `FurnitureFeed/FeedPublisher.cs`: писать файл в папку сборки до `index.json`. Проверка: проверки в `FeedPublisherChecks.cs` — файл есть в сборке, пишется до оглавления, сбой его загрузки даёт ошибку и прежнее оглавление, `format` и `signature` прежние, остальные проверки зелёные
- [x] 2.3 Контрольный файл (design, решение 5): `GraphqlAdapter/test/fixtures/orange5-suggest.sample.json` из `orange5-products.feed.json`. Проверка: C# проверка строит файл из той же фикстуры и сравнивает с контрольным (расхождение — провал); `dotnet run` зелёный

## 3. Клиент: лёгкий файл

- [x] 3.1 Новый модуль восстановления товаров из лёгкого файла (`src/search/lightproducts.js`): имена полей из `fields`, лишние пропускаются, неверная форма бросает ошибку (design, решение 4). Проверка: тесты в новом `test/storefront-light.test.js` — поля, порядок, `categories` и `facets` как `CustomField`, лишнее поле, битый файл
- [x] 3.2 `src/feeds.js`: `loadSuggestProducts({ feedsUrl }, { cache })` — полный файл из кэша, иначе лёгкий (кэш под `feed:<build>:suggest.json.gz`, распаковка `DecompressionStream` по первым байтам `1f 8b`, уже распакованный текст читается как есть), при отсутствии, ошибке или браузере без `DecompressionStream` — `loadAllProducts` (design, решения 2 и 4). Проверка: тесты в `test/storefront-feeds.test.js` по сценариям спеки (холодный старт без запроса полного файла, сборка без лёгкого файла, браузер без распаковки, полный файл уже в кэше, второй вызов из кэша, ответ уже распакован хостом)
- [x] 3.3 `src/suggestions.js` берёт товары через `loadSuggestProducts`; индекс по-прежнему под `search:<build>:v1`. Проверка: тесты в `test/storefront-suggestions.test.js` с подменой загрузчика (ошибка загрузки по-прежнему снимает обработчики), все прежние тесты зелёные
- [x] 3.4 Тест соответствия на контрольном файле: фразы `sof`, `gray sofa`, `couch` с синонимом, `B742`, `drser`, `zzqx` и ещё несколько — те же `ID` в том же порядке, то же число и то же исправление по лёгким и по полным товарам (спека: «The light file gives the same suggestions as the full file»). Проверка: тест в `test/storefront-light.test.js` зелёный

## 4. Сборка и проверка в браузере

- [x] 4.1 Собрать клиент `npm run storefront -- 1.10.0`. Проверка: `syntax ok`, `npm test` зелёный, `test/storefront-bundle.test.js` проходит
- [x] 4.2 Playwright на заглушке (`FurnitureFilter/DevExtension/e2e/search-suggestions.mjs`): заглушка отдаёт `suggest.json.gz`. Проверки: холодный старт не запрашивает `all-products.json`; лёгкий файл 404 — подсказки работают по полному; ответ уже распакован — работают; прежние проверки зелёные. Запуск: `PLAYWRIGHT_DIR=… node FurnitureFilter/DevExtension/e2e/search-suggestions.mjs 1.10.0`

## 5. Выкладка и замер

- [x] 5.1 С разрешения владельца: перепубликовать файлы orange5 (`LivePublish`, `FILTER_PUBLISH_LEGACY=no`). Проверка: в живой сборке есть `suggest.json.gz`, около 110 КБ, первые байты `1f 8b`; записаны `Content-Type`, `Content-Encoding` и размер из ответа хоста; живой клиент 1.9.0 работает (`/living-room/`, поиск `sofa`, `drser`)
- [x] 5.2 Замер на живом orange5 подменой клиента 1.10.0 (`search-suggestions-live.mjs`, Chrome с пустым профилем, три запуска): время от фокуса до первых подсказок на `sof` не больше 1,5 с; тёплый кэш; телефон. Проверка: итог и замеры записаны в `check-orange5.md`; если выше 1,5 с, записать фактическое и вернуться к решению (design, «Ожидаемое время»)
- [x] 5.3 С разрешения владельца: залить клиент 1.10.0 под именем `orange-filters-1.2.1.js`, копия 1.9.0 (`orange-filters-1.9.0.js`) для отката (WebDAV, Digest). Проверка: файл совпадает побайтно; живая проверка без подмен: `/living-room/`, поиск `sofa`, `drser`

## Workflow follow-up

- Архивировать после выкладки, вместе с `storefront-search-suggestions` (их требования здесь дополняются).
