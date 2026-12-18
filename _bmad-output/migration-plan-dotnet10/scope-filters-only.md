---
title: "Furniture: область v2 — переносим только фильтры"
version: 2.2.0
status: draft
created: "2026-12-17"
author: "Winston (bmad-agent-architect), headless"
decision: "Владелец, 2026-12-17 23:01 и 23:03 (голосом): переписать не всё, а только то, что связано с фильтрами; сначала добиться, чтобы цепочка фильтров собиралась и работала на .NET 10. 2026-12-18 00:00 (голосом): служба фильтров ставится на Linux-сервер, проверяем в Docker. 2026-12-18 08:50 (голосом): раз Linux, SQL Server не нужен — фильтры на PostgreSQL сейчас, в том же экземпляре, что аналитика"
---

# Область v2: только фильтры

## Итог

`dotnet build Filters.slnx -c Release` собирает всю цепочку фильтров на .NET 10 без единой ссылки на мебельный код:
0 ошибок, 156 тестов зелёные (FilterApp 102 + 12 сценариев BDD, служба фильтров 18, хранилище `filters` 14, перенос
данных 10). Служба фильтров — обычный .NET 10 хост без службы Windows, упакована в Linux-образ (`deploy/filter-service`)
и **не ходит в SQL Server**: магазины лежат в PostgreSQL, в схеме `filters` рядом со схемой `analytics` того же экземпляра.
Проверена целиком в Docker без SQL Server (`tools/filter-sandbox/run-docker.sh`: Postgres, миграция командой образа,
сборка фильтров, отчёт о прогоне в `filters.store`). Мебельная часть не удалена и не
откачена: она лежит в ветке как есть (фазы 4–6 — код готов, на паузе) и в своих решениях тоже собирается.

## Что относится к фильтрам

| Часть | Где | Состояние |
|---|---|---|
| Приложение BigCommerce (установка, настройки магазина, запуск сборки) | `FilterApp/*` | фаза 3, готово |
| Генератор файлов фильтров (чистая библиотека) | `FurnitureFeed` | фаза 2, готово |
| Сборка фильтров по магазинам и выгрузка на WebDAV (`FeedRun`, `FeedRunner`, `FilterBuilder`, `Init`, `WebDavFeedStore`, `FilterConfigPublisher`, `Storefront*`) | `FurnitureService/Filter/*` → карантин `Worker/FurnitureWorker.LegacyFilter` | новое: отдельный проект |
| Служба фильтров: задача `StartFilter` по таймеру `Orange5FilterAPI`, маршруты Work API `RunFilter`, `StatusFilter`, `GetFilterDomains` | `Worker/FurnitureWorker.FilterHost` | новое |
| `ScriptManager`, `WebDav`, `FilterSettings`, `SearchSynonymParser` | `FurnitureCommon/Filters` | фаза 1, общая библиотека |
| Клиенты BigCommerce, витринный JS и GraphQL-адаптер | `BigCommerceAPI`, `FurnitureFilter` | фаза 1 / без изменений (PV-4) |
| Магазины (бывшая `FilterAppSettingsBigCommerce`) | `Shared/Furniture.FilterStore`: таблица `filters.store` в PostgreSQL, миграции EF Core | новое (AD-F6); SQL Server — только источник для переноса |
| Перенос магазинов из SQL Server | `tools/filter-store-transfer` | новое, один раз при переключении |
| Панель статуса и перезапуска фильтров banner.orange5.com | `Admin/Admin.ClientWeb*` | фаза 6, код готов; входит в фильтры (Q-F1) |

**Не фильтры (на паузе, не удалено):** админка Furniture5, Shipper (фаза 4), мебельные задачи службы (импорт Ashley,
выгрузки в BigCommerce и Shopify, коробки `GetBoxes`), MotorStateDistr, фаза 7, перевод мебельных таблиц на PostgreSQL (фазы 9–12 общего плана).

## Архитектура

```mermaid
flowchart LR
  FA[FilterApp.Web] -->|RunFilter / StatusFilter| FH
  CW[ClientWeb панель] -->|StatusFilter / RunFilter| FH
  subgraph FH[FurnitureWorker.FilterHost]
    H[FurnitureWorker.Hosting] --> APP[FurnitureWorker.Application]
    H --> IF[Infrastructure.Filters: FilterJobBodies, LegacyFilterStores, LegacyFilterFeed]
    IF --> LF[LegacyFilter: FeedRun, FilterBuilder, WebDAV]
  end
  LF --> FEED[FurnitureFeed]
  IF --> DB[(PostgreSQL: filters.store)]
  FA --> DB
  AN[Консоль аналитики] -.->|filters_contacts| DB
  LF --> DAV[(WebDAV магазина content/)]
```

- **AD-F1 — Общий хостинг, два хоста.** Вся обвязка службы (настройки из старого config, NLog, служба Windows, адрес Kestrel,
  Work API, health, команды `--prepare-config` и `--run-once`) вынесена в `FurnitureWorker.Hosting`. Хост выбирает части через
  `WorkerHostParts`: полный `FurnitureWorker.Host` — все 37 задач и `GetBoxes`; `FurnitureWorker.FilterHost` — только
  `StartFilter` и маршруты фильтров. Один код, нет копии.
- **AD-F2 — Граница карантина.** Код фильтров из `FurnitureService` подключается в `FurnitureWorker.LegacyFilter` без
  изменений (вместе с `Helper/*` и тремя классами из `Code/`, которые ему нужны: `NotifyLog`, `HTMLHelper`, `Utils`).
  `FurnitureWorker.LegacyJobs` (мебель) ссылается на него, а не наоборот.
- **AD-F3 — План запуска знает, что умеет хост.** `StartupPlan` берёт имена задач хоста: служба фильтров не ставит мебельные
  задачи на таймер, а `--run-once FillComplexSku` для неё — неизвестная задача (код 2), ничего не запускается.
- **AD-F5 — Linux и Docker (2026-12-18).** Служба фильтров идёт на Linux-сервер в контейнере. `WorkerHostParts.WindowsService
  = false`: обычный generic host, останавливается по SIGTERM (`docker stop`), служба Windows не регистрируется (полный
  мебельный хост остаётся службой Windows). Образ `mcr.microsoft.com/dotnet/aspnet:10.0`, пользователь не root (`app`),
  порт 8080, писать можно только в `logs/` и `data/`. Файл настроек `FurnitureWorker.FilterHost.dll.config` монтируется
  только для чтения и в образ не попадает: `Dockerfile.dockerignore` пускает в сборку только проекты фильтров, ни одного
  `*.config` и `*.txt` из репозитория. Пути старого кода фильтров с `\\` заменены на `Path.Combine` (на Windows поведение то же).
- **AD-F6 — PostgreSQL для фильтров сейчас, в экземпляре аналитики (2026-12-18).** На Linux SQL Server не нужен, поэтому
  бывшая F3 вошла в F1. Схема `filters` в той же базе, что `analytics`, со своей историей миграций
  (`filters.__ef_migrations`) и своими ролями — те же правила, что в ветке аналитики: Npgsql 10.0.4, `postgres:17-alpine`,
  миграции EF Core только из SQL, группы NOLOGIN, владелец схемы `filters_owner`, права по колонкам. Служба входит
  логином из `filters_worker` (читать магазины, писать только `current_status`, `last_run_report`, `last_sync`), FilterApp —
  из `filters_app`, консоль аналитики получает `filters_contacts` (магазин, имя, домен, e-mail, без токенов). Миграции
  применяет команда `migrate` того же образа со строкой владельца; работающая служба строку владельца не получает.
  `store_id` уникален (одна запись на магазин; дубли старой таблицы при переносе отбрасываются, остаётся та же запись,
  которую выбирал старый код), установки сериализуются `pg_advisory_xact_lock`. Код фильтров читает магазины через
  `IFilterSettingsStore`; старый путь `FeedRun.Start()` на SQL Server оставлен для мебельной службы.
- **AD-F4 — Свои имя службы и файл настроек.** `FurnitureFilterWorker`, `FurnitureWorker.FilterHost.dll.config`
  (`--prepare-config <FurnitureService.exe.config>` пишет его рядом). Ключи и пароли не трогаем до фазы F4.

## Фазы

| Фаза | Действие | Ворота | Откат |
|---|---|---|---|
| **F0 Сборка** | `Filters.slnx`, служба фильтров, тесты. **Готово 2026-12-17** | — | revert |
| **F1 Служба фильтров на Linux-сервере** | PostgreSQL (один контейнер на фильтры и аналитику) и контейнер `filter-service` (`deploy/filter-service/docker-compose.yml`) на Linux-сервере рядом со старой службой Windows. `migrate`, `create-logins.sql`, загрузка магазинов из CSV-выгрузки всей таблицы `load-stores.sh` (решение владельца 2026-12-18; `filter-store-transfer` — запасной путь), FilterApp в то же окно переключается на `ConnectionStrings:Filters`. Сначала без таймера `StartFilter`: проверка через `RunFilter` на одном магазине. Потом в старой службе пустой `Orange5FilterAPI` выключает таймер фильтров (`SSettings` вернёт «никогда»), у новой — время `StartFilter`; `ServiceApiUrl` FilterApp и ClientWeb — на адрес Linux-сервера. Мебельные задачи остаются в старой службе на .NET 4.8 | Docker на сервере; с него доступны API BigCommerce и WebDAV магазинов; SQL Server нужен один раз, для переноса; Postgres доступен FilterApp; порт 8080 открыт для FilterApp и ClientWeb (Q-F2) | вернуть `Orange5FilterAPI`, `ServiceApiUrl` и строку FilterApp, `docker compose down filter-service`; магазины, установленные после переноса, вернуть руками |
| **F2 FilterApp и ClientWeb** | Выкладка фазы 3 и панели ClientWeb | F1 стабильна 7 дней | путь IIS |
| ~~F3 PostgreSQL для фильтров~~ | **Вошла в F1 (AD-F6), код готов 2026-12-18** | — | — |
| **F4 Секреты хостов фильтров** | Как фаза 8, но только для FilterApp, службы фильтров и ClientWeb. **Только после «да» владельца** | F2 | — |

## Компромиссы

- Общие библиотеки остаются `net48;net10.0`, пока мебельная часть живёт на .NET 4.8. Цена: двойная сборка и ограничения
  API; выгода: старую службу не трогаем.
- В службе фильтров есть пустой кэш коробок (`NoSkuBoxes`), потому что оркестратор общий; `GetBoxes` и проверка
  готовности кэша не регистрируются.
- Настройки службы в Docker — по-прежнему старый `.dll.config`, смонтированный файлом, а не переменные окружения. Так ключи
  остаются где были до F4 и код фильтров не меняется; цена — файл на сервере надо положить руками (`--prepare-config`).
- Docker, а не systemd: один образ для проверки и для сервера, откат одной командой. Для systemd хватит
  `dotnet FurnitureWorker.FilterHost.dll` в unit-файле — служба уже не зависит от Windows.
- В образе службы ещё лежит сборка `FurnitureDatabase` с Microsoft.Data.SqlClient: её тянет старый код фильтров
  (`FeedRun.Start()` без аргументов и мёртвые вызовы в `FilterBuilder`). Соединений с SQL Server служба не открывает (песочница
  идёт вообще без SQL Server); выкинуть сборку — после того как мебельная служба перестанет звать `FeedRun.Start()`.
- `last_sync` — `timestamp` без пояса, как старый `DateTime.Now` сервера: значения переносятся как есть. Перевести на
  `timestamptz` — когда старая служба Windows перестанет писать эту колонку.
- `store_id` уникален, хотя в старой таблице дубли были возможны: две записи одного магазина больше не появятся, перенос
  говорит, сколько дублей пропустил.
- Старый код фильтров по-прежнему синхронный и пишет в лог через `Program.LogIt`; переписывать его вне этой области.

## Открытые вопросы

| ID | Вопрос | Предложение |
|---|---|---|
| **Q-F2 — Сеть Linux-сервера** | Доступен ли порт службы для FilterApp и ClientWeb, и Postgres — для FilterApp (если FilterApp не на этом сервере). SQL Server нужен только инструменту переноса, один раз, логином SQL | Проверить на сервере до F1; Postgres наружу только по частному адресу и с TLS |
| **Q-F4 — Ветка аналитики** | Консоль аналитики (`StoreContacts`) берёт e-mail владельцев из SQL Server (`ConnectionStrings:AppDatabase`). После F1 им место в `filters.store` через роль `filters_contacts`, и Microsoft.Data.SqlClient консоли не нужен. В ветке аналитики нет docker-compose: её схема мигрирует в базу `orange5` этого compose | Переделать `StoreContacts` на Postgres в ветке аналитики (пока не трогал) |
| **Q-F3 — FilterApp и ClientWeb тоже на Linux?** | Они уже на ASP.NET Core и могут жить в контейнерах за nginx; сейчас план F2 — IIS | Решить после F1 |
| **Q-F1 — ClientWeb** | Закрыт 2026-12-17: владелец — панель banner.orange5.com входит в фильтры, раз она уже перенесена и много работы не требует. Оставлена как есть | — |
