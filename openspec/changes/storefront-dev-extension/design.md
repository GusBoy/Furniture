# Design

## Context

Мотивация и объём описаны в proposal.md, требования в `specs/storefront-local-testing/spec.md`. Здесь только то, что определяет подход.

- Клиент витрины 1.6.0 не обращается к API. Он читает `window.OrangeFiltersConfig`, который пишет inline-тег Script Manager в `head`. Затем грузит фиды `{feedsUrl}/index.json` и `{feedsUrl}/{build}/*.json` (по умолчанию `/content/OrangeFilters/feeds` на домене магазина) и кладёт их в IndexedDB `orangeFilters` с ключом `feed:<build>:<file>` (`GraphqlAdapter/src/cache.js`).
- Скрипт клиента подключает тег в футере. На orange5 это `/content/OrangeFilters/js/orange-filters-1.2.1.js` с WebDAV, и с 2026-11-17 по этому имени лежит сборка 1.6.0.
- Единственный запрос к бэкенду: `report.js` шлёт `fetch` POST JSON на `https://bigapp.orange5.com/Home/LogFiltersError`. Это CORS-запрос с preflight, без credentials. Ошибки ловятся по `e.filename.includes('orange-filters')`, и это совпадёт и с локальным адресом скрипта.
- Готовая логика подмены есть в `GraphqlAdapter/tools/browser-check-feeds.mjs` (`rewrite()`, обработчик `Fetch.requestPaused`), но она работает через CDP в headless Chrome.
- Сборку клиента делает `GraphqlAdapter/tools/build-storefront.mjs <version>`: esbuild через `npx`, результат в `dist/orange-filters-<version>.js`, проверка синтаксиса через `vm.Script`.

## Goals / Non-Goals

**Goals:**
- Подмена работает в обычном профиле Chrome разработчика, без флагов запуска и без жёлтой плашки отладки.
- Переопределения конфига применяются раньше `main()` клиента без гонок.
- Правила подмены считает одна чистая функция, её можно покрыть тестами в Node.
- Dev-сервер переиспользует существующую сборку. Второй способ собрать клиент не появляется.

**Non-Goals:**
- Горячая перезагрузка без обновления страницы.
- Подмена CSS и картинок (`/content/OrangeFilters/css`, `/img`): их клиент берёт с origin магазина. Если понадобится, это ещё одно правило по тому же образцу.
- Поддержка нескольких профилей настроек.

## Decisions

### 1. Подмена через `declarativeNetRequest` (dynamic rules)
Расширение держит три вида правил типа `redirect`. Правила пересобираются целиком (удалить все id, добавить новые) при каждом изменении настроек в `chrome.storage.local` и при старте service worker.

| id | Условие | Куда |
|---|---|---|
| 1 | `regexFilter: ^https://[^/]+/content/OrangeFilters/js/orange-filters-[^/?#]*\.js`, `requestDomains`: магазины, `resourceTypes: [script]` | `regexSubstitution: <dev>/orange-filters.js?cfg=<base64url>` (без `?cfg`, если переопределений нет) |
| 2 | только в режиме «Локально»: `regexFilter: ^https://[^/]+/content/OrangeFilters/feeds/(.*)`, `requestDomains`: магазины, `resourceTypes: [xmlhttprequest]` | `<dev>/feeds/\1` |
| 3 | `regexFilter: ^https?://[^/]+(.*)$`, `requestDomains`: прод-хосты, `initiatorDomains`: магазины, `resourceTypes: [xmlhttprequest, ping, other]` | `<backend>\1` |

Почему так: MV3 не даёт блокирующего `webRequest`. `chrome.debugger` (CDP, как в browser-check-feeds) умеет больше, но показывает плашку отладки на каждой вкладке и требует держать соединение. DNR работает декларативно, переживает перезапуск service worker и сохраняет метод и тело при redirect.

Отвергнуто: подменять `feedsUrl` в конфиге вместо правила 2. Правило не зависит от того, что написано в конфиге конкретного магазина, и работает и со старыми конфигами без `feedsUrl`.

### 2. Переопределения конфига приклеивает dev-сервер (`?cfg=`)
Правило 1 добавляет к адресу скрипта `cfg`: base64url от UTF-8 JSON переопределений. Dev-сервер ставит перед клиентом одну строку:
`(function(o){var c=window.OrangeFiltersConfig=window.OrangeFiltersConfig||{};for(var k in o)c[k]=o[k];})(<JSON>);`

Скрипт клиента выполняется после inline-тега конфига в `head`, поэтому переопределения гарантированно ложатся поверх настоящих значений и раньше `main()`.

Отвергнуто:
- content script в MAIN world с setter на `window.OrangeFiltersConfig`. Ему нужны настройки из `chrome.storage`, а читаются они асинхронно, так что inline-тег в `head` может выполниться раньше, чем они придут;
- `chrome.userScripts`: требует отдельного переключателя «Allow User Scripts» в Chrome;
- переписывание HTML, как в browser-check-feeds: DNR не умеет менять тело ответа.

Следствие: переопределения работают только вместе с локальным скриптом. Это и есть режим «включено», отдельного режима «продовый скрипт + переопределения» нет.

### 3. Dev-сервер пересобирает по запросу через `build-storefront.mjs`
`tools/dev-server.mjs` (только `node:http`, `node:fs`, `node:child_process`):
- На `GET /orange-filters.js` сравнивает максимальный mtime файлов в `Scripts/storefront/src/**` и `GraphqlAdapter/src/**` с mtime `dist/orange-filters-0.0.0-dev.js`. Если исходники новее, запускает `node tools/build-storefront.mjs 0.0.0-dev`.
- Одновременные запросы ждут одну и ту же сборку (общий Promise).
- Если сборка завершилась с ошибкой, сервер отдаёт `console.error("[orange-filters dev] build failed:\n" + <stderr>)` со статусом 200, чтобы ошибку было видно в консоли страницы.
- `GET /feeds/<путь>` отдаёт файлы из `<--feeds>/feeds/<путь>`, раскладка как у browser-check-feeds. Путь нормализуется, выход за пределы папки даёт 404.
- Ко всем ответам добавляются `Access-Control-Allow-Origin: *`, `Access-Control-Allow-Private-Network: true`, `Access-Control-Allow-Headers: *` и `Cache-Control: no-store`. На OPTIONS сервер отвечает 204.
- Сервер слушает только `127.0.0.1`, порт по умолчанию 5173 (`--port`).

Отвергнуто: `esbuild --watch`. Это второй способ сборки, расходящийся с `build-storefront.mjs` (MiniSearch, баннер, проверка синтаксиса). Пересборка по запросу занимает около секунды и делается только после правок.

### 4. Расширение: модули и права
- `rules.js` — чистая функция `buildRules(settings) -> Rule[]` (ES-модуль без `chrome.*`). Её импортируют `background.js` и Node-тесты (`GraphqlAdapter/test/dev-extension-rules.test.js`).
- `background.js` — service worker (`"type": "module"`). Подписан на `storage.onChanged` и `runtime.onInstalled`/`onStartup` и вызывает `updateDynamicRules`. По `tabs.onUpdated`/`onActivated` ставит бейдж `DEV` на вкладках с доменом из списка магазинов.
- `popup.js`:
  - читает и пишет настройки; JSON переопределений проверяется перед сохранением;
  - статус вкладки берёт через `chrome.scripting.executeScript({world: 'MAIN', func: () => ({ v: window.OrangeFiltersVersion, r: window.OrangeFiltersResult, c: !!window.OrangeFiltersConfig })})`;
  - «Сбросить кэш» вызывает `chrome.browsingData.remove({origins: [origin]}, {indexedDB: true})`, затем `tabs.reload`;
  - «Без фильтров» вызывает `tabs.create` с `ignore=true`.
- Права: `declarativeNetRequest`, `storage`, `scripting`, `tabs`, `browsingData`; `host_permissions: ["<all_urls>"]`. Правила всё равно ограничены доменами из настроек.

`browsingData` вместо `indexedDB.deleteDatabase('orangeFilters')` в странице: пока клиент держит соединение, удаление базы блокируется, а перезагрузка вкладки обрывает незавершённый запрос. `browsingData` удаляет базы origin вне страницы. Побочно сотрутся и чужие IndexedDB магазина, для разработки это допустимо.

### 5. Значения по умолчанию
Значения по умолчанию:
- `enabled: true`;
- `devServer: http://localhost:5173`;
- `backend: http://localhost:8080`;
- `prodHosts: ["bigapp.orange5.com"]`;
- `stores: ["orange5.mybigcommerce.com"]`;
- `feeds: "store"`;
- `overrides: ""`.

Адреса задаются без завершающего `/`. Попап нормализует их перед сохранением и проверяет, что это `http(s)://`.

## Risks / Trade-offs

- [Chrome Local Network Access: публичный сайт обращается к localhost, Chrome спрашивает разрешение] → один раз нажать «Разрешить» для домена магазина. Dev-сервер отвечает `Access-Control-Allow-Private-Network: true` на preflight. Описано в README и проверяется в задаче ручной проверки.
- [CORS-запрос к бэкенду после redirect на другой origin может прийти с `Origin: null`] → требование к локальному бэкенду в README: отвечать на OPTIONS и ставить `Access-Control-Allow-Origin: *` (credentials не используются). Проверяется отдельным сценарием с тестовым слушателем на `:8080`.
- [Кэш IndexedDB по build: локальные фиды с тем же build подхватятся из кэша] → кнопка «Сбросить кэш» и строка «Из кэша» в статусе попапа.
- [Dev-сервер и обычная сборка пишут одни промежуточные файлы `dist/client.bundle.js` и `dist/minisearch.min.mjs`] → они всегда перезаписываются целиком. Итоговые файлы разные (`0.0.0-dev` против `<version>`), поэтому `npm run storefront` после dev-сервера даёт тот же результат.
- [Длинный `cfg` в URL] → переопределения ограничены несколькими полями. Попап предупреждает, если base64 длиннее 6000 символов.
- [Расширение случайно останется включённым при обычном просмотре магазина] → бейдж `DEV` на вкладке и подмены только на доменах из списка.

## Migration Plan

Выкладки нет: расширение ставится локально через «Загрузить распакованное», dev-сервер запускается по требованию. Откат: удалить расширение или выключить выключатель. Прод, WebDAV и теги Script Manager не затрагиваются.
