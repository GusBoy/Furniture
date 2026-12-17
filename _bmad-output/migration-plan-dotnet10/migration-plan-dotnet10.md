---
title: "Furniture: переход с .NET Framework 4.8 на .NET 10"
template: migration-plan
version: 1.0.0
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
---

# Furniture: переход с .NET Framework 4.8 на .NET 10

## Table of Contents

- [Summary](#summary) — что переносим, стратегия, ворота
- [Scope and blast radius](#scope-and-blast-radius) — инвентарь, решения AD-1…AD-10
- [Parity and verification proof](#parity-and-verification-proof) — как доказываем, что новое = старое
- [Rollback and point of no return](#rollback-and-point-of-no-return) — откат по фазам
- [Coexistence and backfill](#coexistence-and-backfill) — как старое и новое живут рядом
- [Cutover sequence](#cutover-sequence) — фазы 0–8, runbook
- [Communication and decommission](#communication-and-decommission) — когда удаляем старое
- [Open questions](#open-questions)
- [Assumptions](#assumptions)

## Summary

| | |
|---|---|
| **Откуда** | .NET Framework 4.8: ASP.NET MVC 5 / Web API 2 на IIS, служба Windows с Web API SelfHost, OWIN + ASP.NET Identity 2 на EF6, RepoDb и ADO.NET к SQL Server |
| **Куда** | .NET 10 (LTS): ASP.NET Core MVC / minimal API на IIS через ASP.NET Core Module, Worker Service (`UseWindowsService`), ASP.NET Core Identity на EF Core, RepoDb без изменений |
| **Стратегия** | Strangler по проектам, снизу вверх: сначала библиотеки получают `net48;net10.0`, потом хосты по одному переезжают на .NET 10 на тот же сервер. Без «большого взрыва». |
| **База данных** | Схема не меняется, кроме **одного** аддитивного шага: колонки ASP.NET Core Identity в `AspNetUsers` (фаза 7) |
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
- **AD-6 — Один shipper-хост вместо двух.** Binds: ShipperProvider, ShipperProviderIndependence. Prevents: двойную поддержку одинакового кода. Rule: один проект, различия (провайдеры, проценты, лодки) — настройка на магазин; два сайта IIS указывают на одну сборку с разными `appsettings.{site}.json`.
- **AD-7 — Конфигурация через `appsettings.json` + переменные окружения.** Binds: все хосты. Prevents: новые секреты в git. Rule: новые проекты читают настройки только через `IConfiguration`; ключи из `Web.config` переносятся в `appsettings.json` **как есть** (решение владельца от 2026-12-17: секреты пока не трогаем), вынос в user-secrets / переменные окружения — фаза 8.
- **AD-8 — Доступ к данным не меняется.** Binds: FurnitureDatabase. Prevents: двойной риск (платформа + ORM). Rule: RepoDb и `Microsoft.Data.SqlClient` 5.x остаются; EF6 удаляется вместе с Identity v2; EF Core появляется только для Identity.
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
| **3 FilterAppWeb** | Новый проект ASP.NET Core MVC, перенос контроллеров Home/Install/Load и 9 представлений; проверка подписи BigCommerce (`BCVerifiedSignedRequest`) | фаза 2; Hosting Bundle 10 стоит на сервере | PV-6 на тестовом магазине | путь IIS | владелец |
| **4 Shipper** | Один ASP.NET Core minimal API вместо двух (AD-6); выкладка на временный поддомен, затем переключение shipper и boats-shipper | фаза 2 | PV-5 по всем сохранённым запросам | путь IIS | владелец |
| **5 FurnitureService** | Worker Service (AD-4): ~20 задач → `BackgroundService`; `WorkController` на Kestrel; режим `--run-once <task>`; регистрация второй службы | фазы 3–4 стабильны 7 дней | PV-7 по каждой задаче, PV-3 на живых файлах | `sc stop/start` | владелец |
| **6 Админки на стенде** | Furniture5 и ClientWeb → ASP.NET Core MVC + Core Identity; запуск только на стенде с копией БД, где уже применён скрипт колонок Identity; в старом хосте отключить проверку модели EF6 и выложить эту правку | фаза 5 | ручной обход 58 + 22 представлений на стенде; старый хост работает с копией БД после скрипта | revert; на прод выкладывается только правка старого хоста | владелец |
| **7 Identity** | Снимок БД; скрипт колонок Identity; выкладка; вход контрольными учётками | фаза 6, репетиция отката | PV-8 | см. точку невозврата | владелец |
| **8 Завершение** | Удалить `net48` из библиотек, старые проекты и `FurnitureWebApp.sln`; вынести секреты из `appsettings.json` в user-secrets (разработка) и переменные окружения / Azure Key Vault (сервер); сменить ключи BigCommerce, Ashley, SQL; убрать из git файл с ключами BigCommerce и `AshleyPwdStore.sql` | все хосты на net10 ≥ 30 дней | PV-1, PV-2, PV-4 | — | владелец |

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
| **Q-2 — ClientWeb** | banner.orange5.com ещё используется? Если нет — удалить в фазе 0 вместо переноса | владелец | фаза 0 |
| **Q-3 — MotorStateDistr** | Библиотека на net8 никем не подключена — оставить (поднять до net10) или удалить? | владелец | фаза 1 |
| **Q-4 — Админки вместе или по очереди** | Переключать Furniture5 и ClientWeb в фазе 7 одновременно (одна схема Identity, если БД общая) или по очереди? Зависит от того, общая ли у них БД | владелец | фаза 6 |
| **Q-5 — Сервер** | Есть ли права поставить .NET 10 Hosting Bundle на сервер IIS и зарегистрировать вторую службу? | владелец | фаза 3 |
| **Q-6 — Печать** | Где используется печать из `WorkController` (`System.Drawing.Printing`)? Если не используется — удалить | владелец | фаза 5 |
| **Q-7 — Открытые изменения OpenSpec** | 12 незакрытых изменений фильтров. Закрывать до фазы 3 (меньше движущихся частей) или параллельно? | владелец | фаза 3 |

## Assumptions

- `[ASSUMPTION]` Сервер — Windows с IIS и Web Deploy (по профилям публикации `*.pubxml`); точная версия Windows Server не проверена (Summary, AD-2).
- `[ASSUMPTION]` Окно простоя до 15 минут для всего, кроме shipper (Scope).
- `[ASSUMPTION]` Схема `AspNetUsers` — стандартная Identity 2.x без своих полей (AD-5, фаза 7); проверить скриптом перед фазой 6.
- `[ASSUMPTION]` Старый хост Identity 2 продолжит работать с добавленными колонками при отключённой проверке модели EF6 (Rollback, фаза 7); проверить на стенде.
- `[ASSUMPTION]` Ответственный за все фазы — владелец репозитория; команда (Sergey R, Yury Rulevoy в истории коммитов) не назначена.
