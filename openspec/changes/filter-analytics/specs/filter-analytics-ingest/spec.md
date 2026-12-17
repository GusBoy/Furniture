# Spec Delta

## Purpose

Как служба `OrangeFilters.Analytics` принимает события, защищается от мусора, хранит их в PostgreSQL, считает сводки и удаляет данные.

## ADDED Requirements

### Requirement: Batches are accepted only for known stores
Приём `POST /e` SHALL принимать тело до 32 КБ и до 50 событий. Он SHALL записывать события, только если ключ пачки принадлежит магазину с режимом `counts` или `full`, а заголовок `Origin` совпадает с доменом этого магазина или его адресом `*.mybigcommerce.com`. Ответ SHALL всегда быть 204 без тела, в том числе когда пачка отброшена.

#### Scenario: Wrong origin
- **WHEN** пачка с ключом orange5 приходит с `Origin: https://example.com`
- **THEN** ответ 204, в `analytics.event` ничего не записано

#### Scenario: Store switched off
- **WHEN** магазин переведён в `off`
- **THEN** не позже чем через 5 минут его пачки перестают записываться

### Requirement: Untrusted fields are normalised
Приём SHALL отбрасывать события с неизвестными именами и пачки с неизвестной версией `sv`, отбрасывать известных ботов по User-Agent, повторно маскировать `term`, обрезать строки по длинам схемы, ставить `received_at` по часам сервера, вычислять класс устройства из User-Agent и MUST NOT сохранять IP-адрес и строку User-Agent. В режиме `counts` приём SHALL отбрасывать `vid` и `sid`, даже если клиент их прислал.

#### Scenario: Counts mode with IDs
- **WHEN** магазин в `counts`, а пачка содержит `vid`
- **THEN** события записаны с `visitor_id` и `session_id` равными NULL

### Requirement: Ingest is protected from floods
Приём SHALL ограничивать число пачек на пару «IP + ключ» (по умолчанию 120 в минуту) и при недоступной базе держать в памяти не больше 10 000 событий, отбрасывая остальные. Сбой базы MUST NOT делать приём недоступным.

#### Scenario: Database restart
- **WHEN** PostgreSQL перезапускается на минуту
- **THEN** приём отвечает 204, события до лимита записываются после возврата базы

### Requirement: Events are stored in monthly partitions
События SHALL храниться в `analytics.event`, секционированной по месяцу `received_at`. Секции на 2 месяца вперёд SHALL создаваться заранее. Сырые события SHALL храниться текущий месяц и 3 полных прошлых, после чего секция удаляется целиком.

#### Scenario: Month rollover
- **WHEN** наступает 1 января
- **THEN** секция января уже существует, события пишутся без ошибок, секция сентября прошлого года удалена

### Requirement: Daily rollups feed the reports
Ночная задача SHALL пересчитывать `daily_store`, `daily_facet`, `daily_search`, `daily_zero` за вчера и позавчера, заменяя строки этих дней в одной транзакции. Сводки SHALL храниться 2 года. Повторный запуск за тот же день MUST давать те же числа.

#### Scenario: Late batch
- **WHEN** пачка за вчера пришла сегодня в 02:00
- **THEN** после ночного пересчёта она учтена в сводке за вчера

### Requirement: Data can be deleted on request
Служба SHALL удалять все события посетителя магазина по его ID и все данные магазина по команде из панели. Данные магазина SHALL удаляться автоматически через 30 дней после удаления приложения, если его не установили снова.

#### Scenario: Visitor deletion
- **WHEN** Гас удаляет посетителя orange5 по ID
- **THEN** в `analytics.event` нет строк с этим `visitor_id`, сводки не изменились

### Requirement: Duplicates do not distort reports
Приём SHALL не записывать пачку, `bid` которой уже был принят за последний час. Сводки и путь посетителя SHALL учитывать событие с одной парой `(page_view_id, seq)` один раз, даже если в сырых событиях оно записано дважды.

#### Scenario: Same batch twice
- **WHEN** пачка с одним `bid` пришла дважды за минуту
- **THEN** её события записаны один раз

#### Scenario: Duplicate after restart
- **WHEN** после перезапуска приёма одно событие записано дважды
- **THEN** в сводке за день оно посчитано один раз

### Requirement: Backpressure never blocks requests
Очередь записи SHALL быть ограниченной; при её заполнении новые события SHALL отбрасываться с учётом в метрике, а ответ приёма MUST NOT ждать базу. При остановке службы очередь SHALL дописываться в базу не дольше 20 с.

#### Scenario: Queue full
- **WHEN** база недоступна и в очереди 10 000 событий
- **THEN** новые пачки получают 204 сразу, `events_dropped` растёт

#### Scenario: Graceful stop
- **WHEN** службу останавливают с 500 событиями в очереди и база доступна
- **THEN** все 500 записаны до выхода

### Requirement: Health is visible
Служба SHALL отдавать `GET /health` и `GET /health/ready` (база доступна, секция следующего месяца есть, `DEFAULT` пуста) и метрики OpenTelemetry по приёму, записи, отброшенным событиям и задачам.

#### Scenario: Missing next partition
- **WHEN** до начала месяца 7 дней, а его секции нет
- **THEN** `/health/ready` отвечает «не готово» с причиной

### Requirement: Database roles are least-privilege
Приём SHALL работать под ролью, которая может только добавлять события и читать магазины; задачи, панель-чтение и панель-администрирование — под своими ролями (`design.md`, решение 5).

#### Scenario: Ingest cannot delete
- **WHEN** под ролью приёма выполняется `DELETE FROM analytics.event`
- **THEN** PostgreSQL отказывает в доступе
