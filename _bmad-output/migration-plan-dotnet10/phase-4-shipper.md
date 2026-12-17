---
title: "Фаза 4: ShipperProvider и ShipperProviderIndependence → один Shipper на ASP.NET Core (.NET 10)"
parent: migration-plan-dotnet10.md
status: code done, not deployed
updated: "2026-12-17"
---

# Фаза 4: один хост тарифов доставки

Новый код лежит в `Shipper/` (решение `Shipper/Shipper.slnx`). Старые `ShipperProvider` (мебель, shipper.orange5.com) и `ShipperProviderIndependence` (лодки, boats-shipper.orange5.com) не тронуты и работают до переключения IIS.

Один проект, две площадки (AD-6). Площадку выбирает настройка `Site` (`furniture` или `boats`), её отличия лежат в `appsettings.{site}.json`. Без `Site` или без файла площадки приложение не стартует.

## Слои

| Проект | Что внутри | Зависит от |
|---|---|---|
| `Shared/BigCommerce.Apps` | общая с FilterApp часть: options приложения BigCommerce, проверка `signed_payload` / `signed_payload_jwt`, OAuth-обмен кода | — |
| `Shipper.Application` | расчёт: сборка коробок (каталог мебели или импортированные товары лодок), запрос в FreightClub, выбор и сортировка тарифов, наценка и округление, местная доставка, дата отправки; установка, удаление, импорт SKU; options с проверкой | BigCommerce.Apps |
| `Shipper.Infrastructure` | FreightClub (`HttpClient`, те же DTO и тот же JSON через Newtonsoft), каталог коробок (FurnitureService, при сбое — SQL), хранилище установок (SQL для мебели, файлы `Settings-{store}.bin` для лодок), товары лодок, список индексов, API магазина BigCommerce, health checks | Application |
| `Shipper.Web` | ASP.NET Core MVC: `RatesController` (API для BigCommerce), `ProviderController` (auth, load, uninstall, страница приложения), cookie-сессия, CSP, NLog, `/health` | Application, Infrastructure |
| `Shipper.Tests` | модульные, характеризационные и HTTP-интеграционные тесты (xUnit v3, `WebApplicationFactory`) | всё выше |
| `Shipper.Specs` | BDD-сценарии Reqnroll: тарифы мебели и лодок, установка, импорт SKU | Application |

Маршруты те же, что у старых сайтов: `/provider/rate`, `/provider/check_connection_options`, `/provider/connection`, `/provider/alive`, `/provider/auth`, `/provider/load`, `/provider/uninstall`, `/provider/index`. Регистрацию приложений в BigCommerce менять не нужно.

## Тесты (TDD/BDD)

Порядок коммитов: `ec8cd58` (refactor: авторизация BigCommerce вынесена из FilterApp в общую библиотеку, тесты FilterApp зелёные) → `e6feb4e` (red: тесты и сценарии Shipper собираются и падают) → `b8b5747` (green).

- Итог: `Shipper.Tests` 139/139, `Shipper.Specs` 11/11, `FilterApp.Tests` 95/95 и `FilterApp.Specs` 12/12 после выноса общей части. Сборка с `TreatWarningsAsErrors` и анализаторами без предупреждений.
- Характеризационные тесты фиксируют старое поведение расчёта: порядок и выбор тарифов по уровню сервиса (мебель), предел числа тарифов, наценку и округление (лодки), формат ответа BigCommerce, пустой ответ 200 при ошибке.
- В зелёном коммите поправлены два теста из красного, без изменения проверяемого поведения: `ShipperFactory` задаёт `ClientOptions` в конструкторе, как `FilterAppFactory` (иначе первый клиент шёл по http и следовал редиректам), а проверка сообщения «Can't find the SKUs» декодирует HTML (Razor кодирует апостроф).
- CI (`.github/workflows/dotnet10.yml`) собирает `Shipper.slnx` и запускает оба тестовых проекта. Пока GitHub Actions заблокирован оплатой, CI не запускался; всё выше проверено локально на Linux, .NET SDK 10.0.116.
- Запуск хоста проверен вручную: без обязательных настроек он не стартует и называет недостающие ключи; с ними `/health` 200, `/provider/alive` 200, страница без сессии 401, заголовки CSP и nosniff на месте, кривое тело запроса тарифа даёт пустой ответ 200.

## Решения по архитектуре

- **MVC-контроллеры, а не minimal API** (в плане было «minimal API»). У лодок есть страница с формой SKU, токеном от подделки форм и представлениями. Контроллеры дают один стиль с FilterApp и не делят хост на два подхода.
- **Нет повторов HTTP-запросов (retry).** Запрос тарифа ждёт покупатель на оформлении заказа, а FreightClub сам собирает тарифы до `maxTime`. Повтор удвоил бы ожидание. Есть таймауты: FreightClub `MaxTimeSeconds + 10 с`, каталог мебели `TimeoutSeconds`.
- **Каталог мебели с запасным путём.** Если FurnitureService не отвечает или отвечает мусором, коробки берутся из SQL (тот же `SELECT`, что у старого кода). Раньше такой сбой давал пустой ответ.
- **Ошибка расчёта даёт пустой ответ 200**, как раньше: BigCommerce тогда просто не показывает этого перевозчика, а не ломает оформление заказа. Ошибка пишется в лог.
- **Сборщики коробок в DI как scoped**, сценарии — обычные классы без MediatR (как в FilterApp).
- **Сессия ASP.NET заменена подписанной cookie** `__Host-shipper` (SameSite=None, Secure, HttpOnly, Partitioned, 2 часа), как в FilterApp.
- **Health checks:** `/health` — процесс жив; `/health/ready` — доступна БД (мебель) или папка данных для записи (лодки).

## Намеренные отличия от старых сайтов

| Было (net48) | Стало | Почему |
|---|---|---|
| Дата забора `ToShortDateString()`, формат зависел от культуры сервера | `Freight:PickupDateFormat`, по умолчанию `yyyy-MM-dd` | так в примерах FreightClub; см. Q-12 |
| Пустой ключ `Accessorials` отправлялся как `[""]` | пустой список не отправляется | пустая строка — не услуга |
| Лодки: при `PreferDeliveryService` цикл «показать остальных, если предпочтительные не ответили» никогда не срабатывал | то же поведение по умолчанию, плюс настройка `Quotes:FallbackToAllCarriers` | поведение не меняем без решения; см. Q-14 |
| Мебель: «самовывоз» (`AddLocalPickup`) в коде был, но не мог сработать | перенесён как настройка `Quotes:LocalPickup`, выключен | см. Q-13 |
| Тариф без цены или без срока доставки падал или показывался пустым | такой тариф пропускается | BigCommerce требует оба поля |
| Строка `Boxes` в каталоге с нечитаемым JSON роняла весь расчёт | строка пропускается и пишется в лог | один битый товар не должен убирать доставку |
| Удаление приложения искало установку по пользователю | по магазину (`StoreId`) | один магазин — одна установка |
| Повторная установка добавляла вторую строку | обновляет существующую (upsert) | |
| Пустая категория товара | категория 610, как в ветке по умолчанию старого кода | |
| Хэш магазина из заголовка `X-Store-Id` не проверялся | проверяется по формату | значение попадает в путь файла и в SQL |
| Тело запроса тарифа писалось в лог целиком | не пишется | там адрес покупателя |
| Служебные адреса для контактов и тестов (`contact`, тестовые методы) | удалены | не используются BigCommerce |
| Лодки: при удалении файл переименовывался с `:` во времени | формат `yyyyMMddTHHmmssZ` | `:` нельзя в имени файла на Windows; старый код падал |
| Сбой регистрации перевозчика в магазине при установке не показывался | страница с ошибкой 502 | продавец должен знать, что доставка не подключена |
| Страница SKU выводила текст через `Html.Raw` | обычное кодирование Razor | XSS через название товара |
| Пустой `ServiceLevelNotAssembly` | используются общие уровни `ServiceLevel` | пустой список давал бы пустой ответ |
| Сообщения в `check_connection_options` (опечатки, лишний текст) | оставлены как есть | это видят продавцы; править — отдельно |

Ответ на `/provider/rate` по-прежнему без проверки подписи: BigCommerce её не присылает.

## Компромиссы (best practice против риска)

- **JSON для FreightClub через Newtonsoft**, а не System.Text.Json: тот же порядок полей, формат дат и пропуск пустых значений, что у старых DTO. Перейти можно после PV-5.
- **SQL для мебели не проверен.** `SqlInstallationStore` и `SqlBoxCatalog` повторяют старые запросы, но SQL Server здесь нет. Проверка — на стенде, до переключения.
- **Файлы лодок в старом формате** (`Settings-{store}.bin`, `Products-{store}.bin`, это JSON), чтобы новый хост сразу читал установки старого. Перенос в БД — с переходом на PostgreSQL.
- **Ключи Data Protection без шифрования** в `DataProtection:KeysPath`, как в фазе 3; шифрование — фаза 8.

## Настройки: соответствие старых ключей новым (только имена, значения не переносились)

| `Web.config` (старое) | Новое | Площадка |
|---|---|---|
| `BigCommerceAppId` | `BigCommerce:ClientId` | обе |
| `BigCommerceAppSecretId` | `BigCommerce:ClientSecret` | обе |
| `BigCommerceAppRedirectUri` | `BigCommerce:RedirectUri` | обе |
| `CarrierName` | `Shipper:CarrierCode` | обе |
| `DispatchDays` | `Shipper:DispatchDays` | обе |
| `ServiceLevel` | `Shipper:Quotes:ServiceLevels` (список) | обе |
| `ServiceLevelNotAssembly` | `Shipper:Quotes:ServiceLevelsWithoutAssembly` | мебель |
| `ServiceLevelCustomName` | `Shipper:Quotes:ServiceLevelNames` (словарь) | обе |
| `ServiceLevelGetRate` | `Shipper:Freight:ServiceLevel` | лодки |
| — (было зашито: `Threshold` или `None`) | `Shipper:Freight:ServiceLevel` | мебель |
| `Accessorials` | `Shipper:Freight:Accessorials` | мебель |
| `IgnoreDeliveryService` | `Shipper:Quotes:IgnoredCarriers` | обе |
| `PreferDeliveryService` | `Shipper:Quotes:PreferredCarriers` | лодки |
| `CarrierShowName` | `Shipper:Quotes:ShowCarrierName` | обе |
| `DeliveryAddPercent` | `Shipper:Quotes:MarkupFactor` | обе |
| `MaxCarrierProvidersCount` | `Shipper:Quotes:MaxQuotes` | лодки |
| `AddLocalPickup`, `PickupLocal` | `Shipper:Quotes:LocalPickup:Enabled`, `DisplayName` | обе |
| `LocalDeliveryCostBasePayment`, `LocalDeliveryCostBaseLimit`, `LocalDeliveryCostForExtraProduct` | `Shipper:LocalDelivery:BasePayment`, `BaseLimit`, `ForExtraProduct` (и `Enabled`) | мебель |
| `ExportPriceMultiplier`, `ExportCoasterPriceMultiplier` | `Shipper:CatalogBoxes:PriceMultiplier`, `CoasterPriceMultiplier` | мебель |
| `IgnoreAdditionalProducts` | `Shipper:StoreProducts:IncludeOtherCartItems` | лодки |
| `FreightClubAppUrl` | `FreightClub:BaseUrl` | обе |
| `FreightClubSecretId` | `FreightClub:ApiKey` | обе |
| `MaxTimeForRequestFreightClub` | `FreightClub:MaxTimeSeconds` | обе |
| `RunMethodFCGetRates` | `FreightClub:UseGetRates` | обе |
| `ServiceApiUrl` | `CatalogService:BaseUrl` | мебель |
| `SecretKeyToRunFurnitureService` | `CatalogService:ClientId` | мебель |
| `AshleySql` (строка подключения) | `ConnectionStrings:Shipper` | мебель |
| — (было зашито) | `Shipper:CarrierDisplayName`: «BB Shipping» / «Boats Shipping» | обе |
| — | `Site`, `Shipper:TimeZoneId`, `Storage:DataPath`, `DataProtection:KeysPath` (новые) | обе |

В репозитории `appsettings*.json` содержат только пустые значения или значения по умолчанию. Значения на сервере задаются переменными окружения пула IIS (`FreightClub__ApiKey` и т.д.) или `appsettings.Production.json` вне git. Старые `Web.config` с их секретами не тронуты, как решил владелец; вынос секретов — фаза 8.

## Чек-лист выкладки (на каждую площадку)

1. `Site` = `furniture` или `boats` (переменная окружения пула).
2. Заполнить из старого `Web.config` все ключи таблицы выше для этой площадки. Без `CarrierCode`, `Quotes:ServiceLevels`, `Freight:ServiceLevel` и ключей BigCommerce хост не стартует и пишет, чего не хватает.
3. Мебель: `Shipper:LocalDelivery:Enabled` = `true`, если старая площадка считала местную доставку (в файле выключено, пока нет значений).
4. Лодки: `Storage:DataPath` указать на копию старой папки `App_Data` с файлами `Settings-*.bin` и `Products-*.bin`; без папки `/health/ready` даёт 503.
5. `DataProtection:KeysPath` — папка, доступная пулу на запись.
6. `Shipper:TimeZoneId`, если часовой пояс сервера отличается от старого.
7. Проверить `/health/ready`, затем PV-5 (одинаковые ответы старого и нового адреса) и PV-6 (установка на тестовом магазине).

## Открытые вопросы фазы 4

| ID | Вопрос | Кому | Нужен к |
|---|---|---|---|
| **Q-12 — Формат даты забора** | Какой формат `PickupDate` реально принимает FreightClub? Старый код отправлял формат культуры сервера (вероятно `M/d/yyyy`); новый — `yyyy-MM-dd` | владелец, PV-5 | переключение |
| **Q-13 — Самовывоз мебели** | Нужен ли самовывоз? В старом коде он не мог сработать | владелец | после переключения |
| **Q-14 — Предпочтительные перевозчики лодок** | Если ни один предпочтительный не ответил, показывать остальных (`FallbackToAllCarriers`) или ничего, как сейчас? | владелец | после переключения |

## Проверено и не проверено

- Проверено: все тесты выше; запуск хоста на Linux, проверка обязательных настроек при старте, `/health`, заголовки безопасности.
- Не проверено: настоящий SQL Server (`SqlInstallationStore`, `SqlBoxCatalog`), настоящие FreightClub, FurnitureService и магазин BigCommerce (PV-5, PV-6), IIS с Hosting Bundle 10 на Windows, CI в GitHub Actions.

## Что дальше по фазе 4

1. Выложить обе площадки на временные поддомены, прогнать PV-5 на примерах `App_Data/RateRequestExample*.json` и PV-6 на тестовом магазине.
2. Ответить на Q-12.
3. Репетиция отката (путь сайта IIS), затем переключение shipper и boats-shipper.
