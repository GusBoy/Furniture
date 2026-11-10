# Proposal

## Why

Данные фильтров сейчас строит генератор `FurnitureService` (`FilterBuilder`): он обходит REST API BigCommerce, пишет ~2000 JSON-файлов на магазин и заливает их по WebDAV. Это дорого и хрупко: файлы устаревают между прогонами, до 24 МБ на категорию, а `ProductIds` указывают на позиции вместо товаров (по замеру 26.7% ссылок битые). Storefront GraphQL отдаёт те же данные свежими и без файлов, но живой клиент `filterOrangeAppCat5.js` ожидает ровно формат фида. Нужен слой, который выдаёт этот формат из GraphQL, чтобы для покупателя ничего не менялось.

## What Changes

- Новый адаптер (JS): ответ Storefront GraphQL → объект формата фида категории (`CustomFilds` + `ProductsView`) и формата `ProductsViewAll.json`. Порт логики `fillProduct` / `setDimensions` из генератора (размеры из текстового поля `Dimensions`, `monthly price`, фасеты `Brand` и `Category`, строковые цены, дедупликация, отбраковка товаров без картинки).
- `ProductIds` в выходе адаптера содержат правильные позиции в `ProductsView`.
- Офлайн-инструмент сравнения: берёт категорию из GraphQL, прогоняет через адаптер и сравнивает с настоящим `_<slug>.json` с витрины; отчёт по всем категориям orange5.
- Сервис выпуска и ротации Storefront-токена в `FurnitureService` (по OAuth `access_token` из БД), запуск в ежедневном прогоне генератора.
- Поля `StorefrontToken`, `TokenExpires`, `ChannelId` в общей модели `FilterSettings`, чтобы токен попадал в `settings.json` и не затирался сохранением из `FilterAppWeb`.
- Исходник живого клиента `filterOrangeAppCat5.js` (3610 строк) коммитится в репозиторий: сейчас его нет ни в одном git-репозитории.
- Спайк: проверка scope `store_storefront_api`, лимита `first` и сложности запроса на реальном токене orange5.

Не входит (отдельные изменения): доставка JS на витрины и переключение клиента на GraphQL, замена клиента на `orange-filters`, исправление индексов и отладочной строки `35iats0avz` в генераторе, GraphQL-поиск вместо подстроки по `ProductsViewAll.json`, удаление старых фидов.

Поведение для покупателя в этом изменении **не меняется**: фиды и клиент работают как раньше.

## Capabilities

### New Capabilities
- `storefront-feed-adapter`: преобразование ответов Storefront GraphQL в формат фида категории и `ProductsViewAll`, совместимый с живым клиентом, и проверка паритета с реальными фидами.
- `storefront-token-provisioning`: выпуск, хранение в `settings.json` и ротация Storefront-токена по магазинам.

### Modified Capabilities

Нет: в `openspec/specs/` пока нет ни одной спецификации.

## Impact

- `FurnitureService/Filter/` — вызов сервиса токена из ежедневного прогона (`FilterBuilder.Start`), новый `StorefrontTokenService`.
- `BigCommerceAPI/BcApi.cs` — методы `POST /v3/storefront/api-token` и `GET /v2/store`.
- `FurnitureCommon/Filters/FilterSettings.cs` — три новых поля; общая модель для `FilterAppWeb` и генератора, обратно совместима (старые клиенты игнорируют неизвестные поля JSON).
- `FurnitureFilter/` — новая папка адаптера (JS, тесты, node-инструмент сравнения) и исходник живого клиента.
- Внешние условия: scope Storefront API Tokens у приложения (если выключен, нужна переавторизация на магазинах), доступ к `access_token` orange5 для спайка.
- Сеть: дополнительные запросы к `api.bigcommerce.com` раз в сутки на магазин; для покупателя трафик не меняется.
