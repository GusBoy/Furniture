# Экраны панели: библиотека OrangeFilters.Analytics.Reports в консоли и во вкладке магазина.
# Данные готовит генератор событий (design.md, решение 16).
@console
Feature: Отчёты панели
  Гус видит все магазины, владелец магазина — только свой.
  Числа на экранах совпадают с посчитанными по событиям вручную.

  Background:
    Given магазины "orange5" и "acme" с часовым поясом "America/New_York"
    And для "orange5" за "2027-01-10" есть события:
      | сессия | события                                                                                   |
      | s1     | list_view Living Room; filter_apply Color=Grey (34); product_click #5                    |
      | s2     | list_view Living Room; filter_apply Color=Grey (34); filter_apply Material=Glass (0); list_leave без перехода |
      | s3     | list_view Living Room; filter_apply Color=Grey (34); filter_remove Color=Grey через 4 с; list_leave без перехода |
      | s4     | list_view Living Room; list_leave без перехода                                            |
    And ночная задача сводок отработала за "2027-01-10"

  Scenario: Обзор
    When Гус открывает "Обзор" магазина "orange5" за "2027-01-10"
    Then показы списков 4, сессий с фильтром 3, тупиков с нулём 1, уходов без перехода после фильтра 2, переходов в товар 1

  Scenario: Фильтры
    When Гус открывает "Фильтры" магазина "orange5" категории "Living Room"
    Then у "Color=Grey" выборов 3, снятий 1, быстрых снятий 1, переходов в товар после выбора 1
    And у "Material=Glass" выборов 1, тупиков 1

  Scenario: Неиспользуемые фасеты
    Given в Living Room есть фасет "Weight", который никто не выбирал за 30 дней
    When Гус открывает "Фильтры" магазина "orange5" категории "Living Room" за 30 дней
    Then "Weight" в списке "не используются"

  Scenario: Поиск без результатов
    Given для "orange5" за "2027-01-10" покупатели 3 раза искали "sectional" без результатов
    When Гус открывает "Поиск" магазина "orange5"
    Then "sectional" в списке "без результатов" с числом 3

  Scenario: Тупики
    When Гус открывает "Тупики" магазина "orange5"
    Then первая строка "Color=Grey|Material=Glass" с числом 1

  Scenario: День считается по часовому поясу магазина
    Given событие магазина "orange5" получено "2027-01-11 03:00 UTC"
    When ночная задача сводок отработала
    Then событие учтено в дне "2027-01-10"

  Scenario: Повтор события не меняет сводку
    Given событие (pv1, 3) сессии s1 записано дважды
    When ночная задача сводок отработала за "2027-01-10"
    Then переходов в товар у "orange5" за день 1

  Scenario: Повторный пересчёт даёт те же числа
    When ночная задача сводок отработала за "2027-01-10" ещё раз
    Then сводки за "2027-01-10" не изменились

  Scenario: Путь посетителя
    Given магазин "orange5" в режиме "full" и у сессии s2 есть visitor_id
    When Гус открывает сессию s2 на экране "Посетители"
    Then шаги по порядку: "Living Room", "Color: Grey (34)", "Material: Glass (0)", "ушёл без перехода"

  Scenario: Посетители с тупиком
    Given магазин "orange5" в режиме "full" и у сессий s1, s2, s3 есть visitor_id
    When Гус открывает "Посетители" магазина "orange5" с отбором "закончились тупиком"
    Then в списке 1 сессия, и это s2

  Scenario: Магазин без путей посетителей
    Given магазин "acme" в режиме "counts"
    When Гус открывает "Посетители" магазина "acme"
    Then экран сообщает, что пути не собираются, и предлагает режим "full"

  # Вкладка «Analytics» владельца в FilterApp.Web (задача 5.4). Здесь — данные вкладки: магазин берётся только по store_hash
  # из сессии приложения. Подпись signed_payload_jwt, магазин в адресе и вкладка без строки подключения проверяются по HTTP
  # в FilterApp/FilterApp.Tests/Web/AnalyticsTabTests.cs.
  Scenario: Владелец видит аналитику своего магазина во вкладке
    When владелец магазина "orange5" открывает вкладку «Analytics» на экране "overview" за "2027-01-10"
    Then во вкладке обзор магазина "orange5" на английском, показов списков 4

  Scenario: Владелец видит только свой магазин
    When владелец магазина "orange5" открывает вкладку «Analytics» на экране "overview" за "2027-01-10"
    Then данных магазина "acme" во вкладке нет

  Scenario Outline: Вкладка ничего не показывает без своего магазина и экрана
    When владелец магазина "<магазин>" открывает вкладку «Analytics» на экране "<экран>" за "2027-01-10"
    Then вкладка пуста

    Examples:
      | магазин | экран    |
      | nobody  | overview |
      | orange5 | visitors |
      | orange5 | setup    |

  Scenario: Вход в консоль с паролем и кодом TOTP
    Given администратор "gus" создан командой консоли
    When "gus" вводит верный пароль и верный код TOTP
    Then вход выполнен и открыт список магазинов

  Scenario: Вход в консоль без второго фактора
    Given администратор "gus" создан командой консоли
    When администратор вводит верный пароль без кода TOTP
    Then вход не выполнен

  Scenario: Пользователь без настроенного второго фактора не входит
    Given в консоли есть пользователь "old" с паролем и без TOTP
    When "old" вводит верный пароль
    Then вход не выполнен

  Scenario: Код восстановления вместо TOTP
    Given администратор "gus" создан командой консоли
    When "gus" вводит верный пароль и код восстановления
    Then вход выполнен и открыт список магазинов
    And тот же код восстановления второй раз не подходит

  Scenario: Блокировка после неудачных попыток
    Given администратор "gus" создан командой консоли
    When пароль введён неверно 5 раз подряд
    Then вход заблокирован на 15 минут
    And попытка записана в журнал действий

  Scenario: Страницы консоли только после входа
    When без входа открывают "/stores"
    Then консоль отправляет на страницу входа

  Scenario: Регистрации нет
    Given администратор "gus" вошёл в консоль
    When открывают "/account/register"
    Then ответ 404

  Scenario Outline: Экраны консоли после входа
    Given администратор "gus" вошёл в консоль
    When открывают "<страница>"
    Then ответ 200 и на странице таблица "<таблица>"

    Examples:
      | страница                                                    | таблица         |
      | /stores/{orange5}                                           | overview-totals |
      | /stores/{orange5}/filters?from=2027-01-10&to=2027-01-10     | filters         |
      | /stores/{orange5}/dead-ends?from=2027-01-10&to=2027-01-10   | dead-ends       |
      | /stores/{orange5}/search                                    | search          |
      | /stores/{orange5}/visitors?from=2027-01-10&to=2027-01-10    | visitors        |
      | /stores/{orange5}/admin                                     | setup-events    |
      | /setup                                                      | setup-funnel    |
      | /state                                                      | health-jobs     |
      | /clients                                                    | clients         |
      | /crm                                                        | crm-attention   |
      | /crm/summary?from=2027-01-10&to=2027-01-10                  | all-funnel      |
      | /clients/{orange5}                                          | client-timeline |

  Scenario: Выгрузка CSV из консоли
    Given администратор "gus" вошёл в консоль
    When открывают "/stores/{orange5}/filters?from=2027-01-10&to=2027-01-10&handler=csv&table=filters"
    Then ответ 200 с файлом "filters-orange5-com-2027-01-10-2027-01-10.csv"
    And в файле те же строки, что в таблице "filters" на странице "/stores/{orange5}/filters?from=2027-01-10&to=2027-01-10"

  Scenario: Выход из консоли
    Given администратор "gus" вошёл в консоль
    When администратор нажимает «Выйти»
    Then вход не выполнен

  Scenario: Форма входа без токена защиты от подделки
    Given администратор "gus" создан командой консоли
    When форма входа отправлена без токена защиты от подделки
    Then ответ 400

  Scenario: Заголовки защиты консоли
    When без входа открывают "/account/login"
    Then в ответе Content-Security-Policy без 'unsafe-inline' и X-Frame-Options DENY
    And cookie защиты от подделки HttpOnly, Secure и SameSite=Strict

  Scenario: Выгрузка CSV совпадает с экраном
    When Гус выгружает "Фильтры" магазина "orange5" в CSV
    Then в CSV те же строки и колонки, что на экране

  Scenario: Магазин молчит
    Given магазин "acme" в режиме "counts"
    And наступило утро после событий "orange5"
    When Гус открывает список магазинов
    Then "acme" отмечен как "нет событий"
    And "orange5" отмечен как "ок"

  Scenario: Состояние
    When Гус открывает "Состояние"
    Then "Месячных разделов событий" равно 1
    And "Событий вне месячных разделов" равно 0

  Scenario: История настроек магазина
    Given "orange5" отметил фасет "Weight" и сохранил, потом снял отметку и сохранил
    When Гус открывает "Действия в админке" магазина "orange5"
    Then в истории настроек 2 изменения поля "FiltersViewModels"
    And в истории настроек 1 изменение поля "On"
    And в ленте действий 2 раза "settings_saved"

  Scenario: Настройка магазинов
    Given магазин "acme" установил приложение 3 дня назад и ни разу не сохранил настройки
    When Гус открывает "Настройка магазинов"
    Then "acme" в списке "застряли" с причиной "нет сохранений"
