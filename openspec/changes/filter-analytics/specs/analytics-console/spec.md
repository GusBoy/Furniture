# Spec Delta

## Purpose

Своя панель (CMS) для аналитики фильтров: консоль Гуса по всем магазинам и вкладка «Analytics» владельца магазина. Какие экраны, кто что видит, чем можно управлять.

## ADDED Requirements

### Requirement: Two audiences, one set of reports
Экраны отчётов SHALL быть одними и теми же (библиотека `OrangeFilters.Analytics.Reports`) в двух местах:
- консоль `OrangeFilters.Console` — для администратора (Гус): все магазины и переключатель магазина;
- вкладка «Analytics» приложения в админке BigCommerce — для владельца магазина: только его магазин.

Во вкладке магазин SHALL определяться только по подписанному запросу BigCommerce или cookie сессии приложения; параметр магазина в адресе или форме MUST NOT менять магазин.

#### Scenario: Store owner tries another store
- **WHEN** владелец магазина A подставляет в адрес вкладки ID магазина B
- **THEN** показаны данные магазина A (или ошибка доступа), данных B нет

#### Scenario: Forged tab request
- **WHEN** запрос во вкладку приходит с `signed_payload_jwt`, подписанным не секретом приложения, или с истёкшим `exp`
- **THEN** вкладка не открывается, данных нет

### Requirement: Overview screen
Экран «Обзор» SHALL показывать за выбранный период (по умолчанию 30 дней): показы списков, долю сессий с фильтром, долю показов с нулём товаров, долю уходов без перехода в товар после фильтра, переходы в товар, поиски и поиски без результатов, с графиком по дням. В консоли над ним SHALL быть таблица магазинов: режим сбора, событий за сутки, время последнего события, версия клиента, доля тупиков.

#### Scenario: Store silent
- **WHEN** от магазина в режиме `counts` нет событий больше суток
- **THEN** в таблице магазинов он отмечен как «нет событий»

### Requirement: Filters screen
Экран «Фильтры» SHALL показывать по категории (или по всем): фасеты и значения с числом выборов, снятий, быстрых снятий (меньше 10 с), тупиков и переходов в товар после выбора; отдельным списком — фасеты, которые за период не выбрал никто (кандидаты на скрытие). Диапазоны SHALL показываться как самые частые интервалы цены и размеров.

#### Scenario: Unused facet
- **WHEN** за 30 дней в Living Room никто не выбрал фасет Weight
- **THEN** Weight в списке «не используются» с подсказкой, что его можно скрыть в настройках

### Requirement: Dead ends screen
Экран «Тупики» SHALL показывать сочетания фильтров, давшие ноль товаров (топ по числу показов), и сочетания, после которых покупатели уходили без перехода в товар.

#### Scenario: Frequent zero
- **WHEN** «Color=Grey|Material=Glass» дало ноль 40 раз за неделю
- **THEN** это сочетание в начале списка с числом 40

### Requirement: Search screen
Экран «Поиск» SHALL показывать запросы страницы поиска и поиска в категории: число, без результатов, исправленные.

#### Scenario: Zero-result term
- **WHEN** «sectional» искали 15 раз и всегда без результатов
- **THEN** запрос в списке «без результатов» с числом 15

### Requirement: Visitor paths screen
Экран «Посетители» SHALL показывать сессии с ID (только собранные в режиме `full` с согласием): время, устройство, число событий, был ли переход в товар; фильтры «закончилась тупиком», «без перехода в товар». Открытая сессия SHALL показывать шаги по порядку: что выбрал, что снял, сколько осталось товаров, что открыл. Владельцу магазина экран SHALL показываться, только если это разрешено в настройках консоли (вопрос Q-4 в `design.md`).

#### Scenario: Session timeline
- **WHEN** Гус открывает сессию посетителя orange5
- **THEN** видны шаги: «Living Room → Color: Grey (34) → Material: Glass (0) → снял Glass (34) → открыл товар #5»

#### Scenario: Counts-only store
- **WHEN** магазин в режиме `counts`
- **THEN** экран сообщает, что пути посетителей не собираются, и предлагает режим `full`

### Requirement: Store setup screen
Экран «Настройка магазинов» (только консоль) SHALL показывать воронку «установили → открыли → сохранили → включили фильтры», список «застряли» (установлено больше суток, фильтры не включены; последнее сохранение не удалось; «настройки не готовы» больше суток) и по каждому магазину — ленту действий в админке и историю настроек с разницей «до/после».

#### Scenario: Stuck store
- **WHEN** магазин установил приложение 3 дня назад и ни разу не сохранил настройки
- **THEN** он в списке «застряли» с причиной «нет сохранений»

### Requirement: Data management
Панель SHALL позволять: менять режим сбора магазина (`off`/`counts`/`full`) и долю выборки (в консоли — любой магазин, во вкладке — свой, и только режим); удалять данные посетителя по ID и все данные магазина (только консоль, с подтверждением); выгружать любой экран в CSV. Смена режима SHALL публиковать новый конфиг и тег согласия в Script Manager магазина и записывать `analytics_mode_changed`.

#### Scenario: Owner turns on full mode
- **WHEN** владелец выбирает `full` во вкладке
- **THEN** рядом показан текст, что пути посетителей собираются только при согласии в баннере магазина и что баннер — ответственность магазина; после сохранения в Script Manager есть тег `OrangeFilterAnalytics` категории Analytics

#### Scenario: CSV export
- **WHEN** на экране «Фильтры» нажата выгрузка
- **THEN** скачивается CSV с теми же строками и колонками, что на экране

### Requirement: Console sign-in is strong
Вход в консоль SHALL быть по ключу доступа (passkey) или по паролю с TOTP; вход только по паролю MUST NOT проходить. После 5 неудачных попыток вход SHALL блокироваться на 15 минут. Регистрации MUST NOT быть: администратор создаётся командой CLI.

#### Scenario: Password without second factor
- **WHEN** администратор вводит верный пароль и не вводит код TOTP
- **THEN** вход не выполнен

#### Scenario: Brute force
- **WHEN** пароль введён неверно 5 раз подряд
- **THEN** вход заблокирован на 15 минут, попытка записана

#### Scenario: Account without a second factor
- **WHEN** пользователь без включённого TOTP вводит верный пароль
- **THEN** вход не выполнен

#### Scenario: Recovery code works once
- **WHEN** администратор входит кодом восстановления
- **THEN** вход выполнен, а тот же код второй раз не подходит

#### Scenario: Passkey sign-in
- **WHEN** администратор добавил ключ доступа и входит по нему
- **THEN** вход выполнен без пароля и кода, в журнале записаны добавление ключа и вход по ключу

#### Scenario: Passkey on another site
- **WHEN** ответ ключа получен на странице с другим адресом
- **THEN** вход не выполнен

#### Scenario: Removed passkey
- **WHEN** администратор удалил ключ доступа
- **THEN** вход по этому ключу не выполнен, удаление записано в журнал

#### Scenario: Adding a passkey needs a fresh sign-in
- **WHEN** вход был больше 10 минут назад и администратор добавляет ключ
- **THEN** консоль просит войти снова, ключ не добавлен

### Requirement: Dangerous actions are confirmed and audited
Удаление данных посетителя или магазина и смена режима сбора SHALL требовать вход не старше 10 минут и SHALL записываться в журнал действий консоли (кто, когда, что, магазин). Журнал MUST NOT удаляться вместе с данными магазина.

#### Scenario: Delete store data
- **WHEN** администратор удаляет данные магазина
- **THEN** в журнале запись с магазином и временем; события магазина удалены, запись журнала осталась

#### Scenario: Stale sign-in
- **WHEN** администратор вошёл 2 часа назад и удаляет данные посетителя
- **THEN** консоль просит войти снова, данные не удалены; после входа он возвращается на страницу «Данные»

#### Scenario: Wrong confirmation
- **WHEN** при удалении данных магазина введён не его адрес
- **THEN** ничего не удалено, страница говорит, что адрес не совпал

#### Scenario: The visitor's ID is not kept
- **WHEN** администратор удаляет данные посетителя
- **THEN** в журнале записано, кто и сколько событий удалил, но не ID посетителя

### Requirement: Cross-client CRM

The console SHALL show every client store with a computed lifecycle stage (installed, configured, live, quiet, uninstalled), health flags (no events for over a day while collecting, token problem, failed saves, stuck), last owner activity and a four-week usage trend; a per-client timeline of admin events; an "needs attention" overview; and the owner's own notes and tags. Stage and health SHALL be computed from events, not stored. Notes, tags and mode requests SHALL be written to the audit log in the same transaction. The CRM SHALL hold no shopper personal data. The client card SHALL show the owner's e-mail read live from the app database; the analytics database and CSV exports SHALL NOT contain it.

#### Scenario: Stage from events
- **WHEN** a store has installed and never saved, another saved and had shopper events yesterday, and a third uninstalled
- **THEN** "All clients" shows them as installed, live and uninstalled

#### Scenario: Silent store needs attention
- **WHEN** a collecting store has had no shopper events for two days
- **THEN** the overview lists it under "needs attention" with that reason

#### Scenario: Client timeline
- **WHEN** the owner opens a client card
- **THEN** it lists that store's admin events in order with changed fields and no tokens, and shows the owner's e-mail from the app database

#### Scenario: Notes are audited
- **WHEN** the owner adds a note and a tag to a client
- **THEN** both show on the card and the audit log has an entry for each

### Requirement: Mode change from the console

The console SHALL request a store's analytics mode and sample rate after a fresh sign-in, keeping at most one pending request per store; FilterApp SHALL apply it through the store's settings file and tag publishing, then mark it applied or failed and emit `analytics_mode_changed` with `by = console`.

#### Scenario: Requested mode is applied
- **WHEN** the owner requests mode full at sample 0.5 and FilterApp applies pending requests
- **THEN** the store's settings show full at 0.5, the event is recorded and the card shows applied

### Requirement: Owner analytics tab

FilterApp SHALL show a store owner the overview, filters, dead ends and search screens for their own store only, chosen from the verified BigCommerce session and never from the address or form. Without an analytics connection string the tab SHALL say analytics is not connected and the rest of the app SHALL work.

#### Scenario: Own store only
- **WHEN** an owner opens the tab with a valid signed payload
- **THEN** only their store's data is shown and the address carries no store parameter
