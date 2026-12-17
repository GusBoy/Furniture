---
title: "Furniture: область v2 — переносим только фильтры"
version: 2.0.0
status: draft
created: "2026-12-17"
author: "Winston (bmad-agent-architect), headless"
decision: "Владелец, 2026-12-17 23:01 и 23:03 (голосом): переписать не всё, а только то, что связано с фильтрами; сначала добиться, чтобы цепочка фильтров собиралась и работала на .NET 10"
---

# Область v2: только фильтры

## Итог

`dotnet build Filters.slnx -c Release` собирает всю цепочку фильтров на .NET 10 без единой ссылки на мебельный код:
0 ошибок, 116 тестов зелёные (FilterApp 95 + 12 сценариев BDD, служба фильтров 9). Мебельная часть не удалена и не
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
| Таблица настроек магазинов `FilterAppSettingsBigCommerce` | `FurnitureDatabase/FilterAppSettingsSql.cs` | единственная таблица фильтров |
| Панель статуса и перезапуска фильтров banner.orange5.com | `Admin/Admin.ClientWeb*` | фаза 6, код готов; входит в фильтры (Q-F1) |

**Не фильтры (на паузе, не удалено):** админка Furniture5, Shipper (фаза 4), мебельные задачи службы (импорт Ashley,
выгрузки в BigCommerce и Shopify, коробки `GetBoxes`), MotorStateDistr, фаза 7, перевод всего приложения на PostgreSQL.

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
  LF --> DB[(FilterAppSettingsBigCommerce)]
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
- **AD-F4 — Свои имя службы и файл настроек.** `FurnitureFilterWorker`, `FurnitureWorker.FilterHost.dll.config`
  (`--prepare-config <FurnitureService.exe.config>` пишет его рядом). Ключи и пароли не трогаем до фазы F4.

## Фазы

| Фаза | Действие | Ворота | Откат |
|---|---|---|---|
| **F0 Сборка** | `Filters.slnx`, служба фильтров, тесты. **Готово 2026-12-17** | — | revert |
| **F1 Выкладка службы фильтров** | Вторая служба `FurnitureFilterWorker` рядом со старой. В старой службе пустой `Orange5FilterAPI` выключает таймер фильтров (`SSettings` вернёт «никогда»); `ServiceApiUrl` FilterApp и ClientWeb — на новую службу. Мебельные задачи остаются в старой службе на .NET 4.8 | Hosting Bundle 10 на сервере (Q-5) | вернуть `Orange5FilterAPI` и `ServiceApiUrl`, остановить новую службу |
| **F2 FilterApp и ClientWeb** | Выкладка фазы 3 и панели ClientWeb | F1 стабильна 7 дней | путь IIS |
| **F3 PostgreSQL для фильтров** | Только таблица `FilterAppSettingsBigCommerce` в своей схеме (рядом со схемой аналитики), репозиторий FilterApp на Npgsql | F2 | обратная строка подключения |
| **F4 Секреты хостов фильтров** | Как фаза 8, но только для FilterApp, службы фильтров и ClientWeb. **Только после «да» владельца** | F2 | — |

## Компромиссы

- Общие библиотеки остаются `net48;net10.0`, пока мебельная часть живёт на .NET 4.8. Цена: двойная сборка и ограничения
  API; выгода: старую службу не трогаем.
- В службе фильтров есть пустой кэш коробок (`NoSkuBoxes`), потому что оркестратор общий; `GetBoxes` и проверка
  готовности кэша не регистрируются.
- Старый код фильтров по-прежнему синхронный и пишет в лог через `Program.LogIt`; переписывать его вне этой области.

## Открытые вопросы

| ID | Вопрос | Предложение |
|---|---|---|
| **Q-F1 — ClientWeb** | Закрыт 2026-12-17: владелец — панель banner.orange5.com входит в фильтры, раз она уже перенесена и много работы не требует. Оставлена как есть | — |
