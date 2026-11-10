# Spec Delta

## Purpose

Сервис выпускает и своевременно обновляет Storefront-токен для каждого магазина и публикует его в `settings.json`, чтобы клиентский код мог читать GraphQL витрины без правки темы.

## ADDED Requirements

### Requirement: Token issuance per store
Система SHALL выпускать для магазина read-only Storefront-токен через BigCommerce API, используя `access_token` приложения этого магазина, с ограниченным сроком жизни и списком разрешённых CORS-доменов, включающим все домены магазина (публичный и `*.mybigcommerce.com`).

#### Scenario: Token issued with all domains
- **WHEN** для магазина запрошен новый токен
- **THEN** токен выпущен с `expires_at` не более 14 суток и `allowed_cors_origins`, содержащим все домены, полученные из данных магазина

#### Scenario: Missing scope
- **WHEN** платформа отвечает 403 из-за отсутствия scope Storefront API Tokens
- **THEN** система пишет в лог понятную ошибку о недостающем scope, не прерывает обработку остальных магазинов и не меняет `settings.json`

### Requirement: Token published in settings.json
Система SHALL записывать `StorefrontToken`, `TokenExpires` и `ChannelId` в `settings.json` магазина (локальная копия и WebDAV) тем же способом, каким публикуются остальные настройки.

#### Scenario: Token written
- **WHEN** токен выпущен
- **THEN** `settings.json` на магазине содержит токен, срок его действия и идентификатор канала

#### Scenario: Merchant settings are preserved
- **WHEN** токен записывается в `settings.json`
- **THEN** остальные настройки (`On`, `SortingValue`, выбранные фасеты и диапазоны) не меняются

### Requirement: Token survives settings saves
Сохранение настроек мерчантом в приложении фильтров MUST NOT удалять и MUST NOT перезаписывать токен и срок его действия в `settings.json`.

#### Scenario: Merchant saves settings
- **WHEN** мерчант меняет флаг `On` или набор фасетов и сохраняет настройки
- **THEN** итоговый `settings.json` содержит прежние `StorefrontToken` и `TokenExpires`

### Requirement: Token rotation
Система SHALL перевыпускать токен, если срок его действия истекает менее чем через 2 суток или токена нет, и SHALL оставлять действующий токен без изменений в остальных случаях.

#### Scenario: Token near expiry
- **WHEN** ежедневный прогон видит токен, истекающий менее чем через 2 суток
- **THEN** выпускается новый токен и записывается в `settings.json`

#### Scenario: Token still valid
- **WHEN** ежедневный прогон видит токен со сроком больше 2 суток
- **THEN** токен не перевыпускается и `settings.json` не переписывается

### Requirement: Backward-compatible settings
Новые поля `settings.json` SHALL быть необязательными: клиенты и серверный код, не знающие о них, MUST продолжать работать с файлом без ошибок.

#### Scenario: Old client reads new settings
- **WHEN** живой клиент загружает `settings.json` с новыми полями
- **THEN** клиент работает так же, как с файлом без них

### Requirement: Token is not leaked into logs
Система MUST NOT записывать `access_token` приложения и выпущенный Storefront-токен в журналы в открытом виде.

#### Scenario: Install callback logging
- **WHEN** приложение обрабатывает OAuth-колбэк установки
- **THEN** в лог-файл не попадает `access_token`
