# Режимы сбора магазина и теги Script Manager (FilterConfigPublisher, приём).
# Сценарии с @net48 проверяются в FurnitureService.Checks (AnalyticsSettingsChecks, по тем же названиям):
# FilterConfigPublisher и FilterSettings — код net48. Остальные идут в OrangeFilters.Analytics.Specs.
@consent
Feature: Режимы сбора и согласие покупателя
  Режим магазина решает, собираем ли мы что-то вообще и можно ли хранить ID посетителя.
  ID посетителя появляется только в режиме full и только при согласии покупателя.

  @net48 @ignore
  Scenario Outline: Конфиг и теги по режиму
    Given магазин "orange5" с режимом "<режим>"
    When настройки публикуются в Script Manager
    Then в конфиге страницы блок analytics <блок>
    And тег "OrangeFilterAnalytics" категории "analytics" <тег>

    Examples:
      | режим  | блок                       | тег          |
      | off    | отсутствует                | отсутствует  |
      | counts | есть с mode = "counts"     | отсутствует  |
      | full   | есть с mode = "full"       | есть         |

  @net48 @ignore
  Scenario: Повторная публикация ничего не меняет
    Given магазин "orange5" в режиме "full" и теги уже опубликованы
    When настройки публикуются ещё раз
    Then запросов на изменение тегов нет

  @net48 @ignore
  Scenario: Удаление приложения снимает тег согласия
    Given магазин "orange5" в режиме "full"
    When BigCommerce вызывает удаление приложения
    Then тега "OrangeFilterAnalytics" в Script Manager нет

  @net48 @ignore
  Scenario: Старые настройки читаются как off
    Given settings.json магазина без полей аналитики
    When приложение читает настройки
    Then режим магазина "off"

  @net48 @ignore
  Scenario: Новая установка получает counts
    When магазин устанавливает приложение впервые
    Then режим магазина "counts"

  Scenario: В режиме full без согласия события без ID
    Given магазин "orange5" в режиме "full"
    When приходит пачка без vid и sid
    Then события записаны с пустыми visitor_id и session_id

  Scenario: В режиме full с согласием события с ID
    Given магазин "orange5" в режиме "full"
    When приходит пачка с vid "v-1" и sid "s-1"
    Then события записаны с visitor_id "v-1" и session_id "s-1"

  Scenario: Смена режима записывается
    Given магазин "orange5" в режиме "counts"
    When владелец переключает режим на "full"
    Then записано событие админки "analytics_mode_changed" с from "counts" и to "full"
