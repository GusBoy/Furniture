# Приём событий витрины (OrangeFilters.Analytics, POST /e).
# Шаги работают против WebApplicationFactory и PostgreSQL в Testcontainers (design.md, решение 16).
@ingest
Feature: Приём событий витрины
  Приём записывает события только известных магазинов с правильного домена,
  всегда отвечает 204 и не даёт мусору, повторам и сбоям базы испортить данные.

  Background:
    Given магазин "orange5" с доменом "https://orange5.com" и ключом "k-orange5" в режиме "counts"

  Scenario: Пачка известного магазина записывается
    When с "https://orange5.com" приходит пачка с ключом "k-orange5" из 3 событий "filter_apply"
    Then ответ 204 без тела
    And в analytics.event записано 3 события магазина "orange5"

  Scenario Outline: Отброшенная пачка тоже получает 204
    When с "<origin>" приходит пачка с ключом "<key>" из 1 события "filter_apply"
    Then ответ 204 без тела
    And в analytics.event нет событий магазина "orange5"

    Examples:
      | origin                       | key        |
      | https://example.com          | k-orange5  |
      | https://orange5.com          | k-unknown  |

  Scenario: Магазин в режиме off не записывается
    Given магазин "orange5" переведён в режим "off"
    And прошло 5 минут
    When с "https://orange5.com" приходит пачка с ключом "k-orange5" из 1 события "filter_apply"
    Then в analytics.event нет событий магазина "orange5"

  Scenario: В режиме counts ID посетителя отбрасываются
    When с "https://orange5.com" приходит пачка с ключом "k-orange5" и vid "v-1" из 1 события "filter_apply"
    Then событие записано с пустыми visitor_id и session_id

  Scenario: IP и User-Agent не хранятся
    When с "https://orange5.com" приходит пачка от IP "203.0.113.7" с User-Agent телефона
    Then событие записано с устройством "mobile"
    And ни в одной колонке и в props нет "203.0.113.7" и строки User-Agent

  Scenario Outline: Неверные пачки отбрасываются целиком или по событиям
    When с "https://orange5.com" приходит <пачка>
    Then ответ 204 без тела
    And записано событий: <записано>

    Examples:
      | пачка                                          | записано |
      | пачка размером 40 КБ                           | 0        |
      | пачка из 51 события                            | 0        |
      | пачка с версией схемы sv = 99                  | 0        |
      | пачка из 2 событий, одно с именем "hack"       | 1        |
      | пачка от User-Agent известного бота            | 0        |

  Scenario: Строки обрезаются по длинам схемы
    When с "https://orange5.com" приходит событие "filter_apply" со значением длиной 500 символов
    Then записанное значение длиной 200 символов

  Scenario: Повтор той же пачки не записывается
    When с "https://orange5.com" дважды за минуту приходит пачка с bid "b-1" из 2 событий
    Then в analytics.event записано 2 события

  Scenario: Лимит частоты
    When с одного IP с ключом "k-orange5" приходит 121 пачка за минуту
    Then все ответы 204
    And записаны события первых 120 пачек

  Scenario: База недоступна, приём работает
    Given PostgreSQL остановлен
    When приходит 10 пачек по 10 событий
    Then все ответы 204 приходят быстрее 100 мс
    When PostgreSQL снова доступен
    Then через 30 секунд в analytics.event записано 100 событий

  Scenario: Очередь переполнена
    Given PostgreSQL остановлен
    And в очереди записи 10 000 событий
    When приходит пачка из 5 событий
    Then ответ 204
    And метрика events_dropped выросла на 5

  Scenario: Остановка службы дописывает очередь
    Given в очереди записи 500 событий
    When служба останавливается
    Then до выхода в analytics.event записаны все 500 событий

  Scenario: Секция следующего месяца создаётся заранее
    Given сегодня "2027-01-25"
    When отработала задача секций
    Then существуют секции "event_2027_01", "event_2027_02", "event_2027_03"
    And секция DEFAULT пуста
    And /health/ready отвечает "готово"

  Scenario: Без секции следующего месяца служба не готова
    Given сегодня "2027-01-25" и секции "event_2027_02" нет
    Then /health/ready отвечает "не готово" с причиной "нет секции 2027-02"

  Scenario: Роль приёма не может удалять
    When под ролью analytics_app выполняется "DELETE FROM analytics.event"
    Then PostgreSQL отвечает отказом в доступе
