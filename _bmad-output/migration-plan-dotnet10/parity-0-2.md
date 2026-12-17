# Проверки фаз 0–2 (2026-12-17)

Ветка `feature/dotnet10-bmad`. Проверено на Linux (.NET SDK 10.0.116, Node 22).

| Проверка | Результат |
|---|---|
| PV-1, net10.0 | 8 библиотек, FurnitureFeed и FurnitureService.Checks собираются, 0 ошибок |
| PV-1, net48 | те же проекты собираются для net48 через reference assemblies, 0 ошибок |
| PV-1, старые хосты (Furniture5, FilterAppWeb, ClientWeb, Shipper*, FurnitureService) | **не проверено**: проекты System.Web не собираются на Linux; нужна сборка в Visual Studio на Windows |
| PV-2, net10.0 | `dotnet run -f net10.0`: 311 PASS, 0 FAIL; пропущены проверки БД (нет LocalDB), live-проверки и полный каталог (нет переменных окружения) |
| PV-2, net48 | **не проверено**: нужен Windows (`dotnet run -f net48`) |
| PV-3 | не делалось: нужен живой магазин и запуск на обеих платформах |
| PV-4 | `npm test` в GraphqlAdapter: 456 тестов, 448 pass, 8 skipped, 0 fail |

Отличия от плана:
- Новое решение `Furniture.sln` не заводилось: SDK-проекты открываются из прежнего `FurnitureWebApp.sln`.
- Версии пакетов в `Directory.Packages.props` равны прежним `packages.config` библиотек; транзитивные версии закреплены, чтобы в bin хостов попадали те же DLL.
- Известные уязвимости в этих версиях (System.Text.Json 8.0.3, Azure.Identity 1.11.1, Microsoft.Identity.Client 4.60.3) остались как были; обновление — отдельный шаг, он меняет DLL у хостов.
