# Tasks

## 1. Dev-сервер

- [x] 1.1 Написать `FurnitureFilter/GraphqlAdapter/tools/dev-server.mjs` (раздача фидов и CORS):
  - `GET /feeds/<путь>` из `<--feeds>/feeds/`, 404 для отсутствующих файлов и для выхода за папку;
  - заголовки `Access-Control-Allow-Origin: *`, `Access-Control-Allow-Private-Network: true`, `Access-Control-Allow-Headers: *`, `Cache-Control: no-store`;
  - OPTIONS → 204;
  - слушает `127.0.0.1:--port` (по умолчанию 5173).

  Проверка: `test/dev-server.test.js` на временной папке получает 200 с заголовками для `index.json`, 404 для `../package.json` и несуществующего файла, 204 на OPTIONS с `Access-Control-Request-Private-Network`.
- [x] 1.2 Добавить в dev-сервер `GET /orange-filters.js`:
  - пересборка через `node tools/build-storefront.mjs 0.0.0-dev`, когда mtime исходников (`Scripts/storefront/src/**`, `GraphqlAdapter/src/**`) новее `dist/orange-filters-0.0.0-dev.js`;
  - одна общая сборка на одновременные запросы;
  - при ошибке сборки ответ `console.error(...)` с текстом stderr.

  Проверка в `test/dev-server.test.js`: первый запрос даёт файл с `window.OrangeFiltersVersion = "0.0.0-dev"`; после `touch` исходника сборка повторяется (mtime результата растёт); два одновременных запроса запускают одну сборку.
- [x] 1.3 Добавить параметр `?cfg=<base64url JSON>`: перед клиентом дописывается строка, которая накладывает поля на `window.OrangeFiltersConfig`. Неверный `cfg` даёт `console.error` и клиент без переопределений. Проверка в тесте: ответ с `cfg` для `{"On":false,"synonyms":"couch, sofa"}`, выполненный в `vm` с заранее заданным `window.OrangeFiltersConfig = {On:true, feedsUrl:'x'}`, даёт `On === false`, синонимы из `cfg` и прежний `feedsUrl`.
- [x] 1.4 Добавить скрипт `"dev": "node tools/dev-server.mjs"` в `GraphqlAdapter/package.json` и при необходимости строку для `dist/orange-filters-0.0.0-dev.js` в `.gitignore`. Проверка: `npm run dev -- --feeds <папка>` печатает адрес, `curl -i http://localhost:5173/feeds/index.json` отдаёт 200 с CORS-заголовками, `npm test` зелёный.

## 2. Правила подмены

- [x] 2.1 Написать `FurnitureFilter/DevExtension/rules.js`: чистая функция `buildRules(settings)` (ES-модуль без `chrome.*`) по таблице из design.md. Правило скрипта (с `?cfg` только при непустых переопределениях), правило фидов только в режиме «Локально», правило бэкенда с `requestDomains` = прод-хосты и `initiatorDomains` = магазины. При `enabled: false` функция возвращает пустой список. Там же `normalizeSettings` (значения по умолчанию, адреса без `/` в конце, разбор списков). Проверка: `GraphqlAdapter/test/dev-extension-rules.test.js` покрывает выключено/включено, оба режима фидов, пустые и непустые переопределения, несколько хостов и магазинов. Каждый `regexFilter` проверяется на реальных адресах: `orange-filters-1.2.1.js` совпадает, `orange-filters-1.2.1.js.map` и чужой путь не совпадают. Подстановка `regexSubstitution` на этих адресах даёт ожидаемый URL.

## 3. Расширение

- [x] 3.1 Написать `manifest.json` (MV3, `background.service_worker: background.js`, `"type": "module"`, права из design.md, `action.default_popup`) и иконки 16/32/48/128. Проверка: chrome://extensions → «Загрузить распакованное» без ошибок и предупреждений.
- [x] 3.2 Написать `background.js`:
  - `updateDynamicRules` из `buildRules` на `onInstalled`, `onStartup` и `storage.onChanged`;
  - бейдж `DEV` по `tabs.onUpdated`/`onActivated` для вкладок с доменом из списка магазинов, если расширение включено.

  Проверка: после смены настроек `chrome.declarativeNetRequest.getDynamicRules()` в консоли service worker совпадает с `buildRules`; бейдж есть на orange5 и пропадает при выключении.
- [x] 3.3 Написать `popup.html`, `popup.css`, `popup.js` по макету из артефакта:
  - выключатель, адреса, списки, режим фидов;
  - JSON переопределений с проверкой перед сохранением: ошибка показывается, неверный JSON не сохраняется; предупреждение, если `cfg` длиннее 6000 символов;
  - светлая и тёмная тема по `prefers-color-scheme`.

  Проверка: настройки сохраняются и восстанавливаются после закрытия попапа; неверный JSON не попадает в `chrome.storage.local`.
- [x] 3.4 Добавить в попап статус вкладки через `chrome.scripting.executeScript({world:'MAIN'})`:
  - версия, kind, build, число товаров, «Из кэша»;
  - «клиент не найден», если `OrangeFiltersVersion` нет.

  И кнопки:
  - «Сбросить кэш фидов и перезагрузить»: `browsingData.remove({origins:[origin]}, {indexedDB:true})`, затем `tabs.reload`;
  - «Открыть без фильтров»: новая вкладка с `ignore=true`.

  Проверка на orange5:
  - статус совпадает с `window.OrangeFiltersResult` в консоли;
  - после сброса `fromCache === false`;
  - на вкладке с `ignore=true` фильтров нет.
- [x] 3.5 Написать `FurnitureFilter/DevExtension/README.md`:
  - установка;
  - запуск `npm run dev -- --feeds`;
  - что значит каждая настройка;
  - запрос Chrome Local Network Access;
  - требования к локальному бэкенду: OPTIONS, `Access-Control-Allow-Origin: *`, `Origin: null` после redirect;
  - сброс кэша.

  Проверка: по README с нуля поднимается всё, что нужно для задачи 4.1.

## 4. Проверка на живом магазине

- [ ] 4.1 Ручная проверка на orange5 в обычном Chrome со всеми подменами. Сценарии записать в `openspec/changes/storefront-dev-extension/check-orange5.md` с результатами:
  - скрипт с localhost и `OrangeFiltersVersion === '0.0.0-dev'`, фильтры нарисованы на категории и на странице поиска;
  - фиды «С магазина» идут с WebDAV, «Локально» с dev-сервера, build совпадает;
  - правка в `src`, перезагрузка: правка видна;
  - синтаксическая ошибка в `src`: ошибка сборки в консоли, тема как есть;
  - `{"On": false}` в переопределениях: фильтров нет;
  - выключатель OFF: продовый `orange-filters-1.2.1.js`, ни одного запроса на localhost;
  - другой сайт: подмен нет.
- [ ] 4.2 Проверка локального бэкенда: временный слушатель на `:8080` (Node-скрипт в scratchpad, отвечает на OPTIONS и пишет POST в консоль). В консоли страницы orange5 вызвать ошибку клиента (`window.dispatchEvent(new ErrorEvent('error', {filename: '.../orange-filters.js', message: 'dev check'}))`). Проверка: слушатель получил POST `/Home/LogFiltersError` с телом `message: 'dev check'`, на `bigapp.orange5.com` запросов нет. Какой `Origin` пришёл, записать в `check-orange5.md` и при расхождении поправить README.

## Workflow follow-up

- Архивировать изменение после проверки владельцем.
