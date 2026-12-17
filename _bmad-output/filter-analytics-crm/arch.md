---
title: "Аналитика владельца и CRM: техническое решение"
template: arch-epic
label: "Epic Technical Design"
version: 1.1.0
status: draft
created: "2026-12-17"
updated: "2026-12-17"
author: "Winston (bmad-agent-architect), headless"
sources:
  - _bmad-output/filter-analytics-crm/brief.md
  - openspec/changes/filter-analytics/design.md (решения 1–28)
  - _bmad-output/migration-plan-dotnet10.md (AD-1…AD-19)
  - FilterApp/* и Shared/BigCommerce.Apps на ветке feature/dotnet10-bmad (2b7c7e6)
  - Analytics/* на ветке feature/filter-analytics (7a0ea3f)
---

# Аналитика владельца и CRM: техническое решение

## Table of Contents

- Context and inherited spine
- Codebase grounding
- Story seam contracts
- Data schema and migrations
- Component and state flows
- Invariants and decisions
- Stack
- Spine impact and deferred
- Open questions

## Context and inherited spine

Наследуется из плана перехода на .NET 10 (AD-1…AD-19, только чтение) и из `design.md` аналитики (решения 1–28). Ключевое: события в своём PostgreSQL (схема `analytics`), роли БД `analytics_app/jobs/read/admin`, библиотека отчётов `OrangeFilters.Analytics.Reports` (Razor-компоненты, статический рендер, без встроенных скриптов) подключается хостами, «кто какие магазины видит» решает хост.

Работа идёт на ветке `feature/filter-analytics-net10`: она создана от `feature/dotnet10-bmad` (2b7c7e6) и в неё слита `feature/filter-analytics` (7a0ea3f) без конфликтов. Ветку переноса не трогаем; когда перенос пойдёт дальше, его новые коммиты вливаются сюда (merge, не rebase).

## Codebase grounding

- **FilterApp.Web** (ASP.NET Core MVC, .NET 10): вход по `signed_payload_jwt` (`Shared/BigCommerce.Apps/Auth/SignedPayloadVerifier`), cookie сессии `__Host-filterapp` с claim `bc_store` (`StoreSessionPrincipal`), магазин никогда не берётся из формы; CSP `frame-ancestors` админки BigCommerce; antiforgery глобально. Use case'ы `InstallApp`, `OpenSettings`, `SaveSettings`, `UninstallApp`; публикация тегов — `BigCommerceStorefrontSetup` через общий `FurnitureService/Filter/FilterConfigPublisher.cs` (уже умеет тег согласия и режим после слияния).
- **Старый FilterAppWeb** (MVC 5): события админки (`AdminTracker`, `AdminEvents`), переключатель режима и `settings_left_unsaved` — их нужно перенести в FilterApp.Web, иначе после переключения на новый хост события пропадут.
- **Консоль** (`OrangeFilters.Console`, Razor Pages): список магазинов, отчёты по магазину, «Настройка магазинов» (застрявшие), «Состояние», удаление данных, журнал действий, вход паролем с кодом и ключом доступа.
- **Данные**: `analytics.store (store_id, domain, store_hash, mode, sample_rate, time_zone, created_at, uninstalled_at)`, `admin_event (store_id, user_hash, at, name, props)`, `daily_store` и другие сводки, `settings_history`, `audit_log`.

## Story seam contracts

| Шов | Контракт |
|---|---|
| FilterApp → приём `/a` | `IAdminEvents` в `FilterApp.Application` (installed, uninstalled, opened, saved(before, after), save_failed, token_problem, left_unsaved, analytics_mode_changed). Реализация в Infrastructure: тела строит тот же `AdminEvents` (файл подключается ссылкой, как сейчас в `Analytics.Specs`), отправка через ограниченную очередь (`Channel`, при переполнении событие отбрасывается и считается в метрике) и фоновый сервис с `HttpClient` (таймаут 2 с, без повторов). Админка никогда не ждёт приём и не падает из-за него. |
| FilterApp → публикация | `FilterScriptOptions` получает `AnalyticsEndpoint`; `PublishConfigAsync` передаёт его в `FilterConfigPublisher` (тег согласия и режим). |
| Вкладка владельца | `GET /analytics/{screen}` в FilterApp.Web, `[Authorize]`, магазин = `StoreSessionPrincipal.StoreOf(User)` → `store_id` по `analytics.store.store_hash`. Компоненты библиотеки отчётов; строка подключения под ролью `analytics_read`. Параметра магазина в адресе нет. Смена режима владельцем — существующая форма настроек (одно место правды: файл настроек магазина), событие `analytics_mode_changed`. |
| Консоль → смена режима (5.3.1) | Консоль не держит токенов BigCommerce. Консоль пишет запрос в `analytics.mode_request (store_id, mode, sample_rate, requested_by, requested_at, applied_at, result)` и журнал действий; FilterApp.Web (фоновый сервис, раз в минуту) применяет запрос: меняет файл настроек, публикует теги, отмечает `applied_at/result`, шлёт `analytics_mode_changed` с `by: console`. Карточка клиента показывает «ждёт применения / применено / ошибка». |
| CRM-запросы | `ClientQueries` в библиотеке отчётов (рядом с `ReportQueries`): этап, здоровье, последняя активность, тренд 4 недели, лента клиента, обзор. Только чтение под `analytics_read`. |
| Контакт владельца | `IStoreContacts.FindAsync(storeHash)` в консоли: e-mail владельца из базы приложения (SQL Server, сейчас; PostgreSQL после фаз 9–12), только чтение, отдельная строка подключения с правом SELECT на одну таблицу. Без строки подключения карточка пишет «контакт недоступен». |
| Заметки и метки | `analytics.client_note (id, store_id, author, at, text)` и `analytics.client_tag (store_id, tag)`; пишет консоль под `analytics_admin`, каждое изменение — в `audit_log`. |

## Data schema and migrations

Аддитивные SQL-миграции в `OrangeFilters.Analytics.Data` (тот же механизм, что сейчас):

- `ClientNotes`: `client_note`, `client_tag` (FK на `store`, удаляются вместе с данными магазина и ночной задачей удаления).
- `ModeRequests`: `mode_request` с ограничением «не больше одного неприменённого запроса на магазин» (частичный уникальный индекс по `store_id WHERE applied_at IS NULL`).
- Права: `analytics_admin` — INSERT/UPDATE/DELETE на `client_*`, INSERT на `mode_request`; новая роль-логин FilterApp для применения запросов — SELECT/UPDATE `mode_request` (только `applied_at`, `result`); `analytics_read` — SELECT на всё новое.
- Этап и здоровье **вычисляются запросом**, а не хранятся: источник правды — события и сводки; так не нужно синхронизировать статус.

Этапы: `installed` (есть установка, нет сохранений) → `configured` (сохранил настройки, фильтр включён) → `live` (события покупателей за последние 7 дней) → `quiet` (было `live`, нет событий 7+ дней) → `uninstalled`. Здоровье — список флагов: нет событий больше суток при режиме не `off`, проблема с токеном за 7 дней, ошибки сохранения за 7 дней, «застрял» (как в решении 25).

## Component and state flows

```mermaid
flowchart LR
  BC[Админка BigCommerce] -->|signed_payload_jwt| FA[FilterApp.Web]
  FA -->|POST /a, фоновая очередь| ING[Приём аналитики]
  FA -->|Script Manager: конфиг, тег согласия| BC
  ING --> PG[(PostgreSQL analytics)]
  FA -->|вкладка Analytics, analytics_read| PG
  CON[Консоль Гаса: CRM] -->|ClientQueries, analytics_read| PG
  CON -->|заметки, метки, запрос режима, analytics_admin| PG
  FA -->|применяет mode_request| PG
```

## Invariants and decisions

- **INV-1** Во вкладке владельца магазин определяется только сессией после проверенного `signed_payload_jwt`; адрес, форма и заголовки его не меняют.
- **INV-2** Админка магазина работает одинаково, когда приём медленный, недоступен или не настроен.
- **INV-3** Режим сбора меняется только через файл настроек магазина и публикацию тегов (одно место правды); консоль лишь просит.
- **INV-4** В CRM нет персональных данных покупателей. E-mail владельца показывается в карточке (Q-CRM-1, решено), но читается из базы приложения на лету (`IStoreContacts` в консоли, строка подключения только для чтения к таблице магазинов) и в аналитическую базу не попадает; выгрузка CSV e-mail не содержит.
- **INV-5** Любое изменение из консоли (заметка, метка, запрос режима) — запись в `audit_log` в той же транзакции.
- **D-1** CRM — экраны консоли, а не отдельный сервис: один вход (пароль с кодом, ключ доступа), одна база, одна библиотека отчётов.
- **D-2** Вкладка владельца живёт в FilterApp.Web (не в консоли): вход и сессия магазина там уже есть, консоль остаётся только для Гаса.
- **D-3** Применение запроса режима — в FilterApp.Web, потому что только он знает токены магазина (SQL Server). После фаз 9–12 (PostgreSQL) это можно упростить.

## Stack

.NET 10, ASP.NET Core MVC (FilterApp.Web) и Razor Pages (консоль), Razor-компоненты статического рендера, Npgsql 10, PostgreSQL 17. Тесты: xUnit v3, Reqnroll (BDD, шаги по-русски для аналитики), Testcontainers, WebApplicationFactory. Без новых сторонних пакетов.

## Spine impact and deferred

- Не меняет AD плана перехода. Добавляет в FilterApp.Web зависимость от PostgreSQL аналитики (строка подключения `analytics_read` + отдельная для применения запросов), необязательную: без строки подключения вкладка показывает «аналитика не подключена», а приложение работает.
- Отложено: оповещения Гасу, email владельца в карточке (Q-CRM-1), «Посетители» для владельцев (Q-4), функции уровня FreshClick без аналитики (отдельная задача).

## Open questions

- Q-CRM-1, Q-CRM-2 — см. brief.
- Q-CRM-3. Сервер: FilterApp.Web и консоль на одной машине с PostgreSQL или FilterApp ходит к базе по сети? От этого зависит, как защищать подключение (TLS, firewall) — решаем при выкладке (6.1).
