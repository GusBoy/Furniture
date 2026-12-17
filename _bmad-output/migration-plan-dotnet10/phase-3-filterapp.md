---
title: "Фаза 3: FilterAppWeb → FilterApp на ASP.NET Core (.NET 10)"
parent: migration-plan-dotnet10.md
status: code done, not deployed
updated: "2026-12-17"
---

# Фаза 3: FilterApp на ASP.NET Core

Новый код лежит в `FilterApp/` (решение `FilterApp/FilterApp.slnx`). Старый `FilterAppWeb` не тронут и остаётся рабочим до переключения IIS.

## Слои

| Проект | Что внутри | Зависит от |
|---|---|---|
| `FilterApp.Application` | сценарии: `InstallApp`, `OpenSettings`, `SaveSettings`, `UninstallApp`; `StoreHash`, `StoreSession`, `StoreRecord`; интерфейсы портов; тексты сообщений | FurnitureCommon |
| `FilterApp.Infrastructure` | SQL (ADO.NET, те же запросы `FilterAppSettingsSql`), файлы настроек, BigCommerce OAuth (`HttpClient`), проверка подписи, SMTP (MailKit), health checks, options с проверкой при старте | Application, LegacyFilter |
| `FilterApp.LegacyFilter` | карантин: исходники `StorefrontTokenPolicy/Service`, `FilterConfigPublisher`, `FilterAppSettingsSql` подключены ссылкой, без правок | BigCommerceAPI, FurnitureCommon |
| `FilterApp.Web` | ASP.NET Core MVC: `HomeController`, представления, cookie-сессия, CSP, NLog, `/health` | Application, Infrastructure |
| `FilterApp.Tests` | модульные, характеризационные и HTTP-интеграционные тесты (xUnit v3, `WebApplicationFactory`) | всё выше |
| `FilterApp.Tests.Legacy` | старые `CryptoHelper`, `InstallNotifier`, `VerifiedSignedRequest` без правок, чтобы зафиксировать поведение net48 | LegacyFilter |
| `FilterApp.Specs` | BDD-сценарии Reqnroll: установка (5), настройки (5), удаление (2) | Application |

Маршруты те же, что у старого приложения: `/home/auth`, `/home/load`, `/home/uninstall`, форма `/home/index`. Регистрацию приложения в BigCommerce менять не нужно.

## Тесты (TDD/BDD)

Порядок коммитов показывает «сначала тест»: `2e03bb5` (red: 64 из 78 модульных и 12 из 12 сценариев падают) → `e6555b6` (green) → `c80156f` (red: 17 HTTP-тестов) → `1b138e3` (green).

- Итог: `FilterApp.Tests` 95/95, `FilterApp.Specs` 12/12, сборка с `TreatWarningsAsErrors` и анализаторами `latest-recommended` без предупреждений.
- Характеризационные тесты гоняют старый код и новый на одних входах (подпись `signed_payload`, окно уведомлений об установке) и требуют одинакового результата. Где поведение изменено намеренно, тест это фиксирует явно (см. ниже).
- CI (`.github/workflows/dotnet10.yml`) собирает `FilterApp.slnx` и запускает оба тестовых проекта.

## Намеренные отличия от старого приложения

| Было (net48) | Стало | Почему |
|---|---|---|
| Магазин брался из скрытого поля формы `StoreId` и простой cookie `UserData` | только из подписанной cookie-сессии (`__Host-filterapp`, SameSite=None, Secure, HttpOnly, Partitioned, 2 часа) | подделка `StoreId` давала доступ к чужому магазину |
| Форма без сессии открывалась пустой | 401 «Please open the app from your BigCommerce control panel.» | понятная причина вместо пустой страницы |
| Повреждённый `signed_payload` бросал исключение (500) | 400 с текстом | ошибка клиента, не сервера |
| Небезопасный `store_hash` принимался | только `[A-Za-z0-9]{1,32}` | хеш попадает в путь к файлу настроек |
| HMAC сравнивался обычным `==` | `CryptographicOperations.FixedTimeEquals` | защита от атаки по времени |
| Только старый `signed_payload` | плюс `signed_payload_jwt` (HS256, `aud` = ClientId) | текущий формат BigCommerce; старый формат тоже принимается |
| Uninstall с неверной подписью молча отвечал 200 | 400 и ничего не удаляется | нельзя снести магазин поддельным запросом |
| Сбой обмена кода при установке молча вёл на форму | 502 с текстом | магазин видит, что установка не прошла |
| SMTP принимал любой сертификат | сертификат проверяется; старое поведение включается только `Smtp:AcceptAnyServerCertificate=true` | |
| В письме «by clinet with email» | «by client with email» | опечатка |
| Форма без защиты от CSRF | глобальный antiforgery | |
| `X-Frame-Options` по умолчанию | `Content-Security-Policy: frame-ancestors https://*.bigcommerce.com https://*.mybigcommerce.com` | страница должна открываться в iframe панели BigCommerce и только там |

## Компромиссы (best practice против риска)

- **BcApi остаётся синхронным до фазы 5.** Вызовы BigCommerce идут через старый синхронный клиент из `LegacyFilter`, обёрнутый в `async`-интерфейс. Переписать клиент на `HttpClient` сейчас значит менять поведение публикации тегов без тестов на живом магазине. Выбран меньший риск.
- **`FurnitureCommon.FilterSettings` тянет `SelectListItem`.** Модель настроек зависит от MVC (`Microsoft.AspNetCore.Mvc.Rendering` на net10). По Clean Architecture это нарушение, но та же модель — формат файла, который читает генератор. Разделение модели и представления — после фазы 5, когда генератор тоже на net10.
- **Окно «одно письмо в 10 минут» живёт в памяти процесса**, как и раньше. При двух экземплярах сайта письма могут задвоиться. Для одного сайта IIS этого достаточно.
- **Ключи Data Protection** сохраняются в папку `DataProtection:KeysPath` без шифрования. Без этой настройки сессии и токены форм ломаются при каждом перезапуске пула. Шифрование ключей (сертификат или Key Vault) — фаза 8 вместе с секретами.
- **NLog оставлен** (а не только встроенный логгер), потому что на сервере уже собирают его файлы. Логи структурные, через `LoggerMessage`.
- **Нет MediatR**: сценарии — обычные классы в DI (MediatR с v13 платный, а пользы для четырёх сценариев нет).

## Настройки: соответствие старых ключей новым (только имена, значения не переносились)

| `Web.config` (старое) | `appsettings.json` / переменная окружения (новое) |
|---|---|
| `BigCommerceAppId` | `BigCommerce:ClientId` |
| `BigCommerceAppSecretId` | `BigCommerce:ClientSecret` |
| адрес возврата OAuth | `BigCommerce:RedirectUri` |
| `AshleySql` (строка подключения) | `ConnectionStrings:FilterApp` |
| `BigcommerceProductJsonPath` | `Storage:SettingsRoot` |
| `FilterScriptBaseUrl`, `FilterScriptVersion` | `FilterScript:BaseUrl`, `FilterScript:Version` |
| SMTP-ключи | `Smtp:Enabled`, `Host`, `Port`, `SslOnConnect`, `UserName`, `Password`, `From`, `To` |
| — | `DataProtection:KeysPath` (новое, обязательно на сервере) |

В репозитории `appsettings.json` содержит только пустые ключи. Значения на сервере задаются переменными окружения пула IIS (`BigCommerce__ClientSecret` и т.д.) или `appsettings.Production.json` вне git. Это согласуется с решением владельца: существующие секреты в старом `Web.config` не трогаем, новых в git не добавляем.

## Проверено и не проверено

- Проверено: все тесты выше; приложение запускается локально, `/health/live` 200, `/health` 503 без SQL Server (ожидаемо), заголовки CSP и nosniff на месте, форма без сессии 401.
- Не проверено: работа с настоящим SQL Server, настоящий магазин BigCommerce (PV-6), публикация на IIS с Hosting Bundle 10, поведение cookie `Partitioned` в Safari внутри iframe.

## Что дальше по фазе 3

1. Выложить на временный поддомен, прогнать PV-6 на тестовом магазине.
2. Репетиция отката (путь сайта IIS).
3. Переключение `filterapp.orange5.com`.
