# Spec Delta

## Purpose

Какие события фильтров собирает клиент витрины, когда и как отправляет, как учитывает режим магазина и согласие покупателя.

## ADDED Requirements

### Requirement: Collection follows the store mode
Клиент SHALL собирать события только при `On === true` и `analytics.mode` равном `counts` или `full` в `window.OrangeFiltersConfig`, при непустом `analytics.key`. При `off`, без блока `analytics`, при `navigator.webdriver === true` и при `ignore=true` в адресе клиент MUST NOT ничего отправлять и MUST NOT ничего записывать в хранилища браузера.

#### Scenario: Store in off mode
- **WHEN** в конфиге `analytics.mode: 'off'` и покупатель отмечает фильтр
- **THEN** запросов на адрес приёма нет, в `localStorage` и `sessionStorage` нет ключей `of_vid`, `of_sid`

#### Scenario: Old config
- **WHEN** конфиг магазина без поля `analytics`
- **THEN** клиент работает как 1.11.0 и ничего не отправляет

### Requirement: Visitor IDs only with consent in full mode
В режиме `full` клиент SHALL добавлять к пачке ID посетителя и сессии, только если на странице `window.OrangeFiltersAnalyticsConsent === true` (его ставит тег категории Analytics). Иначе пачка SHALL уходить без ID, и клиент MUST NOT создавать `of_vid` и `of_sid`. В режиме `counts` ID MUST NOT создаваться никогда. ID посетителя SHALL меняться через 13 месяцев, ID сессии — после 30 минут без событий.

#### Scenario: Shopper declined analytics
- **WHEN** режим `full`, покупатель отказался от Analytics в баннере, тег не загрузился
- **THEN** события уходят без `vid` и `sid`, в хранилищах браузера ничего нового

#### Scenario: Shopper accepted
- **WHEN** режим `full`, флаг согласия есть
- **THEN** пачка содержит `vid` (тот же при следующих визитах) и `sid`

#### Scenario: Storage throws
- **WHEN** `localStorage` бросает исключение (приватный режим)
- **THEN** события уходят без ID, страница работает

### Requirement: Filter actions are recorded
Клиент SHALL записывать события из `design.md`, решение 4: `list_view`, `filter_apply`, `filter_remove`, `filters_clear`, `range_apply`, `range_remove`, `sort_change`, `keyword`, `zero_results`, `more_products`, `page_change`, `facet_more`, `facet_search`, `product_click`, `search`, `suggest_pick`, `list_leave`, с полями оттуда. `filter_apply` и `filter_remove` SHALL содержать число товаров после действия. `zero_results` SHALL записываться, когда после изменения товаров стало 0, вместе с полным выбором. `keyword` и `facet_search` SHALL записываться после 1,5 с без ввода; `facet_search` MUST NOT содержать набранный текст.

#### Scenario: Apply then remove
- **WHEN** покупатель отмечает Color = Grey, через 4 с снимает фишку
- **THEN** записаны `filter_apply {f: 'Color', val: 'Grey', via: 'box', after: N}` и `filter_remove {f: 'Color', val: 'Grey', via: 'chip', held_ms: ~4000}`

#### Scenario: Dead end
- **WHEN** выбор Color = Grey и Material = Glass даёт 0 товаров
- **THEN** записан `zero_results {sel: 'Color=Grey|Material=Glass', last: 'filter_apply'}`

#### Scenario: Product opened
- **WHEN** покупатель с выбором Color = Grey щёлкает по 5-й карточке
- **THEN** записан `product_click {pid, pos: 5, sel: 'Color=Grey'}` до перехода

### Requirement: Events are sent in batches and never break the page
Клиент SHALL отправлять события пачками: при 20 событиях, через 5 с после первого неотправленного и при `pagehide` или `visibilitychange: hidden`, через `navigator.sendBeacon` с типом `text/plain`, иначе `fetch` с `keepalive`. Любая ошибка сбора или отправки MUST NOT прерывать обработку действия покупателя и MUST NOT попадать в журнал ошибок клиента чаще одного раза за страницу. Клиент MUST NOT ждать ответа приёма.

#### Scenario: Endpoint down
- **WHEN** адрес приёма недоступен
- **THEN** фильтры работают как обычно, в консоли нет необработанных ошибок

#### Scenario: Leaving the page
- **WHEN** покупатель уходит со страницы списка
- **THEN** `list_leave` и все неотправленные события уходят одной пачкой через `sendBeacon`

### Requirement: Sampling is decided once
При `analytics.sample` меньше 1 клиент SHALL решать «собирать или нет» один раз на сессию (в `counts` — на показ страницы) и MUST NOT отправлять часть событий одной сессии.

#### Scenario: Half sampling
- **WHEN** `sample: 0.5`
- **THEN** у каждой сессии либо все события, либо ни одного

### Requirement: Consent withdrawal and privacy signals are respected
Если флага согласия нет, а `of_vid` или `of_sid` уже есть в хранилищах, клиент SHALL удалить их и слать пачки без ID. При `navigator.globalPrivacyControl === true` режим `full` SHALL работать как `counts`.

#### Scenario: Shopper withdrew consent
- **WHEN** у покупателя есть `of_vid`, а при следующем визите флага согласия нет
- **THEN** `of_vid` и `of_sid` удалены, пачки без `vid`

#### Scenario: Global Privacy Control
- **WHEN** режим `full`, флаг согласия есть, `globalPrivacyControl` включён
- **THEN** пачки без `vid` и `sid`

### Requirement: Typed text is masked
В `term` событий `keyword` и `search` клиент SHALL заменять адреса e-mail на `[email]` и последовательности из 6 и более цифр на `[number]` до отправки.

#### Scenario: E-mail typed into search
- **WHEN** покупатель ищет «john@example.com sofa»
- **THEN** в событии `term = '[email] sofa'`

### Requirement: Only planned events are sent
Клиент SHALL отправлять только события и поля из `tracking-plan.json`, с версией схемы `sv`. Каждая пачка SHALL иметь `bid` (UUID v7), каждое событие — номер `q`, уникальный в пределах `pv`.

#### Scenario: Batch identity
- **WHEN** клиент отправляет две пачки с одной страницы
- **THEN** у них разные `bid`, а номера `q` событий не повторяются
