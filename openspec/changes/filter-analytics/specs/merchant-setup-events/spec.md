# Spec Delta

## Purpose

Какие действия владельцев магазинов в админке приложения записываются, чтобы видеть, как они настраивают фильтры и где застревают.

## ADDED Requirements

### Requirement: Admin actions are recorded
`FilterAppWeb` SHALL отправлять на приём (`POST /a`, серверный ключ) события `app_installed`, `app_uninstalled`, `app_opened`, `settings_viewed` (с признаком «настройки готовы»), `settings_saved` (список изменённых полей и итоговые значения: включены ли фильтры, число скрытых фасетов, включённые диапазоны, сортировка, число групп синонимов), `settings_save_failed` (причина), `token_problem`, `analytics_mode_changed`. Ошибка отправки MUST NOT мешать сохранению настроек и открытию приложения.

#### Scenario: Synonyms over the limit
- **WHEN** владелец сохраняет синонимы сверх лимита и видит ошибку
- **THEN** записано `settings_save_failed {reason: 'synonyms'}`

#### Scenario: Settings not ready
- **WHEN** владелец открывает приложение и видит «The filter settings are not ready yet»
- **THEN** записано `settings_viewed {ready: false}`

#### Scenario: Ingest down
- **WHEN** приём недоступен и владелец сохраняет настройки
- **THEN** настройки сохранены и опубликованы, как без аналитики

### Requirement: Settings history is kept
Каждое удачное сохранение SHALL записывать снимок настроек до и после и список изменённых полей. Снимки MUST NOT содержать `StorefrontToken`, `TokenExpires` и других учётных данных.

#### Scenario: Facet hidden
- **WHEN** владелец снимает галочку с фасета Material и сохраняет
- **THEN** в истории запись с `changed = {FiltersViewModels}`, в снимке «после» Material не отмечен, токена нет

### Requirement: Admin users are pseudonymous
Пользователь админки SHALL записываться как `user_hash` = HMAC-SHA256 от `store_hash:user_id` из подписанного запроса BigCommerce (store hash, потому что приложение знает магазин по нему). E-mail и имя пользователя MUST NOT храниться.

#### Scenario: Two users of one store
- **WHEN** два сотрудника магазина открывают приложение
- **THEN** у их событий разные `user_hash`, e-mail нигде не записан

### Requirement: Unsaved changes are noticed
Страница настроек SHALL отправлять `settings_left_unsaved`, если форма изменена и вкладку закрыли без сохранения.

#### Scenario: Closed without saving
- **WHEN** владелец меняет сортировку и закрывает вкладку
- **THEN** записано `settings_left_unsaved`
