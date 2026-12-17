---
title: "Furniture: переход с .NET Framework 4.8 на .NET 10"
template: migration-plan
version: 2.0.0
category: risk-and-ops
status: draft
created: "2026-12-17"
updated: "2026-12-17"
author: "Winston (bmad-agent-architect), headless"
sources:
  - FurnitureWebApp.sln и все *.csproj / packages.config
  - FurnitureService/RunIt.cs, FurnitureService/Program.cs
  - FurnitureDatabase/Util.cs, FurnitureDatabase/DatabaseService.cs
  - */Properties/PublishProfiles/*.pubxml
  - FurnitureFeed/README.md, FurnitureFilter/GraphqlAdapter/README.md
  - openspec/changes/* (состояние на 2026-12-17)
  - *.sql в корне репозитория, FurnitureDatabase/FilterAppSettingsSql.cs (инвентарь T-SQL для фаз 9–12)
---

# Furniture: переход с .NET Framework 4.8 на .NET 10

> **Область v2 (2026-12-17, решение владельца):** переносим только фильтры. Подробно — [scope-filters-only.md](scope-filters-only.md):
> что относится к фильтрам, архитектура службы фильтров, фазы F0–F4. Фазы 4–6 этого плана (Shipper, мебельные задачи
> службы, админки) — код готов, **на паузе**; фаза 7 и PostgreSQL для всего приложения — на паузе. Ничего не удалено.

## Table of Contents

- [Область v2: только фильтры](scope-filters-only.md) — `Filters.slnx`, служба фильтров, фазы F0–F4

- [Summary](#summary) — что переносим, стратегия, ворота
- [Scope and blast radius](#scope-and-blast-radius) — инвентарь, решения AD-1…AD-10
- [Parity and verification proof](#parity-and-verification-proof) — как доказываем, что новое = старое
- [Rollback and point of no return](#rollback-and-point-of-no-return) — откат по фазам
- [Coexistence and backfill](#coexistence-and-backfill) — как старое и новое живут рядом
- [Cutover sequence](#cutover-sequence) — фазы 0–8, runbook
- [Переход на PostgreSQL](#переход-на-postgresql) — фазы 9–12, решения AD-11…AD-14, риски
- [Качество кода: best practice, TDD и BDD](#качество-кода-best-practice-tdd-и-bdd) — решения AD-15…AD-19, недочёты фаз 0–2
- [Communication and decommission](#communication-and-decommission) — когда удаляем старое
- [Open questions](#open-questions)
- [Assumptions](#assumptions)

## Summary

| | |
|---|---|
| **Откуда** | .NET Framework 4.8: ASP.NET MVC 5 / Web API 2 на IIS, служба Windows с Web API SelfHost, OWIN + ASP.NET Identity 2 на EF6, RepoDb и ADO.NET к SQL Server |
| **Куда** | .NET 10 (LTS): ASP.NET Core MVC / minimal API на IIS через ASP.NET Core Module, Worker Service (`UseWindowsService`), ASP.NET Core Identity на EF Core, RepoDb без изменений |
| **Стратегия** | Strangler по проектам, снизу вверх: сначала библиотеки получают `net48;net10.0`, потом хосты по одному переезжают на .NET 10 на тот же сервер. Без «большого взрыва». |
| **База данных** | Фазы 0–8 остаются на SQL Server; схема не меняется, кроме **одного** аддитивного шага: колонки ASP.NET Core Identity в `AspNetUsers` (фаза 7). Переход всего приложения на PostgreSQL — отдельные фазы 9–12 после того, как код стабилен на .NET 10 (решение владельца от 2026-12-17) |
| **Доказательство паритета** | Существующие проверки `FurnitureService.Checks` и `npm test` гоняются на обеих платформах; диф файлов фильтров (`FEED_PARITY_OUT`) старого и нового генератора; повтор сохранённых запросов тарифов доставки (`App_Data/*.json`) |
| **Точка невозврата** | Только фаза 7 (Identity). До неё любой хост откатывается переключением сайта IIS / службы на старую папку за минуты |
| **Первый результат** | Фазы 0–2: чистка, библиотеки и генератор фильтров собираются на .NET 10 под Linux и в CI |

```mermaid
flowchart LR
  P0[0 Чистка] --> P1[1 Библиотеки net48+net10]
  P1 --> P2[2 FurnitureFeed + Checks]
  P2 --> P3[3 FilterAppWeb]
  P2 --> P4[4 Shipper]
  P3 --> P5[5 FurnitureService]
  P4 --> P5
  P5 --> P6[6 Админки на стенде]
  P6 --> P7[7 Identity — точка невозврата]
  P7 --> P8[8 Удаление net48, секреты, CI]
  P5 -.-> P9[9 Инвентарь T-SQL и схемы]
  P8 --> P10[10 Схема и перенос данных на стенде]
  P9 --> P10
  P10 --> P11[11 Код на Npgsql]
  P11 --> P12[12 Переключение на PostgreSQL — точка невозврата]
```

## Scope and blast radius

### Инвентарь

Размер в строках C# (без сгенерированного и сторонних скриптов). «Хост» — то, что запускается на сервере.

| Проект | Тип сейчас | Строк | Где работает | Судьба |
|---|---|---|---|---|
| FurnitureService | служба Windows + Web API SelfHost + ~20 таймерных задач | 16 900 | сервер orange5 | Worker Service на .NET 10 (AD-4) |
| Furniture5 | MVC 5 + OWIN Identity + EF6, админка | 6 400 | furniture.orange5.com, ashley.orange5.com | ASP.NET Core MVC (AD-5) |
| FilterAppWeb | MVC 5, приложение BigCommerce (фильтры) | 3 400 | filterapp.orange5.com | ASP.NET Core MVC (AD-3) |
| ShipperProvider | MVC 5 + Web API 2, тарифы доставки | 1 800 | shipper.orange5.com | объединить с соседним (AD-6) |
| ShipperProviderIndependence | MVC 5 + Web API 2, тарифы доставки для лодок | 2 200 | boats-shipper.orange5.com | объединить (AD-6) |
| ClientWeb | MVC 5 + OWIN Identity | 1 500 | banner.orange5.com | см. вопрос Q-2 |
| FurnitureDatabase | библиотека, RepoDb + ADO | 6 300 | — | `net48;net10.0` |
| FurnitureCommon | библиотека | 3 700 | — | `net48;net10.0`, убрать System.Web.Mvc |
| BigCommerceAPI | библиотека | 3 300 | — | `net48;net10.0` |
| MotorStateDistr | библиотека, уже net8.0, никем не подключена | 3 300 | — | поднять до net10.0 или удалить (Q-3) |
| FurnitureFeed | библиотека, SDK-style net48, чистая | 1 100 | — | `net48;net10.0` первой |
| ShopifyApi, AshleyApi, FreightClubAPI, CoasterAPI, FurnitureFilter | библиотеки | 150–1 000 | — | `net48;net10.0` |
| FurnitureService.Checks | консольные проверки, SDK-style net48 | — | у разработчика | `net48;net10.0` |
| FurnitureWebApp (netcoreapp2.2), Load (net5), ConsoleTest, ShopifyDeleteAllProducts (net9) | брошенные эксперименты / разовые утилиты | — | — | удалить в фазе 0 (AD-9) |
| FurnitureFilter/GraphqlAdapter, Scripts/storefront | JS-клиент витрины | — | витрины BigCommerce | **вне скоупа**, не трогаем |

Внешние потребители, которые видят переезд:

- **BigCommerce** вызывает FilterAppWeb (install / load / uninstall callback с подписанным payload) и ShipperProvider (carrier API, запрос тарифа при оформлении заказа).
- **Витрины** читают файлы фильтров с WebDAV — их пишет FurnitureService; формат файлов не меняется.
- **Люди** заходят в Furniture5 и ClientWeb по логину (ASP.NET Identity).
- **Почта** уходит из FurnitureService и FilterAppWeb (MailKit) — работает на .NET 10 без изменений.

Окно простоя: для shipper — **ноль** (без тарифа покупатель не оформит заказ), для остальных хостов — до 15 минут в нерабочее время `[ASSUMPTION: окно согласует владелец]`. Потеря данных: ноль, данные в SQL Server не мигрируют.

### Найденные препятствия в коде

| Где | Что | Что делаем |
|---|---|---|
| `FurnitureDatabase/Util.cs` | `BinaryFormatter` (в .NET 9+ выбрасывает исключение) | Вызовов нет — удалить `ObjectCopier` и бинарную ветку `ObjectToByteArray/ByteArrayToObject` |
| `FurnitureCommon/Filters/FilterSettings.cs` | `using System.Web.Mvc` (SelectListItem) в библиотеке | Перенести списки для форм в веб-слой |
| `AshleyApi/AshleyApiClient.cs`, `FurnitureDatabase/Model/InventoryModel.cs` | `System.Web` (HttpUtility) | `System.Net.WebUtility` / `Uri.EscapeDataString` |
| `FurnitureDatabase/DatabaseService.cs` | `ConfigurationManager.AppSettings` | Настройки через конструктор (`IOptions` в хостах), `System.Configuration.ConfigurationManager` как мост на время сосуществования |
| `FurnitureService/Controllers/WorkController.cs`, `FurnitureCommon/Utils.cs` | `System.Drawing`, `System.Drawing.Printing` | Только Windows: хост остаётся на Windows (AD-2); заменить позже на SkiaSharp/ImageSharp, если понадобится Linux |
| 11 мест | `WebClient` / `HttpWebRequest` | Работают, но устарели — заменить на `IHttpClientFactory` по ходу фаз |
| `Program.LogIt`, NLog 4/5 | свой файловый лог + NLog | `ILogger` + NLog.Extensions.Logging, тот же формат файлов |
| `Furniture5/Stock/OutOfStock.cs` | жёсткий путь `G:\projects\...` | `IWebHostEnvironment.ContentRootPath` |

### Решения

- **AD-1 — Целевая версия .NET 10 LTS.** Binds: все проекты. Prevents: разные TFM в хостах. Rule: каждый новый или перенесённый проект нацелен на `net10.0`; библиотеки на время сосуществования — `net48;net10.0`. В репозитории уже есть пустая папка `openspec/changes/filters-dotnet10` — решение с ней согласовано.
- **AD-2 — Остаёмся на Windows + IIS.** Binds: все хосты. Prevents: одновременную смену платформы и хостинга. Rule: хосты публикуются на тот же сервер через ASP.NET Core Module (Hosting Bundle 10). Контейнеры и Linux — отдельное решение после фазы 8.
- **AD-3 — Веб-хосты на ASP.NET Core MVC с теми же Razor-представлениями.** Binds: FilterAppWeb, Furniture5, ClientWeb. Prevents: переписывание UI во время миграции. Rule: представления `.cshtml` переносятся с минимальными правками (тег-хелперы вместо `Html.BeginForm` — по желанию), React/Blazor не вводим.
- **AD-4 — FurnitureService становится Worker Service.** Binds: FurnitureService. Prevents: потерю расписаний и HTTP-входа. Rule: каждая таймерная задача из `RunIt.cs` — отдельный `BackgroundService` со своим расписанием из `appsettings.json`; `WorkController` — контроллер Kestrel на прежнем `ServiceApiUrl`; хост запускается через `UseWindowsService()`.
- **AD-5 — Identity переходит на ASP.NET Core Identity поверх тех же таблиц.** Binds: Furniture5, ClientWeb. Prevents: сброс паролей пользователей. Rule: используется схема Identity v2 + аддитивные колонки (`NormalizedUserName`, `NormalizedEmail`, `ConcurrencyStamp`, `LockoutEnd`); хеши паролей v2 принимаются Core Identity и пересчитываются при входе.
- **AD-6 — Один shipper-хост вместо двух.** Binds: ShipperProvider, ShipperProviderIndependence. Prevents: двойную поддержку одинакового кода. Rule: один проект, различия (провайдеры, проценты, лодки) — настройка на магазин; два сайта IIS указывают на одну сборку с разными `appsettings.{site}.json`. Сделано в фазе 4: проект `Shipper/`, площадку выбирает настройка `Site`; общая с FilterApp авторизация BigCommerce вынесена в `Shared/BigCommerce.Apps`.
- **AD-7 — Конфигурация через `appsettings.json` + переменные окружения.** Binds: все хосты. Prevents: новые секреты в git. Rule: новые проекты читают настройки только через `IConfiguration`; ключи из `Web.config` переносятся в `appsettings.json` **как есть** (решение владельца от 2026-12-17: секреты пока не трогаем), вынос в user-secrets / переменные окружения — фаза 8.
- **AD-8 — Доступ к данным не меняется до фазы 9.** Binds: FurnitureDatabase. Prevents: двойной риск (платформа + ORM + СУБД одновременно). Rule: RepoDb и `Microsoft.Data.SqlClient` 5.x остаются; EF6 удаляется вместе с Identity v2; EF Core появляется только для Identity. Смена СУБД — только в фазах 9–12 (AD-11).
- **AD-9 — Мёртвые проекты удаляются до переноса.** Binds: FurnitureWebApp, Load, ConsoleTest, ShopifyDeleteAllProducts. Prevents: перенос кода, который никто не запускает. Rule: удаление отдельным коммитом в фазе 0; история остаётся в git.
- **AD-10 — Центральное управление пакетами.** Binds: все проекты. Prevents: разъехавшиеся версии (сейчас NLog 4.7 и 5.2, RepoDb.SqlServer 1.1.4 и 1.13.1, Azure.Identity 1.3 и 1.11). Rule: `Directory.Packages.props` + `Directory.Build.props` (nullable off, LangVersion latest, общие warnings) на уровне решения; `packages.config` уходит вместе с переводом проекта в SDK-style.

## Parity and verification proof

Каждая фаза закрывается только после того, как её проверки прошли **на обеих** платформах (старой и новой).

| ID | Проверка | Команда / способ | Допуск |
|---|---|---|---|
| **PV-1 — Сборка** | Решение собирается для обеих целей | `dotnet build Furniture.sln -c Release` (на Windows), `dotnet build -f net10.0` (на Linux/CI) | 0 ошибок; новых предупреждений не больше, чем в списке исключений |
| **PV-2 — Проверки сервиса** | `FurnitureService.Checks` на net48 и net10.0 | `dotnet run -f net48` и `dotnet run -f net10.0` в `FurnitureService.Checks` | одинаковый итог (пройдено/провалено) по каждой проверке |
| **PV-3 — Файлы фильтров** | Генератор на .NET 10 даёт те же файлы | `FEED_PARITY_OUT=old dotnet run -f net48`, `FEED_PARITY_OUT=new dotnet run -f net10.0`, затем `diff -r old new` после удаления полей `generatedAt`/`build` (`jq 'del(..|.generatedAt?, .build?)'`) | 0 различий |
| **PV-4 — Клиент витрины** | JS не затронут | `npm test` в `FurnitureFilter/GraphqlAdapter` | 456 из 456, как в последнем коммите |
| **PV-5 — Тарифы доставки** | Новый shipper отвечает так же | POST каждого `App_Data/RateRequestExample*.json` и `GetRate.json` на старый и новый адрес, `diff` ответов (`jq -S`) | одинаковые перевозчики, цены ±0.00 |
| **PV-6 — Приложение BigCommerce** | Установка/загрузка/удаление на тестовом магазине | ручной сценарий: install → настройки → сохранить → load → uninstall; сравнить запись магазина в БД и теги Script Manager до/после | тот же набор полей и тегов, что у старого хоста |
| **PV-7 — Таймерные задачи** | Каждая задача стартует и пишет лог | новая служба в режиме «одна задача, один прогон» (`--run-once <task>`) на копии БД; сравнить число затронутых строк со старой службой на той же копии | совпадение счётчиков в `RunReport` / логах |
| **PV-8 — Вход пользователей** | Существующий пользователь входит в новую админку | вход 2 реальными учётками на стенде после фазы 7; проверка, что `PasswordHash` пересчитан в формат v3 | вход без сброса пароля |

Расхождения записываются в `parity-<фаза>.md` рядом с этим документом; фаза не идёт дальше, пока каждое расхождение не объяснено или не исправлено.

## Rollback and point of no return

| Фаза | Триггер отката | Откат | Время |
|---|---|---|---|
| 0–2 | любая проверка PV-1…PV-4 красная | `git revert` коммита фазы; на сервер ничего не выкладывалось | минуты |
| 3 FilterAppWeb | ошибки install/load в логах, жалоба магазина, PV-6 красная | в IIS вернуть физический путь сайта `filterapp.orange5.com` на папку старой сборки (она не удаляется), `iisreset /noforce` не нужен — перезапуск пула | < 5 мин |
| 4 Shipper | любой 5xx на rate-запрос, расхождение PV-5 | то же: путь сайта на старую папку | < 5 мин |
| 5 FurnitureService | задача не стартовала по расписанию, PV-7 красная, файлы фильтров не обновились | `sc stop` новой службы, `sc start` старой (обе зарегистрированы, старая в `Manual`) | < 5 мин |
| 6 Админки на стенде | ошибка страниц на стенде; старый хост не работает с копией БД после скрипта | новый хост на прод не выкладывается; правку старого хоста откатить через путь IIS | < 5 мин |
| **7 Identity** | вход не работает | до выкладки: снимок БД; после выкладки старый хост **может** работать с новыми колонками, только если в нём отключена проверка модели EF6 (`Database.SetInitializer<ApplicationDbContext>(null)`) — это делается заранее в фазе 6 | откат хоста — минуты; откат схемы — восстановление снимка |

**Точка невозврата:** первый вход пользователя через новую админку после фазы 7 (хеш пароля переписан в формат v3, который Identity v2 не читает). После неё откат — только вперёд (исправление нового хоста) или восстановление снимка БД с потерей изменений с момента снимка.

Репетиция отката обязательна перед фазами 3, 4, 5 и 7: на стенде или в нерабочее время выполнить откат и вернуться обратно, записать время.

## Coexistence and backfill

Перенос данных не нужен (AD-8). Сосуществуют **код** и **хосты**:

- Библиотеки с `net48;net10.0` подключаются и старыми, и новыми хостами из одного репозитория, пока последний net48-хост не уйдёт (фаза 8).
- Старая и новая сборка каждого хоста лежат на сервере в разных папках; переключение — путь сайта IIS или запуск нужной службы.
- **FurnitureService:** старая и новая служба не работают одновременно — обе пишут в одни таблицы и один WebDAV. Правило: одна активна, другая `Stopped` + `Manual`.
- **Shipper:** новый хост сначала поднимается на временном поддомене, PV-5 гоняется против обоих, затем переключается основной сайт.
- **Identity:** колонки добавляются скриптом `IF COL_LENGTH(...) IS NULL ALTER TABLE ... ADD ...` (повторяемый), `NormalizedUserName/NormalizedEmail` заполняются одним `UPDATE ... = UPPER(...)` до выкладки.

```mermaid
sequenceDiagram
  participant BC as BigCommerce
  participant IIS as IIS (сайт)
  participant Old as Старая сборка net48
  participant New as Новая сборка net10
  BC->>IIS: запрос (install / rate)
  Note over IIS: путь сайта → Old (до переключения)
  IIS->>Old: обработка
  Note over IIS: переключение пути → New после PV
  IIS->>New: обработка
  Note over IIS,Old: Old остаётся на диске до конца soak-периода
```

## Cutover sequence

| Фаза | Действие | Входные ворота | Проверка паритета | Путь отката | Ответственный |
|---|---|---|---|---|---|
| **0 Чистка** | Удалить FurnitureWebApp, Load, ConsoleTest, ShopifyDeleteAllProducts (AD-9); удалить `ObjectCopier`/BinaryFormatter; добавить `Directory.Build.props`, `Directory.Packages.props`; новое решение `Furniture.sln` (старое `FurnitureWebApp.sln` остаётся до фазы 8) | ветка от `feature/storefront-graphql` | PV-1 (net48), PV-4 | revert | владелец |
| **1 Библиотеки** | FurnitureCommon, BigCommerceAPI, FurnitureDatabase, AshleyApi, CoasterAPI, FreightClubAPI, ShopifyApi, FurnitureFilter → SDK-style, `net48;net10.0`; убрать `System.Web*`; `ConfigurationManager` → параметры | фаза 0 зелёная | PV-1 обе цели, PV-2 net48 | revert | владелец |
| **2 Генератор фильтров** | FurnitureFeed и FurnitureService.Checks → `net48;net10.0`; CI в GitHub Actions на `ubuntu-latest` (`dotnet build -f net10.0`, `dotnet run -f net10.0` для Checks без LocalDB, `npm test`) | фаза 1 | PV-2 обе цели, PV-3 | revert | владелец |
| **3 FilterAppWeb** | Новый проект ASP.NET Core MVC, перенос контроллеров Home/Install/Load и 9 представлений; проверка подписи BigCommerce (`BCVerifiedSignedRequest`). **Код готов 2026-12-17**, см. [phase-3-filterapp.md](phase-3-filterapp.md); не выложен | фаза 2; Hosting Bundle 10 стоит на сервере | PV-6 на тестовом магазине | путь IIS | владелец |
| **4 Shipper** | Один ASP.NET Core хост вместо двух (AD-6; MVC-контроллеры, а не minimal API: у лодок есть страница с формой). **Код готов 2026-12-17**, см. [phase-4-shipper.md](phase-4-shipper.md); не выложен. Выкладка на временный поддомен, затем переключение shipper и boats-shipper | фаза 2 | PV-5 по всем сохранённым запросам | путь IIS | владелец |
| **5 FurnitureService** | Worker Service (AD-4): 37 задач `RunIt` на таймерах одного `BackgroundService`; `WorkController` на Kestrel; режим `--run-once <task>`; регистрация второй службы `FurnitureWorker`. **Код готов 2026-12-17**, см. [phase-5-worker.md](phase-5-worker.md); не выложен | фазы 3–4 стабильны 7 дней | PV-7 по каждой задаче, PV-3 на живых файлах | `sc stop/start` | владелец |
| **6 Админки на стенде** | Furniture5 и ClientWeb → ASP.NET Core MVC + Core Identity; запуск только на стенде с копией БД, где уже применён скрипт колонок Identity; в старом хосте отключить проверку модели EF6 и выложить эту правку | фаза 5 | ручной обход 58 + 22 представлений на стенде; старый хост работает с копией БД после скрипта | revert; на прод выкладывается только правка старого хоста | владелец |
| **7 Identity** | Снимок БД; скрипт колонок Identity; выкладка; вход контрольными учётками | фаза 6, репетиция отката | PV-8 | см. точку невозврата | владелец |
| **8 Завершение** | Удалить `net48` из библиотек, старые проекты и `FurnitureWebApp.sln`; вынести секреты из `appsettings.json` в user-secrets (разработка) и переменные окружения / Azure Key Vault (сервер); сменить ключи BigCommerce, Ashley, SQL; убрать из git файл с ключами BigCommerce и `AshleyPwdStore.sql` | все хосты на net10 ≥ 30 дней | PV-1, PV-2, PV-4 | — | владелец |

## Переход на PostgreSQL

Решение владельца от 2026-12-17: всё приложение переезжает с SQL Server на PostgreSQL. Это **отдельный** перенос после переноса кода: фазы 0–8 идут на SQL Server, фазы 9–12 меняют только СУБД. Так за один раз меняется одна вещь, и откат каждой части свой.

### Инвентарь T-SQL (по коду на 2026-12-17)

| Что | Где | Объём | Что делать |
|---|---|---|---|
| Хранимые процедуры, функции, представления, триггеры из кода | — | 0 вызовов `EXEC` / `CommandType.StoredProcedure` в `*.cs` | Подтвердить по живой БД (Q-10): в репозитории схемы целиком нет |
| Сырой SQL через RepoDb (`ExecuteQuery/ExecuteNonQuery/ExecuteScalar`) | `FurnitureDatabase/DatabaseService.cs` | 164 вызова | Переписать на диалект PostgreSQL построчно |
| Типизированные вызовы RepoDb (`Query/Insert/Update/Merge…`) | `DatabaseService.cs`, `FilterAppSettingsSql.cs` | 57 | `RepoDb.PostgreSql` + маппинг имён таблиц/полей |
| `GETDATE()` | `DatabaseService.cs` | 37 | `now()` / `localtimestamp` — см. AD-13 |
| `TOP n` | 3 файла | 27 | `LIMIT n` |
| `MERGE`, `ISNULL` | 2 + 2 места | 4 | `INSERT … ON CONFLICT`, `COALESCE` |
| `LIKE` без учёта регистра | `DatabaseService.cs` | 11 | `ILIKE` или колонка `citext` — см. AD-12 |
| `[квадратные]` идентификаторы, `dbo.` | `DatabaseService.cs` | много | Кавычки `"…"` или без кавычек — см. AD-12 |
| Типы в скриптах: `nvarchar`, `bit`, `uniqueidentifier`, `IDENTITY(1,1)`, `datetime` | `*.sql`, DDL живой БД | 10 таблиц в `DatabaseWithCustomerDivided.sql`, остальные — только в живой БД | `text`/`varchar(n)`, `boolean`, `uuid`, `GENERATED BY DEFAULT AS IDENTITY` + `setval` после загрузки, `timestamp` |
| Скрипты в корне | 10 файлов `*.sql`, 591 строка: `AshleyPwdStore.sql` (таблица), `DatabaseWithCustomerDivided.sql`, `ErrorStats.sql`, `GregsCats.sql`, `ImportOldDBtoNewDB.sql` и др. | разовые скрипты и отчёты | Перевести те, что ещё запускают люди (Q-11); остальные удалить в фазе 8 |
| Identity | Furniture5, ClientWeb (после фазы 7 — EF Core) | `AspNet*` таблицы | EF Core с провайдером Npgsql; таблицы переносятся как данные |
| Таблица `AshleyPwdStore` | БД | 1 таблица | Переносится как есть; что делать с её содержимым — по правилам фазы 8 о секретах |

### Решения

- **AD-11 — PostgreSQL 17, один экземпляр на приложение и аналитику.** Binds: все хосты, задача аналитики фильтров. Prevents: два сервера БД и две схемы бэкапов. Rule: схема `furniture` — данные приложения (бывшая `dbo`), схема `analytics` — аналитика фильтров (отдельная ветка и задача), у каждой своя роль с правами только на свою схему. Где стоит сервер — Q-8.
- **AD-12 — Регистр и имена.** Binds: FurnitureDatabase, Identity. Prevents: тихие различия в поиске и уникальности (SQL Server по умолчанию сравнивает без учёта регистра, PostgreSQL — с учётом). Rule: таблицы и колонки сохраняют прежние имена в кавычках (`"ProductImported"."Sku"`), чтобы маппинг RepoDb и Identity не менялся; колонки, по которым ищут или которые уникальны по смыслу (SKU, e-mail, домен магазина, имена категорий), получают тип `citext` или поиск через `ILIKE` / `lower()`; список колонок — результат фазы 9.
- **AD-13 — Время.** Binds: все запросы с датами. Prevents: сдвиг расписаний и отчётов на часовой пояс сервера. Rule: `datetime` → `timestamp without time zone` с тем же смыслом «локальное время сервера», как было с `GETDATE()`; переход на UTC (`timestamptz`) — отдельное решение, не в этой миграции.
- **AD-14 — Перенос данных инструментом, не руками.** Binds: фазы 10 и 12. Prevents: ручные ошибки при повторных прогонах. Rule: DDL генерируется скриптом из живой схемы и правится вручную один раз (в git: `db/postgres/schema.sql`); данные переносит `pgloader` (или своя утилита на .NET, если `pgloader` не справится с типами); прогон повторяемый, с удалением и загрузкой заново, после загрузки — `setval` для всех identity-колонок.

### Проверки

| ID | Проверка | Способ | Допуск |
|---|---|---|---|
| **PV-9 — Данные** | Перенос полный | число строк и контрольная сумма по ключевым колонкам для каждой таблицы, SQL Server против PostgreSQL | 0 расхождений |
| **PV-10 — Проверки БД** | `DatabaseChecks` на PostgreSQL | в CI поднимается PostgreSQL в контейнере, `dotnet run -f net10.0` в `FurnitureService.Checks` — проверки БД впервые идут на Linux | все зелёные |
| **PV-11 — Задачи службы** | Одинаковый результат | `--run-once <task>` на копии SQL Server и на копии PostgreSQL с одинаковыми входными данными | совпадают счётчики и итоговые строки |
| **PV-12 — Файлы фильтров и админки** | Ничего не поменялось для пользователей | PV-3 (диф файлов), PV-5, PV-6, PV-8 на стенде с PostgreSQL | как у исходных проверок |

### Фазы

| Фаза | Действие | Входные ворота | Проверка | Откат |
|---|---|---|---|---|
| **9 Инвентарь** | Снять полную схему живой БД (таблицы, индексы, представления, процедуры, функции, триггеры, задания SQL Agent, collation); список всех SQL-строк в коде с пометкой «переписать / как есть»; список колонок под `citext` (AD-12); кто ещё читает БД (Q-10) | можно начинать после фазы 5 параллельно | документ `postgres-inventory.md` рядом с планом | — |
| **10 Схема и данные на стенде** | `db/postgres/schema.sql`; прогон переноса копии прод-БД на стенд; репетиция с замером времени | фазы 8 и 9 | PV-9 | стенд пересоздаётся |
| **11 Код** | `FurnitureDatabase`: Npgsql + `RepoDb.PostgreSql`, переписанные SQL-строки; Identity — EF Core Npgsql; строка подключения и провайдер из `appsettings.json`; на стенде все хосты на PostgreSQL | фаза 10 | PV-10, PV-11, PV-12 | `git revert`, прод не тронут |
| **12 Переключение** | Окно работ: остановить службу и сайты, финальный перенос, `setval`, сменить строки подключения, запустить, контрольные проверки | фаза 11 зелёная, репетиция отката, Q-9 | PV-9 на проде, PV-6, PV-8 | **до открытия** — вернуть строки подключения на SQL Server (он не менялся); **после открытия** — см. ниже |

**Точка невозврата фазы 12:** первая запись на PostgreSQL после открытия сайтов. После неё откат на SQL Server теряет новые данные, если их не перенести обратно. Поэтому SQL Server остаётся нетронутым и в режиме только для чтения 30 дней, а для отката после открытия заранее готовится обратный скрипт для таблиц, куда пишут задачи (заказы, статусы товаров, настройки фильтров) по метке времени.

### Главные риски

1. **Регистр.** На SQL Server `WHERE Sku = 'abc'` находит `ABC`, на PostgreSQL — нет. Это тихая ошибка: ничего не падает, просто не находится товар или магазин. Закрывается AD-12 и PV-11.
2. **Скрытые объекты схемы.** Полной схемы в репозитории нет; представления, триггеры, задания SQL Agent или отчёты, которые читают БД напрямую, найдутся только в фазе 9. Отсюда Q-10 и Q-11.
3. **Upsert и MERGE.** Логика «вставить или обновить» в RepoDb и в сыром SQL ведёт себя иначе при гонках и пустых ключах; нужны уникальные индексы под `ON CONFLICT`.
4. **Время.** `GETDATE()` 37 раз; неверный выбор типа сдвинет расписания и отчёты (AD-13).
5. **Наложение с Identity.** Фаза 7 (новые хеши паролей) и фаза 12 не делаются в одном окне: у каждой своя точка невозврата.
6. **Окно простоя.** Время финального переноса неизвестно до репетиции в фазе 10; если оно больше допустимого (Q-9), нужен перенос с догрузкой изменений, а это заметно сложнее.
7. **Аналитика в той же БД.** Нагрузка от записи событий не должна мешать задачам службы; разные схемы и роли (AD-11), при росте — вынести аналитику на реплику или отдельный экземпляр.

## Качество кода: best practice, TDD и BDD

Решение владельца от 2026-12-17: всё делать по best practice, с TDD и BDD. Действует для нового кода с фазы 3; где best practice спорит с малым риском, выбор и причина записываются в файле фазы.

### Решения

- **AD-15 — Чистая архитектура для каждого нового хоста.** Binds: FilterApp (фаза 3), Shipper (4), FurnitureService (5), админки (6). Prevents: бизнес-логику в контроллерах и прямые вызовы БД из представлений. Rule: проекты `*.Application` (сценарии, порты, без ASP.NET), `*.Infrastructure` (адаптеры), `*.Web`/`*.Worker` (хост); старый код, который ещё нужен, подключается ссылкой на исходник в отдельный проект-карантин и не правится.
- **AD-16 — Строгий компилятор в новом коде.** Binds: всё под `FilterApp/` и последующие хосты. Prevents: тихие null и забытые предупреждения. Rule: `Nullable=enable`, `AnalysisLevel=latest-recommended`, `EnforceCodeStyleInBuild`, `TreatWarningsAsErrors`; исключения анализаторов только в `.editorconfig` с причиной. Библиотеки `net48;net10.0` из фаз 0–2 остаются на нестрогих настройках до фазы 8 (AD-10).
- **AD-17 — DI, options, async, логирование, health checks.** Binds: все новые хосты. Prevents: `ConfigurationManager`, статические синглтоны, блокирующие вызовы. Rule: настройки только через `IOptions<T>` с `ValidateOnStart`; ввод-вывод `async` с `CancellationToken`; логи через `ILogger` и `LoggerMessage`; `TimeProvider` вместо `DateTime.Now`; `/health` (все проверки) и `/health/live` (без зависимостей).
- **AD-18 — TDD.** Binds: весь новый и переносимый код. Prevents: перенос без доказательства паритета. Rule: сначала тест, коммит «red», затем код, коммит «green»; перед заменой старого кода — характеризационные тесты, которые гоняют старую реализацию (net48-исходник, собранный под net10 без правок) и новую на одних входах; намеренные отличия фиксируются отдельными тестами и таблицей в файле фазы. Стек: xUnit v3 + Microsoft.Testing.Platform, `WebApplicationFactory` для HTTP.
- **AD-19 — BDD для ключевых сценариев.** Binds: установка, загрузка, настройки, удаление приложения; позже тарифы доставки (фаза 4) и таймерные задачи (фаза 5). Prevents: расхождение понимания «как должно работать». Rule: сценарии Gherkin в `*.Specs` на Reqnroll (`Reqnroll.xunit.v3`), шаги работают через сценарии Application с подменёнными портами; сценарии запускаются в CI. Сценарии витрины (фильтры на странице магазина) — с фазой 5, когда генератор фильтров на net10.

### Недочёты фаз 0–2 относительно этих правил

Фазы 0–2 делались до решения о best practice и сознательно с минимальными правками, чтобы библиотеки собирались и для net48. Что не соответствует и когда исправляется:

| Недочёт | Где | Когда |
|---|---|---|
| `Nullable` выключен, анализаторы не обязательны, предупреждения не ошибки | `Directory.Build.props` для библиотек `net48;net10.0` | фаза 8, после ухода net48 (тогда же включить AD-16 для всех) |
| Нет модульных тестов на библиотеки; паритет держится только на `FurnitureService.Checks` (311 проверок) и тестах JS | FurnitureCommon, FurnitureDatabase, BigCommerceAPI, FurnitureFeed | тесты пишутся на каждую часть, которую трогает фаза 3–5 (так сделано для подписи и окна уведомлений в фазе 3) |
| Длинный `NoWarn` (устаревшие API, платформенные предупреждения) | `Directory.Build.props` | фаза 8 |
| Транзитивные пакеты с известными уязвимостями (NU1902/NU1903) закреплены, а не обновлены, чтобы не менять поведение net48 | `Directory.Packages.props` | по мере ухода net48; новый код (FilterApp) закрепление выключает и берёт исправленные версии, например `Microsoft.Bcl.Cryptography` 10.0.16 |
| Синхронный `BcApi`, `ConfigurationManager` внутри старых классов | BigCommerceAPI, FurnitureService | в фазе 5 код задач сознательно оставлен в карантине без правок и читает подготовленный старый конфиг; переписывание — фаза 8 вместе с выносом секретов |

## Communication and decommission

- **Магазины BigCommerce:** переезд FilterAppWeb и shipper незаметен (адреса не меняются); уведомление не нужно. Если в фазе 3 или 4 был откат — короткое письмо магазинам, у которых в окне были ошибки (список из логов).
- **Пользователи админок:** предупредить за день до фазы 7, что придётся войти заново (cookie OWIN не читаются ASP.NET Core).
- **Soak-период:** старая папка сборки и старая служба хранятся 30 дней после переключения каждого хоста.
- **Критерии удаления старого:** 30 дней без отката, PV-проверки зелёные в CI, ни одного обращения к старой папке в логах IIS за последние 14 дней. Тогда — фаза 8.
- **Секреты:** вынос и смена ключей — часть фазы 8, решение владельца от 2026-12-17 («на будущее вынесем»). До фазы 8 ключи в репозитории остаются; новые ключи в git не добавляются (AD-7).

## Open questions

| ID | Вопрос | Кому | Нужен к |
|---|---|---|---|
| **Q-1 — Окно работ** | Когда допустим перезапуск FilterAppWeb, админок и службы (часы, дни недели)? | владелец | фаза 3 |
| **Q-2 — ClientWeb** | banner.orange5.com ещё используется? Если нет — удалить в фазе 0 вместо переноса. В области v2 см. Q-F1 в [scope-filters-only.md](scope-filters-only.md) | владелец | фаза 0 |
| **Q-3 — MotorStateDistr** | Библиотека на net8 никем не подключена — оставить (поднять до net10) или удалить? | владелец | фаза 1 |
| **Q-4 — Админки вместе или по очереди** | Переключать Furniture5 и ClientWeb в фазе 7 одновременно (одна схема Identity, если БД общая) или по очереди? Зависит от того, общая ли у них БД | владелец | фаза 6 |
| **Q-5 — Сервер** | Есть ли права поставить .NET 10 Hosting Bundle на сервер IIS и зарегистрировать вторую службу? | владелец | фаза 3 |
| **Q-6 — Печать** | Закрыт по коду 2026-12-17: в `WorkController` только `using System.Drawing.Printing`, вызовов печати нет; в новую службу не перенесена | — | — |
| **Q-8 — Где PostgreSQL** | Тот же Windows-сервер, отдельная Linux-машина или управляемый сервис (Azure Database for PostgreSQL)? От этого зависят бэкапы и доступ для аналитики | владелец | фаза 10 |
| **Q-9 — Простой при переходе на PostgreSQL** | Сколько можно держать сайты и службу выключенными в фазе 12? | владелец | фаза 10 |
| **Q-10 — Кто ещё читает БД** | Есть ли отчёты, Excel, другие программы или задания SQL Agent, которые ходят в БД напрямую? | владелец | фаза 9 |
| **Q-11 — Скрипты в корне** | Какие из 10 файлов `*.sql` (например `ErrorStats.sql`) ещё запускают люди? | владелец | фаза 9 |
| **Q-12…Q-14 — Shipper** | Формат даты забора для FreightClub, самовывоз мебели, показ остальных перевозчиков лодок; подробно в [phase-4-shipper.md](phase-4-shipper.md#открытые-вопросы-фазы-4) | владелец | переключение фазы 4 |
| **Q-15…Q-17 — Служба** | Разовые `DirectByCustomer`/`DirectDetails`, адреса вызывающих Work API для брандмауэра, задачи, которые `RunIt` не запускал; подробно в [phase-5-worker.md](phase-5-worker.md#открытые-вопросы-фазы-5) | владелец | переключение фазы 5 |
| **Q-7 — Открытые изменения OpenSpec** | 12 незакрытых изменений фильтров. Закрывать до фазы 3 (меньше движущихся частей) или параллельно? | владелец | фаза 3 |

## Assumptions

- `[ASSUMPTION]` Сервер — Windows с IIS и Web Deploy (по профилям публикации `*.pubxml`); точная версия Windows Server не проверена (Summary, AD-2).
- `[ASSUMPTION]` Окно простоя до 15 минут для всего, кроме shipper (Scope).
- `[ASSUMPTION]` Схема `AspNetUsers` — стандартная Identity 2.x без своих полей (AD-5, фаза 7); проверить скриптом перед фазой 6.
- `[ASSUMPTION]` Старый хост Identity 2 продолжит работать с добавленными колонками при отключённой проверке модели EF6 (Rollback, фаза 7); проверить на стенде.
- `[ASSUMPTION]` Объём БД позволяет полный перенос за одно окно работ (фаза 12); проверяется репетицией в фазе 10.
- `[ASSUMPTION]` Хосты на net48 к фазе 9 уже удалены (фаза 8), поэтому PostgreSQL нужен только коду на .NET 10.
- `[ASSUMPTION]` Ответственный за все фазы — владелец репозитория; команда (Sergey R, Yury Rulevoy в истории коммитов) не назначена.
